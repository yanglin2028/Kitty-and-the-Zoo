// ---------------------------------------------------------------------------
//  CoordinateHud.cs - the X/Y readout.
//
//  Two things, both toggled together with C:
//    · a small panel showing the cat's world position, the grid cell she is
//      standing in and where the mouse points (very handy when you are placing
//      things in LevelLibrary.cs or in the baked scene)
//    · the level axes drawn in the world: a horizontal line along y = 0 (which
//      is also the horizon between the two worlds) and a vertical line at x = 0,
//      with a number every 5 units
//
//  The on/off choice is remembered in PlayerPrefs, and it starts ON because
//  that is what the level authoring workflow wants.
// ---------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UI;

namespace KittyZoo
{
    public class CoordinateHud : MonoBehaviour
    {
        const string PrefKey = "kz_coords";
        const float TickStep = 5f;

        public bool Visible = true;

        Canvas _canvas;
        RectTransform _panel;
        Text _title;
        Text _body;
        LevelInstance _level;
        Transform _axisRoot;
        float _refresh;

        public static bool PrefEnabled
        {
            get { return PlayerPrefs.GetInt(PrefKey, 1) == 1; }
            set
            {
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public void Build(Canvas hudCanvas, LevelInstance level)
        {
            _level = level;
            _canvas = hudCanvas;
            Visible = PrefEnabled;

            // ---- the panel, parked on the right edge ------------------------
            _panel = UiKit.Node(hudCanvas.transform, "Coordinates");
            UiKit.Anchor(_panel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-30f, 90f), new Vector2(330f, 190f));

            Image bg = UiKit.Panel(_panel, "Bg", new Color(0.07f, 0.06f, 0.12f, 0.72f), true);
            UiKit.Stretch(bg.rectTransform);

            _title = UiKit.Label(_panel, "Title", "X / Y 坐标（C 隐藏）", 22, TextAnchor.UpperLeft,
                new Color(0.62f, 0.92f, 1f, 1f));
            UiKit.Anchor(_title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(300f, 28f));

            _body = UiKit.Label(_panel, "Body", "", 22, TextAnchor.UpperLeft,
                new Color(1f, 1f, 1f, 0.92f));
            UiKit.Anchor(_body.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(16f, -44f), new Vector2(300f, 140f));

            BuildAxes();
            Apply();
        }

        // -------------------------------------------------------------------
        void BuildAxes()
        {
            if (_axisRoot != null) Destroy(_axisRoot.gameObject);
            if (_level == null || _level.Def == null) return;

            LevelDef def = _level.Def;
            Rect bounds = def.CameraBounds;
            float xMin = bounds.xMin - 8f;
            float xMax = bounds.xMax + 8f;
            float half = GameConfig.CameraSize + 1f;
            Color axisColour = new Color(0.45f, 0.95f, 1f, 0.5f);

            GameObject rootGo = new GameObject("Axes");
            _axisRoot = rootGo.transform;

            // X axis: the line y = 0, which is also the horizon
            AddBar(new Vector2((xMin + xMax) * 0.5f, 0f), new Vector2(xMax - xMin, 0.05f), axisColour);
            // Y axis: the line x = 0
            AddBar(new Vector2(0f, 0f), new Vector2(0.05f, half * 2f), axisColour);

            // a number every 5 units along x
            for (float x = Mathf.Ceil(xMin / TickStep) * TickStep; x <= xMax; x += TickStep)
            {
                AddLabel(x, 0.32f, Mathf.RoundToInt(x).ToString(), new Color(0.6f, 0.95f, 1f, 0.85f));
            }
            // and a couple up the y axis
            for (float y = -TickStep; y <= TickStep; y += TickStep)
            {
                if (Mathf.Approximately(y, 0f)) continue;
                AddLabel(-0.55f, y, Mathf.RoundToInt(y).ToString(), new Color(0.6f, 0.95f, 1f, 0.85f));
            }
        }

        void AddBar(Vector2 position, Vector2 size, Color colour)
        {
            GameObject go = new GameObject("axis");
            go.transform.SetParent(_axisRoot, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteBank.Pixel;
            sr.color = colour;
            sr.sortingOrder = 2;
        }

        void AddLabel(float x, float y, string text, Color colour)
        {
            GameObject go = new GameObject("tick");
            go.transform.SetParent(_axisRoot, false);
            go.transform.position = new Vector3(x, y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BitmapFont.Make(text, colour, 4);
            sr.sortingOrder = 3;
        }

        // -------------------------------------------------------------------
        void Update()
        {
            if (KeyBindings.Down(GameAction.Coords))
            {
                Visible = !Visible;
                PrefEnabled = Visible;
                AudioBank.Play("pickup", 0.45f, Visible ? 1.5f : 1.1f);
                Apply();
            }

            if (!Visible) return;

            _refresh -= Time.deltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.06f;

            if (_body == null || _level == null) return;
            CatController cat = _level.Player;

            string playerText = "玩家　—";
            string gridText = "格子　—";
            if (cat != null)
            {
                Vector2 p = cat.Center;
                playerText = "玩家　x " + p.x.ToString("0.00") + "　y " + p.y.ToString("0.00");
                gridText = "格子　[" + Mathf.RoundToInt(p.x) + ", " + Mathf.RoundToInt(p.y) + "]";
            }

            string mouseText = "鼠标　—";
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 m = cam.ScreenToWorldPoint(Input.mousePosition);
                mouseText = "鼠标　x " + m.x.ToString("0.00") + "　y " + m.y.ToString("0.00");
            }

            WorldMode mode = _level.Mode;
            _body.text = playerText + "\n" + gridText + "\n" + mouseText + "\n" +
                         "世界　" + (mode == WorldMode.Mirror ? "异世界" : "正常世界") +
                         "　重力 " + (Physics2D.gravity.y > 0f ? "+" : "-");
        }

        void Apply()
        {
            if (_panel != null) _panel.gameObject.SetActive(Visible);
            if (_axisRoot != null) _axisRoot.gameObject.SetActive(Visible);
        }

        public void SetLevel(LevelInstance level)
        {
            _level = level;
            BuildAxes();
            Apply();
        }

        void OnDestroy()
        {
            if (_axisRoot != null) Destroy(_axisRoot.gameObject);
        }
    }
}
