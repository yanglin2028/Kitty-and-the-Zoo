// ---------------------------------------------------------------------------
//  ProjectSetup.cs  (Editor only)
//
//  Locks the project to the requested 1920 x 1080 window and makes sure the
//  core scene is in the build list.  It runs itself once when the project is
//  first opened, and can be re-run from the KittyZoo menu at any time.
// ---------------------------------------------------------------------------
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KittyZoo
{
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        const string AutoKeyPrefix = "KittyZoo.SetupDone.";

        [InitializeOnLoadMethod]
        static void AutoApplyOnce()
        {
            string key = AutoKeyPrefix + Application.dataPath.GetHashCode();
            if (EditorPrefs.GetBool(key, false)) return;
            EditorPrefs.SetBool(key, true);
            Apply(false);
        }

        [MenuItem("KittyZoo/应用项目设置（1920x1080）", false, 1)]
        public static void ApplyFromMenu()
        {
            Apply(true);
        }

        /// <summary>One command that does everything a fresh clone needs.
        /// Used by the batch-mode verification run:
        /// -executeMethod KittyZoo.ProjectSetup.ApplyEverything</summary>
        [MenuItem("KittyZoo/一键应用全部设置", false, 0)]
        public static void ApplyEverything()
        {
            Apply(true);
            AssetSetup.Apply(true);
            Debug.Log("[KittyZoo] 全部设置已应用完成。");
        }

        public static void Apply(bool verbose)
        {
            PlayerSettings.companyName = "Game Design Basics";
            PlayerSettings.productName = "Kitty and the Zoo";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.forceSingleInstance = false;

            EnsureSceneInBuild();

            if (verbose)
            {
                Debug.Log("[KittyZoo] 项目设置已应用：1920x1080 窗口模式，产品名 " + PlayerSettings.productName);
            }
        }

        static void EnsureSceneInBuild()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == ScenePath)
                {
                    if (!scenes[i].enabled) scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                    return;
                }
            }
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        [MenuItem("KittyZoo/打开核心关卡场景", false, 2)]
        public static void OpenCoreScene()
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                NewEmptyScene();
                return;
            }
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("KittyZoo/重建空的关卡场景", false, 3)]
        public static void NewEmptyScene()
        {
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            UnityEngine.SceneManagement.Scene scene =
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EnsureSceneInBuild();
            Debug.Log("[KittyZoo] 已生成空场景 " + ScenePath +
                      "（游戏本身在运行时自动搭建，场景里不需要放任何东西）");
        }

        [MenuItem("KittyZoo/检查美术与音频资源", false, 20)]
        public static void CheckAssets()
        {
            string[] art =
            {
                "cat_kitty_idle", "cat_kitty_walk", "cat_kitty_jump", "cat_kitty_crouch",
                "cat_kitty_meow", "cat_vex_idle", "animal_panda", "animal_kangaroo",
                "animal_flamingo", "animal_cheetah", "burrow", "cage", "gate",
                "lever_left", "lever_right", "dial", "plate_up", "plate_down", "block",
                "spring", "bamboo", "statue_flamingo", "sign", "hidden_spot", "portal",
                "icon_heart", "icon_bell", "icon_paw", "tile_plaza", "tile_panda",
                "tile_kangaroo", "tile_flamingo", "tile_cheetah", "bg_sky", "bg_clouds",
                "bg_hills", "bg_exhibit", "bg_water", "ui_panel", "ui_panel_dark",
                "ui_btn", "ui_btn_press", "ui_ring"
            };
            string[] audio =
            {
                "meow", "jump", "land", "pickup", "unlock", "error", "flip", "success", "ambient"
            };

            int missing = 0;
            for (int i = 0; i < art.Length; i++)
            {
                if (Resources.Load<Texture2D>("Art/" + art[i]) == null)
                {
                    Debug.LogWarning("[KittyZoo] 缺少美术资源: Assets/Resources/Art/" + art[i] + ".png");
                    missing++;
                }
            }
            for (int i = 0; i < audio.Length; i++)
            {
                if (Resources.Load<AudioClip>("Audio/" + audio[i]) == null)
                {
                    Debug.LogWarning("[KittyZoo] 缺少音频资源: Assets/Resources/Audio/" + audio[i] + ".wav");
                    missing++;
                }
            }

            if (missing == 0) Debug.Log("[KittyZoo] 资源检查通过：美术与音频齐全。");
            else Debug.LogWarning("[KittyZoo] 共缺少 " + missing + " 个资源（游戏会用程序生成的替身继续运行）。");
        }
    }
}
#endif
