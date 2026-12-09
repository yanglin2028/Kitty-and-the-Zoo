// ---------------------------------------------------------------------------
//  SmokeTest.cs  (Editor only)
//
//  Builds the whole core level head-less, outside play mode, and then *plays
//  the solution* against it: meow up the traces, flip the world, dial the code,
//  and check that the gate and the cage really do open.
//
//  Run it from the menu, or from the command line:
//      Unity.exe -batchmode -nographics -quit -projectPath <project> \
//                -executeMethod KittyZoo.SmokeTest.Run
//  It exits with code 0 when everything passes and 1 when something is wrong.
// ---------------------------------------------------------------------------
#if UNITY_EDITOR
using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KittyZoo
{
    public static class SmokeTest
    {
        static readonly StringBuilder Log = new StringBuilder();
        static int _failures;

        [MenuItem("KittyZoo/自检：构建并试玩核心关卡", false, 30)]
        public static void RunFromMenu()
        {
            Run();
        }

        /// <summary>Same test, but it opens the baked scene first so the "adopt what
        /// is already in the scene" path is what gets exercised.
        /// -executeMethod KittyZoo.SmokeTest.RunInBakedScene</summary>
        [MenuItem("KittyZoo/自检：在可编辑场景里试玩", false, 31)]
        public static void RunInBakedScene()
        {
            if (System.IO.File.Exists(SceneBaker.ScenePath))
            {
                EditorSceneManager.OpenScene(SceneBaker.ScenePath);
                Debug.Log("[SmokeTest] 已打开烘好的场景 " + SceneBaker.ScenePath);
            }
            else
            {
                Debug.LogWarning("[SmokeTest] 没有 " + SceneBaker.ScenePath + "，将测试数据搭建路径。");
            }
            Run();
        }

        public static void Run()
        {
            Log.Length = 0;
            _failures = 0;
            GameObject root = null;

            int savedUnlocked, savedMask;
            SaveSystem.Snapshot(out savedUnlocked, out savedMask);

            try
            {
                root = new GameObject("SmokeTest");
                GameManager gm = root.AddComponent<GameManager>();
                if (gm == null)
                {
                    _failures++;
                    Log.AppendLine("  FAIL  GameManager 挂不上（脚本还没导入完成？重跑一次即可）");
                    SaveSystem.Restore(savedUnlocked, savedMask);
                    Finish(root, null);
                    return;
                }
                gm.Boot();
                gm.LoadLevel(0);

                LevelInstance level = gm.Level;
                Check("关卡已建立", level != null);
                if (level == null)
                {
                    SaveSystem.Restore(savedUnlocked, savedMask);
                    Finish(root, null);
                    return;
                }

                // if the scene was baked, the level must really come from the scene
                BakedLevel bakedInScene = UnityEngine.Object.FindObjectOfType<BakedLevel>();
                if (bakedInScene != null)
                {
                    Check("第一关是从场景接管的（BakedLevel 有效）", level.Adopted);
                }
                else
                {
                    Check("场景里没有烘好的关卡，按数据现场搭建", !level.Adopted);
                }

                Check("玩家存在", level.Player != null);
                CatController cat = level.Player;
                if (cat != null)
                {
                    cat.EnsureComponents();
                    Check("玩家有刚体", cat.GetComponent<Rigidbody2D>() != null);
                    Check("玩家有碰撞盒", cat.GetComponent<BoxCollider2D>() != null);
                    Check("玩家有精灵", cat.Renderer != null && cat.Renderer.sprite != null);
                }

                // ---- world geometry ---------------------------------------
                int normalSprites = level.NormalRoot.GetComponentsInChildren<SpriteRenderer>(true).Length;
                int mirrorSprites = level.MirrorRoot.GetComponentsInChildren<SpriteRenderer>(true).Length;
                Check("正常世界有地砖（>=100 张）: " + normalSprites, normalSprites >= 100);
                Check("异世界有镜像地砖（>=100 张）: " + mirrorSprites, mirrorSprites >= 100);

                // every world sprite must come from a real asset, or a baked scene
                // cannot be saved into a player build
                int noSprite = 0;
                SpriteRenderer[] worldRenderers = level.NormalRoot.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < worldRenderers.Length; i++)
                {
                    if (worldRenderers[i].sprite == null) noSprite++;
                }
                Check("正常世界没有丢失的贴图: " + noSprite + " 个为空", noSprite == 0);
                int entityNoSprite = 0;
                for (int i = 0; i < level.Entities.Count; i++)
                {
                    SpriteRenderer sr = level.Entities[i].Renderer;
                    if (sr != null && sr.enabled && sr.sprite == null) entityNoSprite++;
                }
                Check("可互动物件没有丢失的贴图: " + entityNoSprite + " 个为空", entityNoSprite == 0);

                // ---- entities ---------------------------------------------
                int hidden = 0, hiddenMirror = 0, dials = 0, cages = 0, gates = 0, signs = 0;
                for (int i = 0; i < level.Entities.Count; i++)
                {
                    if (level.Entities[i] is HiddenSpot)
                    {
                        hidden++;
                        if (level.Entities[i].Side == WorldSide.MirrorOnly) hiddenMirror++;
                    }
                    if (level.Entities[i] is Dial) dials++;
                    if (level.Entities[i] is Cage) cages++;
                    if (level.Entities[i] is Gate) gates++;
                    if (level.Entities[i] is SignPost) signs++;
                }
                Check("三处痕迹（其中 1 处在异世界）: " + hidden + "/" + hiddenMirror, hidden == 3 && hiddenMirror == 1);
                Check("三个数字盘", dials == 3);
                Check("一个笼子", cages == 1);
                Check("一道闸门", gates == 1);
                Check("告示牌 " + signs + " 块", signs >= 5);
                Check("两个谜题", level.Puzzles.Count == 2);

                // ---- art and audio actually loaded -------------------------
                Sprite kitty = SpriteBank.Get("cat_kitty_idle");
                Check("角色美术已载入（非替身）", kitty != null && kitty.name == "cat_kitty_idle");
                Sprite tile = SpriteBank.Get("tile_panda");
                Check("地砖美术已载入（非替身）", tile != null && tile.name == "tile_panda");
                AudioClip meow = AudioBank.Get("meow");
                Check("音效已载入（时长 > 0.2s）", meow != null && meow.length > 0.2f);

                // ---- camera ------------------------------------------------
                Camera cam = Camera.main;
                Check("正交相机 size=5.6", cam != null && cam.orthographic &&
                      Mathf.Approximately(cam.orthographicSize, GameConfig.CameraSize));

                // ---- 1) the mirror flip really changes physics -------------
                WorldManager worlds = gm.Worlds;
                Check("重力初始向下", Physics2D.gravity.y < 0f);
                worlds.Flip();
                Check("翻转后重力向上", Physics2D.gravity.y > 0f);
                Check("翻转后异世界变成实体", IsSolid(level.MirrorRoot) && !IsSolid(level.NormalRoot));
                Check("翻转后异世界物体不再是幽灵",
                      level.FindAs<Cage>("cage") != null && !level.FindAs<Cage>("cage").Ghost);
                Check("翻转后正常世界物体变成幽灵",
                      level.FindAs<Dial>("d1") != null && level.FindAs<Dial>("d1").Ghost);
                worlds.Flip();
                Check("翻回来重力向下", Physics2D.gravity.y < 0f);
                Check("翻回来正常世界是实体", IsSolid(level.NormalRoot) && !IsSolid(level.MirrorRoot));

                // ---- 2) 观察找物：喵叫只揭开当前世界的痕迹 -----------------
                PuzzleBase findPuzzle = PuzzleOf(level, PuzzleKind.HiddenObjects);
                HiddenSpot h1 = level.FindAs<HiddenSpot>("h1");
                HiddenSpot h2 = level.FindAs<HiddenSpot>("h2");
                HiddenSpot h3 = level.FindAs<HiddenSpot>("h3");

                cat.Teleport(new Vector2(8f, -2.6f));
                cat.Interactor.Meow();
                Step(level, 0.05f);
                Check("正常世界喵叫揭开两处痕迹", h1.Revealed && h2.Revealed);
                Check("喵叫揭不开异世界的痕迹", !h3.Revealed);
                Check("只找到两处时谜题未解", findPuzzle != null && !findPuzzle.Solved);

                worlds.Flip();
                cat.Teleport(new Vector2(27f, 2.2f));
                cat.Interactor.Meow();
                Step(level, 0.05f);
                Check("异世界喵叫揭开第三处痕迹", h3.Revealed);
                Check("三处集齐后观察找物谜题解开", findPuzzle != null && findPuzzle.Solved);
                Gate gate = level.FindAs<Gate>("gate");
                Check("闸门随之升起", gate != null && gate.Opened);

                // ---- 3) 数字锁：拨成 3-4-1 ---------------------------------
                PuzzleBase lockPuzzle = PuzzleOf(level, PuzzleKind.NumberLock);
                Dial d1 = level.FindAs<Dial>("d1");
                Dial d2 = level.FindAs<Dial>("d2");
                Dial d3 = level.FindAs<Dial>("d3");
                Cage cage = level.FindAs<Cage>("cage");

                Check("笼子一开始是锁着的", cage != null && !cage.Opened);
                SetDial(d1, 3);
                SetDial(d2, 4);
                SetDial(d3, 3);
                Step(level, 0.05f);
                Check("3-4-3 不会开锁", lockPuzzle != null && !lockPuzzle.Solved);
                SetDial(d3, 1);
                Step(level, 0.05f);
                Check("3-4-1 解开数字锁", lockPuzzle != null && lockPuzzle.Solved);
                Check("笼子打开了", cage != null && cage.Opened);

                // ---- 4) 关卡可以通关 ---------------------------------------
                // the cage hangs at y = 0.4 in 异世界, which is inside the band the
                // upside-down cat can reach (feet 2.08 down to about -0.3)
                float cageY = cage != null ? cage.Position.y : 99f;
                Check("笼子在异世界可触及的高度区间内: y=" + cageY, cageY > 0f && cageY < 2.6f);
                Check("关卡尚未标记完成", !level.Completed);
                cat.Teleport(new Vector2(cage.Position.x, cage.Position.y));
                gm.CheckCageForTest(cat);
                Check("碰到笼子即算救回，关卡完成", gm.State == GameState.Win ||
                      gm.State == GameState.LevelComplete);
                Check("存档记录了熊猫", SaveSystem.IsRescued(0));

                // ---- 5) 坐标显示 -------------------------------------------
                CoordinateHud coords = gm.GetComponent<CoordinateHud>();
                Check("坐标面板已创建", coords != null);
                Transform hudCanvas = gm.Hud != null && gm.Hud.Canvas != null ? gm.Hud.Canvas.transform : null;
                Check("坐标面板挂在 HUD 上",
                      hudCanvas != null && hudCanvas.Find("Coordinates") != null);
                GameObject axes = GameObject.Find("Axes");
                Check("坐标轴已画在场景里", axes != null);

                // ---- 6) 第二关：袋鼠区（三个谜题 + 一段弹跳路线）----------
                Check("关卡库有两关", LevelLibrary.Count == 2);
                gm.LoadLevel(1);
                LevelInstance l2 = gm.Level;
                Check("第二关已建立", l2 != null && l2.Def != null && l2.Def.Id == "L2");
                if (l2 == null) { SaveSystem.Restore(savedUnlocked, savedMask); Finish(root, null); return; }

                CatController cat2 = l2.Player;
                if (cat2 != null) cat2.EnsureComponents();

                BouncePad pad = l2.FindAs<BouncePad>("bounce");
                PushableBlock crate = l2.FindAs<PushableBlock>("crate");
                PressurePlate plate = l2.FindAs<PressurePlate>("plate");
                Gate gate1 = l2.FindAs<Gate>("gate1");
                Gate gate2 = l2.FindAs<Gate>("gate2");
                Cage cage2 = l2.FindAs<Cage>("cage");
                Check("第二关有石块 / 铁板 / 两道闸门 / 笼子 / 弹跳蘑菇",
                      crate != null && plate != null && gate1 != null && gate2 != null &&
                      cage2 != null && pad != null);
                Check("第二关有三个谜题（观察找物 / 推石块 / 顺序排列）", l2.Puzzles.Count == 3);
                Check("闸门一共两道: " + CountOf<Gate>(l2), CountOf<Gate>(l2) == 2);
                Check("笼子一个: " + CountOf<Cage>(l2), CountOf<Cage>(l2) == 1);
                Check("踏板五块（1 块给推石块 + 4 块给顺序排列）: " + CountOf<PressurePlate>(l2),
                      CountOf<PressurePlate>(l2) == 5);
                Check("第二关有 3 处落点痕迹，其中 1 处在异世界",
                      CountOf<HiddenSpot>(l2) == 3 && CountMirror<HiddenSpot>(l2) == 1);
                Check("两道闸门一开始都关着", gate1 != null && !gate1.Opened && gate2 != null && !gate2.Opened);
                Check("笼子一开始锁着", cage2 != null && !cage2.Opened);
                Check("异世界的笼子挂在 y=0.4", cage2 != null && Mathf.Abs(cage2.Position.y - 0.4f) < 0.01f);
                Check("断崖两侧都有地面、中间没有", HasSolid(l2, 20f) && HasSolid(l2, 40f) && !HasSolid(l2, 30f));

                // ---- 弹跳蘑菇：方向跟着重力走 -----------------------------
                Check("弹跳蘑菇只在异世界存在", pad != null && pad.Side == WorldSide.MirrorOnly);
                if (pad != null)
                {
                    cat2.Teleport(pad.Position);
                    Check("正常世界里蘑菇是幽灵，弹不动", pad.Ghost && !pad.TryBounce(cat2));
                }

                // ---- P1 观察找物：喵叫只揭开当前世界的落点 -----------------
                PuzzleBase findPuzzle2 = PuzzleOf(l2, PuzzleKind.HiddenObjects);
                Check("第二关的第一个谜题是观察找物", findPuzzle2 != null);
                HiddenSpot k1 = l2.FindAs<HiddenSpot>("k1");
                HiddenSpot k2 = l2.FindAs<HiddenSpot>("k2");
                HiddenSpot k3 = l2.FindAs<HiddenSpot>("k3");

                cat2.Teleport(new Vector2(7f, -2.6f));
                cat2.Interactor.Meow();
                Step(l2, 0.05f);
                Check("正常世界喵叫揭开两处落点", k1.Revealed && k2.Revealed);
                Check("喵叫揭不开异世界的落点", !k3.Revealed);
                Check("只找到两处时谜题未解", findPuzzle2 != null && !findPuzzle2.Solved);

                gm.Worlds.Flip();
                cat2.Teleport(new Vector2(12f, 1.0f));
                cat2.Interactor.Meow();
                Step(l2, 0.05f);
                Check("异世界喵叫揭开第三处落点", k3.Revealed);
                Check("三处集齐后观察找物解开", findPuzzle2 != null && findPuzzle2.Solved);
                Check("第一道闸门随之升起", gate1 != null && gate1.Opened);

                // ---- 弹跳蘑菇真的会把猫弹出去 -----------------------------
                if (pad != null)
                {
                    cat2.Teleport(pad.Position);
                    bool fired = pad.TryBounce(cat2);
                    Rigidbody2D padBody = cat2.GetComponent<Rigidbody2D>();
                    float vy = padBody != null ? padBody.velocity.y : 0f;
                    Check("异世界里蘑菇把猫弹向重力反方向（vy < 0）: vy=" + vy.ToString("0.0"),
                          fired && vy < -1f);
                }

                // ---- P2 组合运用：石块要被推上"异世界的铁板" -----------------
                PuzzleBase pushPuzzle = PuzzleOf(l2, PuzzleKind.PushBlock);
                Check("第二关是推石块谜题", pushPuzzle != null);
                Check("铁板只存在于异世界", plate != null && plate.Side == WorldSide.MirrorOnly);

                Rigidbody2D crateBody = crate != null ? crate.GetComponent<Rigidbody2D>() : null;
                Check("石块有刚体（可以被推）", crateBody != null);
                if (crateBody != null && plate != null)
                {
                    crateBody.position = new Vector2(plate.Position.x, plate.Position.y - 0.3f);
                }
                Step(l2, 0.05f);
                Check("石块推上异世界的铁板后谜题解开", pushPuzzle != null && pushPuzzle.Solved);
                Check("第二道闸门升起", gate2 != null && gate2.Opened);

                // ---- P3 顺序排列：两界的四块踏板，限时依次踩中 ---------------
                PuzzleBase seqPuzzle = PuzzleOf(l2, PuzzleKind.Sequence);
                Check("第二关的第三个谜题是顺序排列", seqPuzzle != null);
                PressurePlate n1 = l2.FindAs<PressurePlate>("n1");
                PressurePlate m1 = l2.FindAs<PressurePlate>("m1");
                PressurePlate n2 = l2.FindAs<PressurePlate>("n2");
                PressurePlate m2 = l2.FindAs<PressurePlate>("m2");
                Check("四块顺序踏板都在", n1 != null && m1 != null && n2 != null && m2 != null);
                Check("其中两块贴在异世界的天花板上",
                      m1 != null && m1.Side == WorldSide.MirrorOnly &&
                      m2 != null && m2.Side == WorldSide.MirrorOnly);

                // 先踩错的：直接踩第二块，应该整组重置
                gm.Worlds.Flip();               // 回到正常世界
                StandAt(l2, cat2, 41f, -2.59f);
                StandAt(l2, cat2, 36f, -0.5f);
                Check("顺序踩错会整组重置: " + seqPuzzle.ProgressText, seqPuzzle.ProgressText.StartsWith("锚点 0"));
                Check("重置后踏板都没锁上", n1 != null && !n1.Latched && n2 != null && !n2.Latched);

                // 正确顺序：正常 36 → 异世界 38.5 → 正常 41 → 异世界 43.5
                StandAt(l2, cat2, 36f, -2.59f);
                StandAt(l2, cat2, 36f, -0.5f);
                gm.Worlds.Flip();
                StandAt(l2, cat2, 38.5f, 2.59f);
                StandAt(l2, cat2, 38.5f, 1.5f);
                gm.Worlds.Flip();
                StandAt(l2, cat2, 41f, -2.59f);
                StandAt(l2, cat2, 41f, -0.5f);
                gm.Worlds.Flip();
                StandAt(l2, cat2, 43.5f, 2.59f);
                Check("四块按顺序踩中后谜题解开", seqPuzzle != null && seqPuzzle.Solved);
                Check("笼子打开了", cage2 != null && cage2.Opened);

                // the cage only exists in 异世界, so the world has to be flipped
                Check("翻过去笼子变成实体", cage2 != null && !cage2.Ghost);
                if (cat2 != null && cage2 != null)
                {
                    cat2.Teleport(cage2.Position);
                    gm.CheckCageForTest(cat2);
                }
                Check("救回袋鼠，第二关完成", SaveSystem.IsRescued(1));

                // ---- 7) 美术：只使用最初的 44 张原始素材
                //       (那一套 251 张的新美术已被弃用，移到了 dsh工作区/ArtSet_New_2026)
                Check("地砖用的是原始素材", RealArt("tile_panda") && RealArt("tile_kangaroo"));
                Check("两关用到的装饰图都在原始素材里",
                      RealArt("bamboo") && RealArt("block") && RealArt("gate") &&
                      RealArt("icon_paw") && RealArt("icon_bell"));
                Check("互动物件用的是原始素材",
                      RealArt("lever_left") && RealArt("dial") && RealArt("plate_up") &&
                      RealArt("block") && RealArt("cage") && RealArt("gate"));
                Check("背景用的是原始三层", RealArt("bg_sky") && RealArt("bg_hills") &&
                                            RealArt("bg_exhibit") && RealArt("bg_clouds"));
                Check("Kitty 的每张原始立绘都还在",
                      RealArt("cat_kitty_idle") && RealArt("cat_kitty_walk") &&
                      RealArt("cat_kitty_jump") && RealArt("cat_kitty_crouch") &&
                      RealArt("cat_kitty_meow"));
                Check("新美术没有混进来（Sequence 取不到帧）",
                      SpriteBank.Sequence("cat_kitty_walk", 6).Length == 0);
            }
            catch (Exception e)
            {
                _failures++;
                Log.AppendLine("异常: " + e);
            }

            SaveSystem.Restore(savedUnlocked, savedMask);
            Finish(root, null);
        }

        // -------------------------------------------------------------------
        static void Finish(GameObject root, object unused)
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            GameObject[] leftovers = UnityEngine.Object.FindObjectsOfType<GameObject>();
            for (int i = 0; i < leftovers.Length; i++)
            {
                if (leftovers[i] == null) continue;
                string n = leftovers[i].name;
                if (n == "KittyZoo" || n.StartsWith("Level_") || n == "MainCamera" ||
                    n == "EventSystem" || n == "HUD" || n == "Menus" || n == "Backdrop")
                {
                    UnityEngine.Object.DestroyImmediate(leftovers[i]);
                }
            }

            string summary = "[SmokeTest] " + (_failures == 0 ? "全部通过" : (_failures + " 项失败")) +
                             "\n" + Log;
            if (_failures == 0) Debug.Log(summary);
            else Debug.LogError(summary);

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures == 0 ? 0 : 1);
            }
        }

        static void Check(string label, bool ok)
        {
            if (!ok) _failures++;
            Log.AppendLine((ok ? "  PASS  " : "  FAIL  ") + label);
        }

        static bool IsSolid(WorldRoot root)
        {
            Collider2D[] cols = root.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && cols[i].enabled) return true;
            }
            return false;
        }

        static PuzzleBase PuzzleOf(LevelInstance level, PuzzleKind kind)
        {
            for (int i = 0; i < level.Puzzles.Count; i++)
            {
                if (level.Puzzles[i].Def != null && level.Puzzles[i].Def.Kind == kind) return level.Puzzles[i];
            }
            return null;
        }

        static void Step(LevelInstance level, float dt)
        {
            for (int i = 0; i < level.Puzzles.Count; i++) level.Puzzles[i].Step(dt);
        }

        /// <summary>Stand the cat somewhere and advance the puzzles one frame.</summary>
        static void StandAt(LevelInstance level, CatController cat, float x, float y)
        {
            if (cat == null) return;
            cat.Teleport(new Vector2(x, y));
            Step(level, 0.05f);
        }

        static int CountOf<T>(LevelInstance level) where T : WorldEntity
        {
            int n = 0;
            for (int i = 0; i < level.Entities.Count; i++)
            {
                if (level.Entities[i] is T) n++;
            }
            return n;
        }

        static int CountMirror<T>(LevelInstance level) where T : WorldEntity
        {
            int n = 0;
            for (int i = 0; i < level.Entities.Count; i++)
            {
                WorldEntity e = level.Entities[i];
                if (e is T && e.Side == WorldSide.MirrorOnly) n++;
            }
            return n;
        }

        /// <summary>Is there a floor slab at this x in 正常世界?  Used to prove the
        /// chasm of 袋鼠区 really is a hole in the ground and not just decoration.</summary>
        static bool HasSolid(LevelInstance level, float x)
        {
            if (level == null || level.NormalRoot == null) return false;
            Collider2D[] cols = level.NormalRoot.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                BoxCollider2D box = cols[i] as BoxCollider2D;
                if (box == null || !box.enabled) continue;
                Vector3 s = box.transform.localScale;
                Vector2 c = new Vector2(box.transform.position.x, box.transform.position.y) +
                            new Vector2(box.offset.x * s.x, box.offset.y * s.y);
                float halfW = Mathf.Abs(box.size.x * s.x) * 0.5f;
                float halfH = Mathf.Abs(box.size.y * s.y) * 0.5f;
                if (x >= c.x - halfW && x <= c.x + halfW && c.y + halfH <= -2.5f) return true;
            }
            return false;
        }

        /// <summary>Is this the real imported asset rather than the procedural
        /// circle SpriteBank builds when the art file is missing?  The stand-in is
        /// always named "&lt;name&gt;(fallback)".</summary>
        static bool RealArt(string name)
        {
            if (!SpriteBank.Has(name)) return false;
            Sprite s = SpriteBank.Get(name);
            return s != null && s.name == name;
        }

        /// <summary>Every name must resolve to a different texture, i.e. the
        /// animation really has that many drawn frames.</summary>
        static bool DistinctArt(params string[] names)
        {
            System.Collections.Generic.HashSet<string> seen =
                new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < names.Length; i++)
            {
                Sprite s = SpriteBank.Get(names[i]);
                if (s == null || s.texture == null) return false;
                if (!seen.Add(s.texture.name)) return false;
            }
            return true;
        }

        static void SetDial(Dial dial, int value)
        {
            if (dial == null) return;
            while (dial.Digit != value) dial.Interact(null);
        }
    }
}
#endif
