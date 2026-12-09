// ---------------------------------------------------------------------------
//  GameManager.cs - the conductor.  It builds the level, wires the camera, HUD
//  and menus together, watches for rescues, and owns the game state.
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public enum GameState
    {
        MainMenu = 0,
        Playing = 1,
        Paused = 2,
        LevelComplete = 3,
        Win = 4,
        Loading = 5,
        Prologue = 6
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        public GameState State = GameState.MainMenu;
        public int CurrentLevel;
        public LevelInstance Level;
        public WorldManager Worlds;
        public CameraRig Rig;
        public HudController Hud;
        public MenuController Menu;
        public LoadingScreen Loader;
        public PrologueScene Story;
        bool _prologueThenLevel;
        CoordinateHud _coords;

        Camera _camera;
        Transform _levelRoot;
        Backdrop _backdrop;
        WorldMode _shownMode = WorldMode.Normal;
        int _hintTier;
        bool _hintTier2Shown;
        bool _hintTier3Shown;
        bool _completed;
        float _toastCooldown;
        float _respawnGuard;
        readonly List<Cage> _cages = new List<Cage>();

        public bool AcceptsGameplayInput
        {
            get { return State == GameState.Playing; }
        }

        void Awake()
        {
            Instance = this;
            // The project's Physics2D gravity must point down whenever a world is
            // not flipped.  A saved { 0, +32 } in ProjectSettings made the cat
            // launch upward the instant Play started, before any level logic ran.
            Physics2D.gravity = new Vector2(0f, -GameConfig.Gravity);
        }

        // -------------------------------------------------------------------
        public void Boot()
        {
            Instance = this;
            UiKit.EnsureEventSystem();
            AudioBank.Init(gameObject);
            BuildCamera();

            Hud = gameObject.AddComponent<HudController>();
            Hud.Build(transform);
            Menu = gameObject.AddComponent<MenuController>();
            Menu.Build(transform);

            Loader = gameObject.AddComponent<LoadingScreen>();
            Loader.Build(transform);

            Story = gameObject.AddComponent<PrologueScene>();
            Story.Build(transform);

            GoToMainMenu();

            // the cold open runs on every launch, not just the first one
            PlayPrologue();
        }

        /// <summary>Runs the cold open; the menu is hidden underneath it and comes
        /// back when the last card fades out. When <paramref name="thenLevel"/> is
        /// set the first level starts as soon as the cards are done.</summary>
        public void PlayPrologue(bool thenLevel = false)
        {
            if (Story == null) return;
            _prologueThenLevel = thenLevel;
            State = GameState.Prologue;
            if (Menu != null) Menu.HideAll();
            if (Hud != null) Hud.SetVisible(false);
            Story.Play(delegate
            {
                if (_prologueThenLevel)
                {
                    _prologueThenLevel = false;
                    LoadLevel(0);
                }
                else
                {
                    GoToMainMenu();
                }
            });
        }

        void BuildCamera()
        {
            // reuse the camera that may already be sitting in the scene, so the
            // baked level does not end up with two of them fighting
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("MainCamera");
                cam = camGo.AddComponent<Camera>();
                try { camGo.tag = "MainCamera"; }
                catch (System.Exception) { }
            }

            _camera = cam;
            cam.orthographic = true;
            cam.orthographicSize = GameConfig.CameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.72f, 0.86f);
            cam.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, -10f);

            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();

            Rig = cam.GetComponent<CameraRig>();
            if (Rig == null) Rig = cam.gameObject.AddComponent<CameraRig>();
            Rig.Cam = cam;
        }

        // -------------------------------------------------------------------
        //  level flow
        // -------------------------------------------------------------------
        public void StartNewGame()
        {
            LoadLevel(0);
        }

        public void LoadLevel(int index)
        {
            if (Loader == null)
            {
                BuildLevelNow(Mathf.Clamp(index, 0, LevelLibrary.Count - 1));
                return;
            }
            if (Loader.Running) return;

            int clamped = Mathf.Clamp(index, 0, LevelLibrary.Count - 1);
            LevelDef shown = LevelLibrary.Get(clamped);

            // the showcase: cover the screen, spin up the bar, then build behind it
            State = GameState.Loading;
            if (Menu != null) Menu.HideAll();
            if (Hud != null) Hud.SetVisible(false);
            Loader.StartCoroutine(Loader.Run(shown, delegate { BuildLevelNow(clamped); }));
        }

        void BuildLevelNow(int index)
        {
            CurrentLevel = index;
            LevelDef def = LevelLibrary.Get(CurrentLevel);

            if (_levelRoot != null)
            {
                _levelRoot.gameObject.SetActive(false);
                Destroy(_levelRoot.gameObject);
                _levelRoot = null;
            }
            _cages.Clear();
            _completed = false;
            _hintTier = 0;
            _hintTier2Shown = false;
            _hintTier3Shown = false;

            GameObject rootGo = new GameObject("Level_" + def.Id);
            _levelRoot = rootGo.transform;

            // If the scene already contains a baked level *for this level*, play that -
            // every edit made in the editor is respected.  Otherwise build it from
            // LevelLibrary, and hide the baked one so the two do not overlap.
            BakedLevel baked = FindObjectOfType<BakedLevel>(true);
            bool useBaked = baked != null && baked.LevelId == def.Id;
            if (baked != null && baked.gameObject.activeSelf != useBaked)
            {
                baked.gameObject.SetActive(useBaked);
            }

            if (useBaked)
            {
                Level = LevelBuilder.Adopt(def, baked);
                Destroy(rootGo);       // nothing to hold the generated geometry
                _levelRoot = null;
            }
            else
            {
                Level = LevelBuilder.Build(def, _levelRoot);
            }

            CatController cat = Level.Player;
            if (cat == null) cat = FindObjectOfType<CatController>(true);
            if (cat == null)
            {
                GameObject catGo = new GameObject("Kitty");
                catGo.transform.SetParent(_levelRoot, false);
                cat = catGo.AddComponent<CatController>();
            }
            cat.EnsureComponents();
            cat.Level = Level;
            Level.Player = cat;

            if (Worlds == null) Worlds = gameObject.AddComponent<WorldManager>();
            Worlds.Init(Level, Rig);
            cat.Worlds = Worlds;
            _shownMode = WorldMode.Normal;

            for (int i = 0; i < def.Puzzles.Count; i++)
            {
                PuzzleDef pd = def.Puzzles[i];
                GameObject go = new GameObject("Puzzle_" + pd.Id);
                go.transform.SetParent(_levelRoot, false);
                PuzzleBase pb = AttachPuzzle(go, pd.Kind);
                if (pb != null)
                {
                    Level.Puzzles.Add(pb);
                    pb.Init(Level, pd);
                }
            }

            for (int i = 0; i < Level.Entities.Count; i++)
            {
                Cage c = Level.Entities[i] as Cage;
                if (c != null && c.AnimalIndex >= 0) _cages.Add(c);
            }

            Rig.Bounds = def.CameraBounds;
            Rig.Target = catGoTransform(cat);
            _camera.transform.position = new Vector3(def.Spawn.x + 1.2f, 0f, -10f);

            BuildBackdrop(def);
            if (_backdrop != null) _backdrop.SetMode(WorldMode.Normal);

            cat.Teleport(def.Spawn);
            Hud.SetVisible(true);
            Hud.SetLevel(def);
            Hud.SetWorldMode(WorldMode.Normal);
            Hud.SetClockRunning(true);

            if (_coords == null) _coords = gameObject.AddComponent<CoordinateHud>();
            _coords.Build(Hud.Canvas, Level);
            _coords.SetLevel(Level);

            SaveSystem.UnlockLevel(CurrentLevel);
            State = GameState.Playing;
            Menu.HideAll();

            AudioBank.PlayMusic("ambient", 0.28f);
            if (!string.IsNullOrEmpty(def.IntroLine))
            {
                Hud.Say(def.IntroSpeaker, def.IntroLine, 3.8f);
            }
        }

        static PuzzleBase AttachPuzzle(GameObject go, PuzzleKind kind)
        {
            switch (kind)
            {
                case PuzzleKind.HiddenObjects: return go.AddComponent<HiddenObjectsPuzzle>();
                case PuzzleKind.NumberLock: return go.AddComponent<NumberLockPuzzle>();
                case PuzzleKind.PushBlock: return go.AddComponent<PushBlockPuzzle>();
                case PuzzleKind.Sequence: return go.AddComponent<OrderedPlatesPuzzle>();
                case PuzzleKind.TimedLevers: return go.AddComponent<TimedLeversPuzzle>();
                case PuzzleKind.Finale: return go.AddComponent<OrderedPlatesPuzzle>();
            }
            return null;
        }

        static Transform catGoTransform(CatController cat)
        {
            return cat != null ? cat.transform : null;
        }

        void BuildBackdrop(LevelDef def)
        {
            Backdrop existing = FindObjectOfType<Backdrop>();
            if (existing != null)
            {
                _backdrop = existing;
                _backdrop.Cam = _camera;
                _backdrop.Theme = def.Theme;
                _backdrop.Rebind();
                return;
            }

            if (_backdrop != null) Destroy(_backdrop.gameObject);
            GameObject go = new GameObject("Backdrop");
            _backdrop = go.AddComponent<Backdrop>();
            _backdrop.Cam = _camera;
            _backdrop.Theme = def.Theme;
            _backdrop.Build();
        }

        public void RestartLevel()
        {
            LoadLevel(CurrentLevel);
        }

        public void NextLevel()
        {
            if (CurrentLevel >= LevelLibrary.Count - 1)
            {
                GoToMainMenu();
                return;
            }
            LoadLevel(CurrentLevel + 1);
        }

        public void Resume()
        {
            State = GameState.Playing;
            Menu.HideAll();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            Menu.ShowPause();
        }

        public void GoToMainMenu()
        {
            if (Loader != null) Loader.HideImmediate();
            State = GameState.MainMenu;
            if (_levelRoot != null)
            {
                Destroy(_levelRoot.gameObject);
                _levelRoot = null;
            }
            // hide the level that lives in the scene, so the menu sits on a clean
            // sky instead of showing the exhibit through the panel
            BakedLevel baked = FindObjectOfType<BakedLevel>(true);
            if (baked != null && baked.gameObject.activeSelf) baked.gameObject.SetActive(false);

            Level = null;
            // The baked cat is a scene object of its own; it keeps its Level link
            // otherwise and would go on falling behind the menu panel.
            CatController[] strayCats = FindObjectsOfType<CatController>(true);
            for (int i = 0; i < strayCats.Length; i++)
            {
                strayCats[i].FreezeForMenu();
            }
            if (Hud != null)
            {
                Hud.HideDialogue();
                Hud.SetVisible(false);
            }
            if (Menu != null) Menu.ShowMainMenu();
            AudioBank.PlayMusic("ambient", 0.3f);
        }

        public void ResetProgress()
        {
            SaveSystem.ResetAll();
            SaveSystem.PrologueSeen = false;   // a full reset replays the cold open
            if (Menu != null) Menu.ShowMainMenu();
        }

        public void QuitGame()
        {
            Application.Quit();
#if UNITY_EDITOR
            Debug.Log("[KittyZoo] 退出游戏");
#endif
        }

        public void CloseHelp()
        {
            if (State == GameState.Playing) Menu.HideAll();
            else if (State == GameState.Paused) Menu.ShowPause();
            else Menu.ShowMainMenu();
        }

        public void ShowToast(string text, Color colour)
        {
            if (Hud != null) Hud.ShowToast(text, colour);
        }

        public void OnPuzzleSolved(PuzzleDef def)
        {
            if (def == null) return;
            if (!string.IsNullOrEmpty(def.CageId))
            {
                ShowToast("笼子开了 —— 去把小家伙带回来", GameConfig.UiGold);
            }
            else if (def.Kind == PuzzleKind.Finale)
            {
                ShowToast("通道口亮起来了", GameConfig.UiGold);
            }
        }

        // -------------------------------------------------------------------
        public void PlayerFell()
        {
            if (State != GameState.Playing || Level == null) return;
            if (_respawnGuard > 0f) return;
            _respawnGuard = 1.2f;

            ShowToast("掉出世界了……回到起点", GameConfig.UiRed);
            AudioBank.Play("error", 0.7f, 0.95f);

            if (Worlds != null && Worlds.Mode != WorldMode.Normal)
            {
                Worlds.Apply(WorldMode.Normal, true);
            }
            Level.Player.Teleport(Level.Def.Spawn);
            ResetLostCrates();
        }

        void ResetLostCrates()
        {
            for (int i = 0; i < Level.Entities.Count; i++)
            {
                PushableBlock b = Level.Entities[i] as PushableBlock;
                if (b != null) b.ResetHome();
            }
        }

        // -------------------------------------------------------------------
        void Update()
        {
            if (_respawnGuard > 0f) _respawnGuard -= Time.deltaTime;
            if (_toastCooldown > 0f) _toastCooldown -= Time.deltaTime;

            HandleGlobalKeys();

            if (State != GameState.Playing || Level == null) return;

            CatController cat = Level.Player;
            if (cat == null) return;

            // the world indicator follows the physics, not the other way round
            if (Worlds != null && Worlds.Mode != _shownMode)
            {
                _shownMode = Worlds.Mode;
                Hud.SetWorldMode(_shownMode);
                if (_backdrop != null) _backdrop.SetMode(_shownMode);
            }

            Hud.SetPrompt(cat.Interactor != null ? cat.Interactor.Prompt : "");
            HandlePointer();
            UpdateHintAndProgress();
            UpdateSigns(cat);
            UpdateVex(cat);
            CheckCage(cat);
            CheckExit(cat);
        }

        /// <summary>Left click on a stone lock turns the number up, right click turns
        /// it back down.  The dials carry no collider (they are found by distance),
        /// so the pick is a distance test in world space against the level's live
        /// entities rather than a physics raycast.</summary>
        void HandlePointer()
        {
            if (!AcceptsGameplayInput || Level == null) return;
            if (!Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1)) return;
            if (PointerOverUi()) return;

            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = Input.mousePosition;
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0f));
            Dial best = DialAt(new Vector2(world.x, world.y));
            if (best == null) return;
            best.Turn(Input.GetMouseButtonDown(0) ? 1 : -1);
        }

        /// <summary>Nearest live dial whose footprint contains the point, or null.</summary>
        public Dial DialAt(Vector2 point)
        {
            if (Level == null) return null;
            Dial best = null;
            float bestDistance = 0.62f;      // must actually hit the dial's footprint
            for (int i = 0; i < Level.Entities.Count; i++)
            {
                Dial d = Level.Entities[i] as Dial;
                if (d == null || d.Ghost || !d.gameObject.activeInHierarchy) continue;
                float distance = Vector2.Distance(point, d.Position);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    best = d;
                }
            }
            return best;
        }

        /// <summary>Only an actual button under the cursor should swallow the click:
        /// the HUD draws full-screen decorative images, and a plain
        /// IsPointerOverGameObject() would report those and block the dials.</summary>
        static bool PointerOverUi()
        {
            UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return false;
            UnityEngine.EventSystems.PointerEventData data =
                new UnityEngine.EventSystems.PointerEventData(es);
            data.position = Input.mousePosition;
            System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> hits =
                new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(data, hits);
            for (int i = 0; i < hits.Count; i++)
            {
                if (hits[i].gameObject.GetComponentInParent<UnityEngine.UI.Button>() != null) return true;
            }
            return false;
        }

        void HandleGlobalKeys()
        {
            // while the player is rebinding a key, the next press belongs to the
            // settings page, not to pause or the hint system
            if (Menu != null && Menu.CapturingKey) return;

            if (KeyBindings.Down(GameAction.Pause))
            {
                if (Menu.HelpVisible) { CloseHelp(); return; }
                if (State == GameState.Playing) Pause();
                else if (State == GameState.Paused) Resume();
                else if (State == GameState.MainMenu) { }
                return;
            }

            if (State == GameState.Playing && KeyBindings.Down(GameAction.Hint))
            {
                _hintTier = Mathf.Min(3, _hintTier + 1);
                PuzzleBase p = ActivePuzzle();
                if (p != null)
                {
                    Hud.ShowHint("提示 " + _hintTier + "／3：" + p.HintText(_hintTier));
                    AudioBank.Play("pickup", 0.6f, 1.4f);
                }
            }
        }

        PuzzleBase ActivePuzzle()
        {
            if (Level == null) return null;
            for (int i = 0; i < Level.Puzzles.Count; i++)
            {
                if (!Level.Puzzles[i].Solved) return Level.Puzzles[i];
            }
            return Level.Puzzles.Count > 0 ? Level.Puzzles[0] : null;
        }

        void UpdateHintAndProgress()
        {
            PuzzleBase p = ActivePuzzle();
            if (p == null) return;

            Hud.SetProgress(p.ProgressText);

            // the three tier hint system: tiers 2 and 3 unlock on their own
            if (!p.Solved && SaveSystem.HintsEnabled && !Hud.HintVisible)
            {
                if (!_hintTier3Shown && p.Clock > GameConfig.HintLevel3Time)
                {
                    _hintTier3Shown = true;
                    _hintTier = Mathf.Max(_hintTier, 3);
                    Hud.ShowHint("提示 3／3：" + p.HintText(3));
                }
                else if (!_hintTier2Shown && p.Clock > GameConfig.HintLevel2Time)
                {
                    _hintTier2Shown = true;
                    _hintTier = Mathf.Max(_hintTier, 2);
                    Hud.ShowHint("提示 2／3：" + p.HintText(2));
                }
            }
        }

        void UpdateSigns(CatController cat)
        {
            SignPost nearest = null;
            float best = float.MaxValue;
            Vector2 me = cat.Center;
            for (int i = 0; i < Level.Entities.Count; i++)
            {
                SignPost s = Level.Entities[i] as SignPost;
                if (s == null || s.Ghost || !s.gameObject.activeInHierarchy) continue;
                float d = Vector2.Distance(me, s.Position);
                if (d < s.Radius && d < best)
                {
                    best = d;
                    nearest = s;
                }
            }
            if (nearest != null)
            {
                Hud.SetContext("告示牌：" + nearest.Text);
            }
            else
            {
                Hud.SetContext("");
            }
        }

        void UpdateVex(CatController cat)
        {
            for (int i = 0; i < Level.Entities.Count; i++)
            {
                VexActor v = Level.Entities[i] as VexActor;
                if (v == null || v.Said || v.Ghost) continue;
                if (v.WithinTalk(cat.Center))
                {
                    v.Said = true;
                    Hud.Say("Vex", v.Line, 3.6f);
                    AudioBank.Play("error", 0.5f, 0.8f);
                }
            }
        }

        void CheckCage(CatController cat)
        {
            for (int i = 0; i < _cages.Count; i++)
            {
                Cage c = _cages[i];
                if (c == null || c.Ghost) continue;
                if (!c.WithinTouch(cat.Center)) continue;

                if (c.Opened && !c.Touched)
                {
                    c.Touched = true;
                    int animal = c.AnimalIndex;
                    SaveSystem.MarkRescued(animal);
                    Hud.RefreshSlots(SaveSystem.RescuedMask);
                    AudioBank.Play("success", 0.95f, 1f);
                    PopSpark.Spawn(c.Position, GameConfig.UiGold);
                    Hud.Say(Animals.NameOf(animal), Animals.LineOf(animal), 3.4f);
                    CompleteLevel();
                    return;
                }

                if (!c.Opened && _toastCooldown <= 0f)
                {
                    _toastCooldown = 2.4f;
                    ShowToast("笼子锁着——先把这一关的谜题解开", GameConfig.UiRed);
                    AudioBank.Play("error", 0.6f, 1f);
                }
            }
        }

        /// <summary>Exposed for the editor smoke test.</summary>
        public void CheckCageForTest(CatController cat)
        {
            CheckCage(cat);
        }

        void CheckExit(CatController cat)
        {
            for (int i = 0; i < Level.Entities.Count; i++)
            {
                Portal p = Level.Entities[i] as Portal;
                if (p != null && !p.Ghost && p.WithinReach(cat.Center) && !p.Consumed)
                {
                    p.Consumed = true;
                    CompleteLevel();
                    return;
                }
                Burrow b = Level.Entities[i] as Burrow;
                if (b != null && !b.Ghost && b.WithinReach(cat.Center))
                {
                    CompleteLevel();
                    return;
                }
            }
        }

        void CompleteLevel()
        {
            if (_completed) return;
            _completed = true;
            if (Level != null) Level.Completed = true;
            Hud.SetClockRunning(false);
            SaveSystem.UnlockLevel(CurrentLevel + 1);

            LevelDef def = Level.Def;
            int seconds = Mathf.RoundToInt(Hud.LevelTime);

            if (CurrentLevel >= LevelLibrary.Count - 1)
            {
                State = GameState.Win;
                Menu.ShowWin();
                AudioBank.Play("success", 1f, 0.95f);
                return;
            }

            State = GameState.LevelComplete;
            string title = def.AnimalIndex >= 0
                ? "救回了 " + Animals.NameOf(def.AnimalIndex)
                : "这一关通过了";
            string body = "用时 " + seconds + " 秒　·　已救回 " + SaveSystem.RescuedCount() + " / 4 只小动物\n\n";
            if (!string.IsNullOrEmpty(def.OutroLine))
            {
                body += def.OutroSpeaker + "：" + def.OutroLine;
            }
            Menu.ShowLevelComplete(title, body);
        }
    }
}
