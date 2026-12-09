// ---------------------------------------------------------------------------
//  AutoScreenshot.cs - capture a PNG of the running game, optionally jumping
//  straight into a level and flipping the world first.
//
//  Handy for putting pictures of the level into the assignment document, and
//  used by the automated verification run.  The game behaves completely
//  normally unless one of these flags is present:
//
//    KittyAndTheZoo.exe -autoshot shots\menu.png -autoshotdelay 4
//    KittyAndTheZoo.exe -autoshot shots\level.png  -autolevel 0 -autoshotdelay 4
//    KittyAndTheZoo.exe -autoshot shots\mirror.png -autolevel 0 -autoflip 2 -autoshotdelay 5
// ---------------------------------------------------------------------------
using System.Collections;
using UnityEngine;

namespace KittyZoo
{
    public class AutoScreenshot : MonoBehaviour
    {
        static string _path;
        static float _delay = 4f;
        static float _flipAt = -1f;
        static int _level = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Detect()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autoshot" && i + 1 < args.Length) _path = args[i + 1];
                else if (args[i] == "-autoshotdelay" && i + 1 < args.Length) _delay = Parse(args[i + 1], _delay);
                else if (args[i] == "-autoflip" && i + 1 < args.Length) _flipAt = Parse(args[i + 1], 2f);
                else if (args[i] == "-autolevel" && i + 1 < args.Length) _level = Mathf.RoundToInt(Parse(args[i + 1], 0f));
            }
            if (string.IsNullOrEmpty(_path)) return;

            GameObject go = new GameObject("AutoScreenshot");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<AutoScreenshot>();
        }

        static float Parse(string text, float fallback)
        {
            float value;
            return float.TryParse(text, out value) ? value : fallback;
        }

        void Start()
        {
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            float clock = 0f;
            bool enteredLevel = _level < 0;
            bool flipped = _flipAt <= 0f;

            while (clock < Mathf.Max(0.2f, _delay))
            {
                yield return null;
                clock += Time.deltaTime;

                if (!enteredLevel && clock >= 0.4f)
                {
                    enteredLevel = true;
                    if (GameManager.Instance != null) GameManager.Instance.LoadLevel(_level);
                }
                if (!flipped && clock >= _flipAt)
                {
                    flipped = true;
                    if (GameManager.Instance != null && GameManager.Instance.Worlds != null)
                    {
                        GameManager.Instance.Worlds.Flip();
                    }
                }
            }

            Debug.Log("[KittyZoo] 截图 -> " + _path);
            Debug.Log(Diagnose());
            ScreenCapture.CaptureScreenshot(_path, 1);
            yield return new WaitForSeconds(1.5f);
            Application.Quit();
        }

        /// <summary>Prints the state of the world at capture time - enough to tell
        /// which world is solid, where the cat is and which way gravity pulls.</summary>
        static string Diagnose()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return "[diag] GameManager 不存在";
            if (gm.Level == null) return "[diag] 关卡未载入";

            CatController cat = gm.Level.Player;
            Rigidbody2D body = cat != null ? cat.GetComponent<Rigidbody2D>() : null;
            return "[diag] mode=" + gm.Worlds.Mode +
                   " gravity=" + Physics2D.gravity.y +
                   " state=" + gm.State +
                   " cat=" + (cat != null ? cat.Center.x.ToString("0.00") + "," + cat.Center.y.ToString("0.00") : "none") +
                   " vel=" + (body != null ? body.velocity.x.ToString("0.00") + "," + body.velocity.y.ToString("0.00") : "none") +
                   " catFlipY=" + (cat != null && cat.Renderer != null ? cat.Renderer.flipY.ToString() : "?") +
                   " normalSolid=" + Solid(gm.Level.NormalRoot) +
                   " mirrorSolid=" + Solid(gm.Level.MirrorRoot);
        }

        static bool Solid(WorldRoot root)
        {
            if (root == null) return false;
            Collider2D[] cols = root.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && cols[i].enabled) return true;
            }
            return false;
        }
    }
}
