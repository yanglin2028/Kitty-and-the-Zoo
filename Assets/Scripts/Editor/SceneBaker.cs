// ---------------------------------------------------------------------------
//  SceneBaker.cs  (Editor only)
//
//  Turns the level that LevelLibrary describes into ordinary GameObjects inside
//  a real scene, so it can be seen, selected and edited without pressing Play.
//
//    KittyZoo → 生成可编辑关卡场景
//
//  What it creates in the scene:
//    · MainCamera            orthographic, size 5.6, parked at z = -10
//    · Backdrop              sky / clouds / hills / exhibit silhouettes
//    · NormalWorld           the level as authored  (solid in 正常世界)
//    · MirrorWorld           the same level mirrored across the horizon
//    · Entities              dials, signs, traces, gate, cage, Vex ...
//    · Kitty                 the player, with her collider and sprite
//    · BakedLevel            a marker holding the references above
//
//  At runtime GameManager sees the BakedLevel marker and *adopts* what is in the
//  scene instead of building a copy, so editor edits are what you play.  Delete
//  the marker (or open an empty scene) and the game falls back to building the
//  level from LevelLibrary.
// ---------------------------------------------------------------------------
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KittyZoo
{
    public static class SceneBaker
    {
        public const string SceneFolder = "Assets/Scenes";
        /// <summary>The baked scene is its own file, so a scene you already had is
        /// never overwritten.</summary>
        public const string ScenePath = SceneFolder + "/CoreLevel.unity";
        const string LegacyScenePath = SceneFolder + "/Main.unity";

        [MenuItem("KittyZoo/生成可编辑关卡场景/熊猫馆（第一关）", false, 4)]
        public static void BakeLevel1()
        {
            BakeMenu(0);
        }

        [MenuItem("KittyZoo/生成可编辑关卡场景/袋鼠区（第二关）", false, 5)]
        public static void BakeLevel2()
        {
            BakeMenu(1);
        }

        static void BakeMenu(int levelIndex)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BakeInternal(levelIndex, true);
        }

        /// <summary>Batch-mode entry point:
        /// -executeMethod KittyZoo.SceneBaker.BakeFromCommandLine</summary>
        public static void BakeFromCommandLine()
        {
            BakeInternal(0, true);
            SwitchTo2D();
            Debug.Log("[KittyZoo] 批处理：场景已生成，编辑器已切到 2D。");
        }

        static void BakeInternal(int levelIndex, bool verbose)
        {
            LevelDef def = LevelLibrary.Get(levelIndex);

            UnityEngine.SceneManagement.Scene scene =
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- camera ----------------------------------------------------
            GameObject camGo = new GameObject("MainCamera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = GameConfig.CameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.72f, 0.86f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(def.Spawn.x + 1.2f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            CameraRig rig = camGo.AddComponent<CameraRig>();
            rig.Cam = cam;
            rig.Bounds = def.CameraBounds;
            try { camGo.tag = "MainCamera"; }
            catch (System.Exception) { }

            // ---- backdrop --------------------------------------------------
            GameObject backdropGo = new GameObject("Backdrop");
            Backdrop backdrop = backdropGo.AddComponent<Backdrop>();
            backdrop.Cam = cam;
            backdrop.Theme = def.Theme;
            backdrop.Build();

            // ---- level -----------------------------------------------------
            GameObject levelGo = new GameObject("Level_" + def.Id);
            LevelInstance level = LevelBuilder.Build(def, levelGo.transform);

            BakedLevel baked = levelGo.AddComponent<BakedLevel>();
            baked.LevelId = def.Id;
            baked.NormalRoot = level.NormalRoot;
            baked.MirrorRoot = level.MirrorRoot;
            baked.EntityRoot = level.EntityRoot;

            // ---- player ----------------------------------------------------
            GameObject catGo = new GameObject("Kitty");
            CatController cat = catGo.AddComponent<CatController>();
            cat.EnsureComponents();
            cat.Level = level;
            level.Player = cat;
            catGo.transform.position = new Vector3(def.Spawn.x, def.Spawn.y, 0f);

            // ---- make the scene look the way the game starts ---------------
            backdrop.SetMode(WorldMode.Normal);
            level.ApplyMode(WorldMode.Normal);
            level.NormalRoot.SetSolid(true);
            level.MirrorRoot.SetSolid(false);
            Physics2D.gravity = new Vector2(0f, -GameConfig.Gravity);

            rig.Target = catGo.transform;

            // ---- make sure nothing in the scene refers to a code-made object ---
            // A Sprite created with Sprite.Create has no asset behind it, and a scene
            // holding such a reference cannot be serialised into a player build (it
            // comes out as a corrupt level file).  Anything like that is dropped here
            // and rebuilt at runtime instead.
            int stripped = StripRuntimeOnlySprites(levelGo);
            int digits = StripDialDigits(levelGo);

            // ---- save ------------------------------------------------------
            if (!AssetDatabase.IsValidFolder(SceneFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            // this scene goes first in the build list; an older Main.unity is kept
            // at the end rather than deleted, so nothing of the user's is lost
            System.Collections.Generic.List<EditorBuildSettingsScene> scenes =
                new System.Collections.Generic.List<EditorBuildSettingsScene>();
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(LegacyScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(LegacyScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (verbose)
            {
                int solids = level.NormalRoot.GetComponentsInChildren<SpriteRenderer>(true).Length;
                int mirrors = level.MirrorRoot.GetComponentsInChildren<SpriteRenderer>(true).Length;
                int ents = level.Entities.Count;
                Debug.Log("[KittyZoo] 已生成可编辑场景 " + ScenePath +
                          "：正常世界 " + solids + " 个精灵、异世界 " + mirrors +
                          " 个精灵、可互动物件 " + ents + " 个。" +
                          "清理了 " + stripped + " 个非资源贴图引用、" + digits + " 个数字盘数字（运行时会重建）。" +
                          "现在可以直接在 Scene 视图里选中、拖动、替换它们了。");
            }
        }

        /// <summary>Drop sprite references that are not backed by an asset.</summary>
        static int StripRuntimeOnlySprites(GameObject root)
        {
            int stripped = 0;
            SpriteRenderer[] all = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].sprite == null) continue;
                if (AssetDatabase.Contains(all[i].sprite)) continue;
                all[i].sprite = null;
                stripped++;
            }
            return stripped;
        }

        /// <summary>The dial digit is drawn with a code-made sprite, so the child is
        /// removed here and Dial.Rebind() recreates it when the level is adopted.</summary>
        static int StripDialDigits(GameObject root)
        {
            int removed = 0;
            Dial[] dials = root.GetComponentsInChildren<Dial>(true);
            for (int i = 0; i < dials.Length; i++)
            {
                Transform[] kids = dials[i].GetComponentsInChildren<Transform>(true);
                for (int k = 0; k < kids.Length; k++)
                {
                    if (kids[k] != null && kids[k] != dials[i].transform && kids[k].name == "digit")
                    {
                        UnityEngine.Object.DestroyImmediate(kids[k].gameObject);
                        removed++;
                    }
                }
            }
            return removed;
        }

        [MenuItem("KittyZoo/把项目切到 2D 模式", false, 6)]
        public static void SwitchTo2D()
        {
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            EditorSettings.spritePackerMode = SpritePackerMode.Disabled;
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.in2DMode = true;
                SceneView.lastActiveSceneView.Repaint();
            }
            Debug.Log("[KittyZoo] 编辑器已切到 2D 模式（新建物体、Scene 视图操作都按 2D 来）。");
        }
    }
}
#endif
