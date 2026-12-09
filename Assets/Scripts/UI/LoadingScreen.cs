// ---------------------------------------------------------------------------
//  LoadingScreen.cs - the interlude between "开始游戏" and the level.  It
//  covers the screen while the level is built, so the player never sees the
//  world pop into place, and it gives the loading a bit of flavour: the zoo
//  gate, a bouncing cat, and a few tips that rotate while the bar fills.
// ---------------------------------------------------------------------------
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KittyZoo
{
    public class LoadingScreen : MonoBehaviour
    {
        static readonly string[] Tips =
        {
            "按 Q 喵一声，藏在夜色里的痕迹会显形。",
            "F 会把整个世界翻过来 —— 上半屏和下半屏是同一座动物园。",
            "拨石锁的数字：E 或左键 +1，Shift+E 或右键 −1。",
            "按住 A / D 用身体顶石块，它就会往前挪。",
            "蹲下（S）可以钻过排水管，管道通向另一边。",
            "卡住了就按 H，提示会一步一步告诉你该做什么。",
            "所有按键都可以在「按键设置」里改成你顺手的样子。"
        };

        Canvas _canvas;
        CanvasGroup _group;
        Text _title;
        Text _subtitle;
        Text _tip;
        RectTransform _barTrack;
        RectTransform _barFill;
        Image _cat;
        Image _paw;
        float _shown;
        float _spin;

        public bool Running { get; private set; }

        // -------------------------------------------------------------------
        public void Build(Transform parent)
        {
            _canvas = UiKit.CreateCanvas("Loading", 240);
            RectTransform root = _canvas.transform as RectTransform;
            UiKit.Stretch(root);

            // the patterned night sheet, not a flat slab of colour
            UiKit.Backdrop(root, "Bg", "ui_loading", Color.white);

            _cat = UiKit.PictureIfExists(root, "Cat", "cat_idle_0");
            if (_cat != null)
            {
                UiKit.Anchor(_cat.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(0f, 236f), new Vector2(108f, 108f));
            }

            _title = UiKit.Label(root, "Title", "KITTY AND THE ZOO", 54, TextAnchor.MiddleCenter,
                new Color(0.98f, 0.95f, 0.88f, 1f), FontStyle.Normal);
            UiKit.Anchor(_title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1200f, 70f));

            _subtitle = UiKit.Label(root, "Subtitle", "正在进入展馆…", 30, TextAnchor.MiddleCenter,
                new Color(0.80f, 0.78f, 0.92f, 1f));
            UiKit.Anchor(_subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 88f), new Vector2(1000f, 44f));

            // ---------------- progress bar ----------------
            Image track = UiKit.Panel(root, "BarTrack", new Color(0.16f, 0.14f, 0.24f, 1f), true);
            _barTrack = track.rectTransform;
            UiKit.Anchor(_barTrack, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(760f, 20f));

            Image fill = UiKit.Panel(root, "BarFill", GameConfig.UiGold, true);
            _barFill = fill.rectTransform;
            UiKit.Anchor(_barFill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(-380f, 18f), new Vector2(0f, 12f));

            _paw = UiKit.PictureIfExists(root, "Paw", "key_q");
            if (_paw != null)
            {
                _paw.color = new Color(1f, 1f, 1f, 0.85f);
                UiKit.Anchor(_paw.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(26f, 26f));
            }

            _tip = UiKit.Label(root, "Tip", "", 24, TextAnchor.MiddleCenter,
                new Color(0.72f, 0.70f, 0.84f, 1f));
            UiKit.Anchor(_tip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(1200f, 40f));

            _group = UiKit.Group(_canvas.gameObject);
            _group.alpha = 0f;
            _canvas.gameObject.SetActive(false);
        }

        // -------------------------------------------------------------------
        /// <summary>Cover the screen, run the build, then fade away again.</summary>
        public IEnumerator Run(LevelDef def, Action build)
        {
            Running = true;
            _canvas.gameObject.SetActive(true);
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            SetProgress(0f);
            SetTip(0);

            if (_title != null) _title.text = "KITTY AND THE ZOO";
            if (_subtitle != null)
            {
                _subtitle.text = string.IsNullOrEmpty(def.Title)
                    ? "正在进入展馆…"
                    : "正在进入 " + def.Spot;
            }

            // 1. fade in and let the bar run up to 88 % - the level has not been
            //    built yet, this is the part that would otherwise be a frozen
            //    editor frame
            float t = 0f;
            while (t < 0.65f)
            {
                t += Time.unscaledDeltaTime;
                _group.alpha = Mathf.Clamp01(t / 0.22f);
                SetProgress(Mathf.SmoothStep(0f, 0.88f, Mathf.Clamp01(t / 0.65f)));
                SetTip(Mathf.FloorToInt(t / 0.9f));
                Bob(t);
                yield return null;
            }

            // 2. the actual work - the screen is fully covered here
            SetProgress(0.88f);
            yield return null;
            if (build != null) build();
            yield return null;

            // 3. settle at 100 %, hold for a moment, fade out
            float t2 = 0f;
            while (t2 < 0.45f)
            {
                t2 += Time.unscaledDeltaTime;
                SetProgress(Mathf.SmoothStep(0.88f, 1f, Mathf.Clamp01(t2 / 0.18f)));
                if (t2 > 0.22f) _group.alpha = 1f - Mathf.Clamp01((t2 - 0.22f) / 0.23f);
                Bob(1f + t2);
                yield return null;
            }

            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _canvas.gameObject.SetActive(false);
            Running = false;
        }

        /// <summary>Leave the screen hidden without a build (e.g. returning to the menu).</summary>
        public void HideImmediate()
        {
            if (_canvas == null) return;
            StopAllCoroutines();
            Running = false;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _canvas.gameObject.SetActive(false);
        }

        // -------------------------------------------------------------------
        void SetProgress(float value)
        {
            _shown = Mathf.Clamp01(value);
            if (_barFill == null) return;
            float w = _barTrack != null ? _barTrack.sizeDelta.x : 760f;
            _barFill.sizeDelta = new Vector2(w * _shown, 12f);
        }

        void SetTip(int index)
        {
            if (_tip == null || Tips.Length == 0) return;
            _tip.text = Tips[Mathf.Abs(index) % Tips.Length];
        }

        void Bob(float t)
        {
            if (_cat != null)
            {
                float y = 236f + Mathf.Sin(t * 5.2f) * 9f;
                Vector2 p = _cat.rectTransform.anchoredPosition;
                _cat.rectTransform.anchoredPosition = new Vector2(p.x, y);
            }

            _spin += Time.unscaledDeltaTime * 120f;
            if (_paw != null) _paw.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _spin);
        }
    }
}
