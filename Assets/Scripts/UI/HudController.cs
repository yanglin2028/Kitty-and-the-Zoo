// ---------------------------------------------------------------------------
//  HudController.cs - everything the player reads while playing: the exhibit
//  name, the objective, the three-tier hint system from the design document,
//  the world indicator, the dialogue box and the flip flash.
// ---------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UI;
namespace KittyZoo
{
    public class HudController : MonoBehaviour
    {
        public Canvas Canvas;
        Text _title;
        Text _spot;
        Text _objective;
        Text _progress;
        Text _hint;
        Text _context;
        Text _prompt;
        Text _toast;
        Text _world;
        Image _worldPlate;
        Image _worldIcon;
        Image _promptKey;
        Image _portrait;
        Text _clock;
        Text _controls;
        Image _flash;
        Image[] _slots = new Image[4];
        // dialogue
        RectTransform _dialogue;
        Text _speaker;
        Text _line;
        float _dialogueTimer;
        float _toastTimer;
        float _flashAmount;
        Color _flashColour = Color.white;
        float _hintTimer;
        int _manualTier;
        float _clockTime;
        bool _clockRunning;
        // -------------------------------------------------------------------
        public void Build(Transform parent)
        {
            Canvas = UiKit.CreateCanvas("HUD", 100);
            Transform root = Canvas.transform;
            // soft dark bands top and bottom: the HUD text sits on top of them, so
            // it stays readable no matter how busy the parallax art behind it is
            Image scrimTop = UiKit.FadeBand(root, "ScrimTop", true, new Color(0.04f, 0.04f, 0.09f, 0.78f));
            UiKit.Anchor(scrimTop.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 250f));
            Image scrimBottom = UiKit.FadeBand(root, "ScrimBottom", false, new Color(0.04f, 0.04f, 0.09f, 0.78f));
            UiKit.Anchor(scrimBottom.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 210f));
            // top left: which exhibit are we in
            Text title = UiKit.LabelShadowed(root, "Title", "", 42, TextAnchor.UpperLeft,
                GameConfig.Paper, FontStyle.Bold);
            UiKit.Anchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(34f, -22f), new Vector2(900f, 50f));
            _title = title;
            Text spot = UiKit.LabelShadowed(root, "Spot", "", 26, TextAnchor.UpperLeft,
                new Color(1f, 1f, 1f, 0.80f));
            UiKit.Anchor(spot.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(34f, -74f), new Vector2(900f, 34f));
            _spot = spot;
            Text objective = UiKit.LabelShadowed(root, "Objective", "", 30, TextAnchor.UpperLeft,
                new Color(1f, 0.96f, 0.86f, 1f), FontStyle.Bold);
            UiKit.Anchor(objective.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(34f, -114f), new Vector2(900f, 80f));
            _objective = objective;
            Text progress = UiKit.LabelShadowed(root, "Progress", "", 28, TextAnchor.UpperLeft,
                GameConfig.UiGold, FontStyle.Bold);
            UiKit.Anchor(progress.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(34f, -196f), new Vector2(900f, 40f));
            _progress = progress;
            // top right: the four babies + the clock
            RectTransform slots = UiKit.Node(root, "Slots");
            UiKit.Anchor(slots, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-30f, -26f), new Vector2(360f, 84f));
            for (int i = 0; i < 4; i++)
            {
                Image frame = UiKit.PictureIfExists(slots, "frame" + i, "slot_frame");
                Vector2 slotSize = new Vector2(72f, 72f);
                Vector2 slotPos = new Vector2(-i * 84f, 0f);
                if (frame != null)
                {
                    UiKit.Anchor(frame.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                        new Vector2(1f, 1f), new Vector2(-i * 88f, 0f), new Vector2(80f, 80f));
                    slotSize -= new Vector2(14f, 14f);
                }
                Transform iconParent = frame != null ? frame.transform : slots;
                Image icon = UiKit.Picture(iconParent, "slot" + i, Animals.SpriteOf(i));
                if (frame != null)
                {
                    UiKit.Stretch(icon.rectTransform);
                    icon.rectTransform.sizeDelta = new Vector2(-16f, -16f);
                }
                else
                {
                    UiKit.Anchor(icon.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                        new Vector2(1f, 1f), slotPos, slotSize);
                }
                icon.color = new Color(1f, 1f, 1f, 0.28f);
                _slots[i] = icon;
            }
            Text clock = UiKit.LabelShadowed(root, "Clock", "0:00", 30, TextAnchor.UpperRight,
                GameConfig.Paper);
            UiKit.Anchor(clock.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-30f, -118f), new Vector2(300f, 40f));
            _clock = clock;
            // bottom left: which world are we in
            Image plate = UiKit.DarkPanel(root, "WorldPlate", false);
            UiKit.Anchor(plate.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(30f, 34f), new Vector2(288f, 72f));
            _worldPlate = plate;
            Image worldIcon = UiKit.PictureIfExists(plate.transform, "WorldIcon", "world_icon_normal");
            if (worldIcon != null)
            {
                UiKit.Anchor(worldIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(44f, 44f));
            }
            _worldIcon = worldIcon;
            Text world = UiKit.Label(plate.transform, "World", "正常世界", 30, TextAnchor.MiddleCenter,
                GameConfig.Paper);
            UiKit.Stretch(world.rectTransform);
            if (worldIcon != null) world.rectTransform.offsetMin = new Vector2(56f, 0f);
            _world = world;
            // bottom centre: the interaction prompt, with its keycap
            Image promptKey = UiKit.PictureIfExists(root, "PromptKey", "key_e");
            if (promptKey != null)
            {
                UiKit.Anchor(promptKey.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f), new Vector2(-34f, 44f), new Vector2(44f, 44f));
                promptKey.gameObject.SetActive(false);
            }
            _promptKey = promptKey;
            Text prompt = UiKit.LabelShadowed(root, "Prompt", "", 30, TextAnchor.LowerCenter,
                GameConfig.Paper);
            UiKit.Anchor(prompt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(promptKey != null ? 34f : 0f, 46f),
                new Vector2(900f, 44f));
            _prompt = prompt;
            // bottom right: the "press H for a hint" affordance
            Image hintKey = UiKit.PictureIfExists(root, "HintKey", "key_h");
            if (hintKey != null)
            {
                UiKit.Anchor(hintKey.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(1f, 0f), new Vector2(-92f, 136f), new Vector2(44f, 44f));
            }
            Image bulb = UiKit.PictureIfExists(root, "HintBulb", "hint_bulb");
            if (bulb != null)
            {
                UiKit.Anchor(bulb.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(1f, 0f), new Vector2(-42f, 132f), new Vector2(52f, 52f));
            }
            // top left, under the objective: the sign the cat is standing next to
            Text context = UiKit.LabelShadowed(root, "Context", "", 26, TextAnchor.UpperLeft,
                new Color(0.84f, 0.93f, 1f, 1f));
            UiKit.Anchor(context.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(34f, -244f), new Vector2(1100f, 44f));
            _context = context;
            // top left, below the sign line: the hint line
            Text hint = UiKit.LabelShadowed(root, "Hint", "", 28, TextAnchor.UpperLeft,
                new Color(1f, 0.92f, 0.62f, 1f));
            UiKit.Anchor(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(34f, -298f), new Vector2(1100f, 78f));
            _hint = hint;
            // centre: toasts
            Text toast = UiKit.LabelShadowed(root, "Toast", "", 34, TextAnchor.MiddleCenter,
                GameConfig.Paper);
            UiKit.Anchor(toast.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1200f, 60f));
            toast.color = new Color(1f, 1f, 1f, 0f);
            _toast = toast;
            // bottom right: the control reminder
            Text controls = UiKit.LabelShadowed(root, "Controls",
                KeyBindings.ControlsLineOne() + "\n" + KeyBindings.ControlsLineTwo(),
                24, TextAnchor.LowerRight, new Color(1f, 1f, 1f, 0.86f));
            UiKit.Anchor(controls.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-30f, 92f), new Vector2(1360f, 68f));
            _controls = controls;
            // dialogue box
            RectTransform box = UiKit.Node(root, "Dialogue");
            UiKit.Anchor(box, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 150f), new Vector2(1240f, 148f));
            Image bg = UiKit.DarkPanel(box, "Bg", true);
            UiKit.Stretch(bg.rectTransform);
            Image face = UiKit.PictureIfExists(box, "Portrait", "cat_kitty_portrait");
            if (face != null)
            {
                UiKit.Anchor(face.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0.5f), new Vector2(84f, 0f), new Vector2(116f, 116f));
                face.gameObject.SetActive(false);
            }
            _portrait = face;
            Text speaker = UiKit.Label(box, "Speaker", "", 28, TextAnchor.UpperLeft, GameConfig.UiGold);
            UiKit.Anchor(speaker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(28f, -16f), new Vector2(400f, 36f));
            _speaker = speaker;
            Text line = UiKit.Label(box, "Line", "", 30, TextAnchor.UpperLeft, GameConfig.Paper);
            UiKit.Anchor(line.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(28f, -54f), new Vector2(1180f, 84f));
            _line = line;
            _dialogue = box;
            _dialogue.gameObject.SetActive(false);
            // full screen flash, on top of everything in this canvas
            Image flash = UiKit.Panel(root, "Flash", new Color(1f, 1f, 1f, 0f), false);
            UiKit.Stretch(flash.rectTransform);
            flash.transform.SetAsLastSibling();
            _flash = flash;
        }
        // -------------------------------------------------------------------
        /// <summary>Hide the whole in-game HUD while a menu is up.</summary>
        public void SetVisible(bool visible)
        {
            if (Canvas != null && Canvas.gameObject.activeSelf != visible)
            {
                Canvas.gameObject.SetActive(visible);
            }
        }
        public void SetLevel(LevelDef def)
        {
            if (_title != null) _title.text = def.Title;
            if (_spot != null) _spot.text = def.Spot;
            if (_objective != null) _objective.text = def.Puzzles.Count > 0 ? def.Puzzles[0].Objective : "";
            if (_progress != null) _progress.text = "";
            if (_hint != null) _hint.text = "";
            if (_prompt != null) _prompt.text = "";
            if (_context != null) _context.text = "";
            if (_controls != null) { _controls.gameObject.SetActive(true); RefreshControls(); }
            _hintTimer = 0f;
            _manualTier = 0;
            _clockTime = 0f;
            _clockRunning = true;
            RefreshSlots(SaveSystem.RescuedMask);
        }
        /// <summary>Re-render the controls strip from the live key bindings, so a
        /// rebind shows up the next time a level starts.</summary>
        public void RefreshControls()
        {
            if (_controls == null) return;
            _controls.text = KeyBindings.ControlsLineOne() + "\n" + KeyBindings.ControlsLineTwo();
        }

        public void SetProgress(string text)
        {
            if (_progress != null) _progress.text = text;
        }
        public void SetPrompt(string text)
        {
            if (_prompt != null) _prompt.text = text;
            if (_promptKey != null && _promptKey.gameObject.activeSelf != !string.IsNullOrEmpty(text))
            {
                _promptKey.gameObject.SetActive(!string.IsNullOrEmpty(text));
            }
        }
        public void ShowHint(string text)
        {
            if (_hint == null) return;
            _hint.text = text;
            _hintTimer = 9f;
        }
        /// <summary>The line at the bottom that shows whatever sign the cat is
        /// standing next to.  Kept apart from the hint line on purpose.</summary>
        public void SetContext(string text)
        {
            if (_context == null) return;
            if (_context.text == text) return;
            _context.text = text;
        }
        public void ShowToast(string text, Color colour)
        {
            if (_toast == null) return;
            _toast.text = text;
            _toast.color = new Color(colour.r, colour.g, colour.b, 1f);
            _toastTimer = 2.1f;
        }
        public void Say(string speaker, string line, float seconds)
        {
            Say(speaker, line, seconds, null);
        }
        public void Say(string speaker, string line, float seconds, string portraitName)
        {
            if (_dialogue == null) return;
            _dialogue.gameObject.SetActive(true);
            _speaker.text = speaker;
            _line.text = line;
            _dialogueTimer = seconds;
            if (_portrait != null)
            {
                string wanted = !string.IsNullOrEmpty(portraitName)
                    ? portraitName
                    : PortraitFor(speaker);
                bool have = !string.IsNullOrEmpty(wanted) && SpriteBank.Has(wanted);
                _portrait.gameObject.SetActive(have);
                if (have) _portrait.sprite = SpriteBank.Get(wanted);
                // keep the text clear of the portrait
                float x = have ? 158f : 28f;
                _speaker.rectTransform.anchoredPosition = new Vector2(x, -16f);
                _line.rectTransform.anchoredPosition = new Vector2(x, -54f);
                _line.rectTransform.sizeDelta = new Vector2(have ? 1050f : 1180f, 84f);
            }
        }
        /// <summary>Who is talking?  Kitty, Vex, or one of the rescued babies.</summary>
        static string PortraitFor(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return null;
            if (speaker == "Kitty") return "cat_kitty_portrait";
            if (speaker == "Vex") return "cat_vex_portrait";
            for (int i = 0; i < Animals.Names.Length; i++)
            {
                if (Animals.Names[i] == speaker) return Animals.PortraitOf(i);
            }
            return null;
        }
        public void HideDialogue()
        {
            if (_dialogue != null) _dialogue.gameObject.SetActive(false);
            _dialogueTimer = 0f;
        }
        public void SetWorldMode(WorldMode mode)
        {
            bool mirror = mode == WorldMode.Mirror;
            if (_world != null)
            {
                _world.text = mirror ? "异世界" : "正常世界";
                _world.color = mirror ? new Color(0.82f, 0.76f, 1f) : GameConfig.Paper;
            }
            if (_worldPlate != null)
            {
                _worldPlate.color = mirror
                    ? new Color(0.28f, 0.18f, 0.48f, 0.86f)
                    : GameConfig.UiPanel;
            }
            if (_worldIcon != null)
            {
                _worldIcon.sprite = SpriteBank.GetFirst(
                    mirror ? "world_icon_mirror" : "world_icon_normal",
                    mirror ? "world_icon_mirror" : "world_icon_normal");
            }
            Flash(mirror ? new Color(0.7f, 0.6f, 1f) : new Color(1f, 1f, 0.9f), 0.5f);
        }
        public void Flash(Color colour, float amount)
        {
            _flashColour = colour;
            _flashAmount = Mathf.Max(_flashAmount, amount);
        }
        public void RefreshSlots(int mask)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_slots[i] == null) continue;
                bool done = (mask & (1 << i)) != 0;
                _slots[i].color = done ? Color.white : new Color(1f, 1f, 1f, 0.2f);
            }
        }
        public float LevelTime
        {
            get { return _clockTime; }
        }
        public void SetClockRunning(bool running)
        {
            _clockRunning = running;
        }
        /// <summary>Called by GameManager so the hint tiers can auto-unlock.</summary>
        public void TickHints(float puzzleClock, bool solved)
        {
            if (_hintTimer > 0f)
            {
                _hintTimer -= Time.deltaTime;
                if (_hintTimer <= 0f && _hint != null) _hint.text = "";
            }
        }
        public int ManualTier
        {
            get { return _manualTier; }
            set { _manualTier = value; }
        }
        public bool HintVisible
        {
            get { return _hintTimer > 0f; }
        }
        // -------------------------------------------------------------------
        void Update()
        {
            if (_clockRunning) _clockTime += Time.deltaTime;
            if (_clock != null)
            {
                int total = Mathf.FloorToInt(_clockTime);
                _clock.text = (total / 60) + ":" + (total % 60).ToString("00");
            }
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toast != null)
                {
                    Color c = _toast.color;
                    float a = Mathf.Clamp01(_toastTimer / 0.6f);
                    _toast.color = new Color(c.r, c.g, c.b, a);
                }
            }
            if (_dialogueTimer > 0f)
            {
                _dialogueTimer -= Time.deltaTime;
                if (_dialogueTimer <= 0f) HideDialogue();
            }
            if (_flashAmount > 0f)
            {
                _flashAmount = Mathf.Max(0f, _flashAmount - Time.deltaTime * 1.6f);
                if (_flash != null) _flash.color = new Color(_flashColour.r, _flashColour.g, _flashColour.b, _flashAmount * 0.55f);
            }
        }
    }
}
