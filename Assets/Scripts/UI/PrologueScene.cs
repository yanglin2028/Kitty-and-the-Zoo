// ---------------------------------------------------------------------------
//  PrologueScene.cs - the story cold open.
//
//  A wordless camera drifting across the closed zoo at night, with a few lines
//  of narration: Vex takes an animal from every house, only Kitty can see the
//  world under the horizon, four babies have to come home.  No control is
//  handed to the player; the whole thing is one timeline.  Holding Space (or
//  whatever Jump is bound to) for a moment cuts it short.
// ---------------------------------------------------------------------------
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KittyZoo
{
    public class PrologueScene : MonoBehaviour
    {
        public Canvas Canvas;

        RectTransform _root;
        CanvasGroup _group;

        // stage layers
        Image _sky, _hills, _exhibit, _mirrorSky, _mirrorHills, _mirrorExhibit;
        Image _horizon, _vex, _panda, _kitty, _black;
        RectTransform _stage;

        // text
        Text _title, _line, _sub;

        // letterbox
        Image _barTop, _barBottom;

        // skip affordance
        RectTransform _skipRoot;
        Image _skipFill;
        Text _skipText;

        bool _playing;
        float _hold;
        float _holdNeed = 1.1f;
        bool _skipBeat;             // a click asks the beat in flight to end now
        float _inputDelay;          // ignore the click that started the replay
        Action _onDone;
        Coroutine _routine;

        const float BarHeight = 96f;

        // -------------------------------------------------------------------
        public void Build(Transform parent)
        {
            Canvas = UiKit.CreateCanvas("Prologue", 260);
            _root = UiKit.Node(Canvas.transform, "Root");
            UiKit.Stretch(_root);
            _group = UiKit.Group(_root.gameObject);

            // the stage holds every piece of scenery, so the whole picture can
            // drift and breathe as one
            _stage = UiKit.Node(_root, "Stage");
            UiKit.Stretch(_stage);

            _sky = Img(_stage, "Sky", "bg_sky", Color.white);
            SetRect(_sky, new Vector2(1980f, 1240f), new Vector2(0f, 30f));

            _mirrorSky = Img(_stage, "MirrorSky", "sky_mirror", new Color(1f, 1f, 1f, 0f));
            SetRect(_mirrorSky, new Vector2(1980f, 1240f), new Vector2(0f, 30f));

            _hills = Img(_stage, "Hills", "bg_hills", Color.white);
            SetRect(_hills, new Vector2(2300f, 620f), new Vector2(0f, -160f));

            _mirrorHills = Img(_stage, "MirrorHills", "hills_mirror", new Color(1f, 1f, 1f, 0f));
            SetRect(_mirrorHills, new Vector2(2300f, 620f), new Vector2(0f, 300f));
            _mirrorHills.rectTransform.localScale = new Vector3(1f, -1f, 1f);

            _exhibit = Img(_stage, "Exhibit", "bg_exhibit", Color.white);
            SetRect(_exhibit, new Vector2(2300f, 600f), new Vector2(0f, -240f));

            _mirrorExhibit = Img(_stage, "MirrorExhibit", "exhibit_mirror", new Color(1f, 1f, 1f, 0f));
            SetRect(_mirrorExhibit, new Vector2(2300f, 600f), new Vector2(0f, 380f));
            _mirrorExhibit.rectTransform.localScale = new Vector3(1f, -1f, 1f);

            // the line that splits the two worlds
            _horizon = Img(_stage, "Horizon", "ui_divider", new Color(1f, 0.86f, 0.55f, 0f));
            SetRect(_horizon, new Vector2(2400f, 26f), new Vector2(0f, 40f));

            _vex = Img(_stage, "Vex", "cat_vex_idle", Color.white);
            SetRect(_vex, new Vector2(300f, 300f), new Vector2(-1500f, -300f));
            _vex.color = new Color(1f, 1f, 1f, 0f);

            _panda = Img(_stage, "Panda", "animal_panda", Color.white);
            SetRect(_panda, new Vector2(170f, 170f), new Vector2(-1270f, -346f));
            _panda.color = new Color(1f, 1f, 1f, 0f);

            _kitty = Img(_stage, "Kitty", "cat_idle_0", Color.white);
            SetRect(_kitty, new Vector2(270f, 270f), new Vector2(240f, -300f));
            _kitty.color = new Color(1f, 1f, 1f, 0f);

            // ---- text ----
            _title = UiKit.LabelShadowed(_root, "Title", "", 68, TextAnchor.MiddleCenter, GameConfig.Paper);
            UiKit.Anchor(_title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1500f, 110f));
            _title.fontStyle = FontStyle.Bold;
            _title.color = new Color(1f, 1f, 1f, 0f);

            _line = UiKit.LabelShadowed(_root, "Line", "", 36, TextAnchor.MiddleCenter,
                new Color(0.98f, 0.96f, 0.92f, 1f));
            UiKit.Anchor(_line.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 216f), new Vector2(1560f, 60f));
            _line.color = new Color(1f, 1f, 1f, 0f);

            _sub = UiKit.LabelShadowed(_root, "Sub", "", 28, TextAnchor.MiddleCenter,
                new Color(0.86f, 0.88f, 1f, 1f));
            UiKit.Anchor(_sub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 166f), new Vector2(1560f, 44f));
            _sub.color = new Color(1f, 1f, 1f, 0f);

            // ---- letterbox ----
            _barTop = UiKit.Panel(_root, "BarTop", Color.black, false);
            UiKit.Anchor(_barTop.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, BarHeight));
            _barBottom = UiKit.Panel(_root, "BarBottom", Color.black, false);
            UiKit.Anchor(_barBottom.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, BarHeight));

            // ---- hold-to-skip ----
            _skipRoot = UiKit.Node(_root, "Skip");
            UiKit.Anchor(_skipRoot, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, BarHeight + 22f), new Vector2(340f, 96f));
            _skipText = UiKit.LabelShadowed(_skipRoot, "SkipText",
                "左键　下一段\n长按空格　跳过", 22,
                TextAnchor.LowerRight, new Color(1f, 1f, 1f, 0.62f));
            UiKit.Anchor(_skipText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-28f, -6f), new Vector2(300f, 62f));

            Image track = UiKit.Panel(_skipRoot, "Track", new Color(1f, 1f, 1f, 0.18f), false);
            UiKit.Anchor(track.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-28f, 8f), new Vector2(240f, 6f));
            _skipFill = UiKit.Panel(_skipRoot, "Fill", new Color(1f, 0.8f, 0.35f, 0.95f), false);
            UiKit.Anchor(_skipFill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, 6f));
            _skipFill.transform.SetParent(track.transform, false);
            _skipFill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _skipFill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _skipFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _skipFill.rectTransform.anchoredPosition = Vector2.zero;
            _skipFill.rectTransform.sizeDelta = new Vector2(0f, 6f);
            _skipRoot.gameObject.SetActive(false);

            // fade-to-black curtain, above the scenery but below the text bars
            _black = UiKit.Panel(_root, "Black", Color.black, false);
            UiKit.Stretch(_black.rectTransform);
            _black.transform.SetSiblingIndex(_root.childCount - 3);

            Canvas.gameObject.SetActive(false);
        }

        // -------------------------------------------------------------------
        public bool Playing { get { return _playing; } }

        public void Play(Action onDone)
        {
            _onDone = onDone;
            Time.timeScale = 1f;
            Canvas.gameObject.SetActive(true);
            _playing = true;
            _hold = 0f;
            _skipBeat = false;
            _inputDelay = 0.35f;
            ResetStage();
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Timeline());
        }

        public void ForceFinish()
        {
            if (!_playing) return;
            Finish();
        }

        void Finish()
        {
            if (!_playing) return;
            _playing = false;
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            SaveSystem.PrologueSeen = true;
            Canvas.gameObject.SetActive(false);
            AudioBank.Play("pickup", 0.35f, 0.8f);
            Action done = _onDone;
            _onDone = null;
            if (done != null) done();
        }

        void Update()
        {
            if (!_playing) return;

            _inputDelay -= Time.unscaledDeltaTime;
            if (_inputDelay <= 0f && Input.GetMouseButtonDown(0)) _skipBeat = true;
            if (Input.GetMouseButtonDown(1)) _skipBeat = true;

            bool held = Input.GetKey(KeyCode.Space) || KeyBindings.Held(GameAction.Jump);
            _hold = Mathf.Clamp01(_hold + (held ? Time.unscaledDeltaTime / _holdNeed : -Time.unscaledDeltaTime * 2.5f));

            if (_skipRoot != null && !_skipRoot.gameObject.activeSelf) _skipRoot.gameObject.SetActive(true);
            if (_skipFill != null)
            {
                RectTransform t = _skipFill.rectTransform.parent as RectTransform;
                float w = t != null ? t.sizeDelta.x : 240f;
                _skipFill.rectTransform.sizeDelta = new Vector2(w * _hold, 6f);
            }
            if (_skipText != null)
            {
                Color c = _skipText.color;
                c.a = Mathf.Lerp(0.55f, 1f, _hold);
                _skipText.color = c;
            }

            if (_hold >= 1f) Finish();
        }

        // -------------------------------------------------------------------
        //  timeline
        // -------------------------------------------------------------------
        IEnumerator Timeline()
        {
            _group.alpha = 1f;
            AudioBank.Play("ambient", 0.5f, 1f);

            yield return FadeBlack(1f, 0f, 1.2f);

            // 1. what this place is, and when
            yield return Say("大连森林动物园", "闭馆之后 · 一个没有游客的夜晚", 3.4f, true);
            yield return Clear(0.6f);

            // 2. the empty park
            StartCoroutine(Drift(new Vector2(-70f, 0f), 34f));
            yield return Say("夜班的灯还亮着，园里一个人也没有。", null, 3.4f);

            // 3. Vex takes one out of every house
            StartCoroutine(MoveTo(_vex, new Vector2(-430f, -300f), 3.2f, 0f, 1f));
            yield return Say("黑猫 Vex 从每个馆里叼走了一只小动物。", null, 3.6f);
            StartCoroutine(FadeImage(_panda, 1f, 0.9f));
            yield return Say("没有人看见。", null, 2.8f);
            StartCoroutine(FadeImage(_panda, 0f, 1.2f));
            StartCoroutine(FadeImage(_vex, 0f, 1.4f));

            // 4. only Kitty sees the other half
            StartCoroutine(FadeImage(_kitty, 1f, 1.2f));
            yield return Say("除了白猫 Kitty —— 它能看见地平线下面的那个世界。", null, 4.0f);

            // 5. the world under the horizon
            StartCoroutine(FadeImage(_horizon, 0.85f, 1.2f));
            StartCoroutine(FadeImage(_mirrorSky, 0.85f, 2.0f));
            StartCoroutine(FadeImage(_mirrorHills, 0.9f, 2.2f));
            StartCoroutine(FadeImage(_mirrorExhibit, 0.9f, 2.2f));
            yield return Say("地平线以上，是正常世界。", "地平线以下，是倒挂的异世界。", 3.6f);
            yield return Say(null, "两边共用同一套坐标 —— 所以「上下对齐」就是解谜的全部。", 3.6f);
            yield return Clear(0.6f);

            // 6. the promise
            StartCoroutine(FadeImage(_horizon, 0f, 0.8f));
            yield return Say("把四只小动物带回来", "第一站 · 熊猫馆", 3.4f, true);

            yield return FadeBlack(0f, 1f, 1.4f);
            Finish();
        }

        // -------------------------------------------------------------------
        //  stage helpers
        // -------------------------------------------------------------------
        void ResetStage()
        {
            _sky.color = Color.white;
            _mirrorSky.color = new Color(1f, 1f, 1f, 0f);
            _mirrorHills.color = new Color(1f, 1f, 1f, 0f);
            _mirrorExhibit.color = new Color(1f, 1f, 1f, 0f);
            _horizon.color = new Color(1f, 0.86f, 0.55f, 0f);
            _vex.color = new Color(1f, 1f, 1f, 0f);
            _panda.color = new Color(1f, 1f, 1f, 0f);
            _kitty.color = new Color(1f, 1f, 1f, 0f);
            _vex.rectTransform.anchoredPosition = new Vector2(-1500f, -300f);
            _stage.anchoredPosition = Vector2.zero;

            _black.color = new Color(0f, 0f, 0f, 1f);
            if (_title != null) _title.color = new Color(1f, 1f, 1f, 0f);
            if (_line != null) _line.color = new Color(1f, 1f, 1f, 0f);
            if (_sub != null) _sub.color = new Color(1f, 1f, 1f, 0f);
            if (_skipFill != null) _skipFill.rectTransform.sizeDelta = new Vector2(0f, 6f);
        }

        static IEnumerator Wait(float t)
        {
            float left = t;
            while (left > 0f) { left -= Time.unscaledDeltaTime; yield return null; }
        }

        IEnumerator FadeBlack(float from, float to, float dur)
        {
            float t = 0f;
            while (t < dur && !_skipBeat)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
                _black.color = new Color(0f, 0f, 0f, a);
                yield return null;
            }
            _black.color = new Color(0f, 0f, 0f, to);
        }

        IEnumerator FadeImage(Image img, float to, float dur)
        {
            float from = img.color.a;
            float t = 0f;
            while (t < dur && !_skipBeat)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
                img.color = new Color(img.color.r, img.color.g, img.color.b, a);
                yield return null;
            }
            img.color = new Color(img.color.r, img.color.g, img.color.b, to);
        }

        IEnumerator FadeText(Text label, float from, float to, float dur)
        {
            Color c = label.color;
            float t = 0f;
            while (t < dur && !_skipBeat)
            {
                t += Time.unscaledDeltaTime;
                c.a = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
                label.color = c;
                yield return null;
            }
            c.a = to;
            label.color = c;
        }

        /// <summary>A beat that can be cut short: the wait gives up as soon as a
        /// click asks for the next shot.</summary>
        IEnumerator Hold(float seconds)
        {
            float left = seconds;
            while (left > 0f && !_skipBeat)
            {
                left -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>One narration beat: fade the line in, fade the secondary line,
        /// hold it, then spend any click that arrived during it.</summary>
        IEnumerator Say(string line, string sub, float hold, bool title = false)
        {
            if (title)
            {
                if (line != null) _title.text = line;
                yield return FadeText(_title, _title.color.a, line == null ? 0f : 1f, 0.85f);
            }
            else
            {
                if (line != null) _line.text = line;
                yield return FadeText(_line, _line.color.a, line == null ? 0f : 1f, 0.85f);
            }

            if (sub != null)
            {
                Text slot = title ? _line : _sub;
                slot.text = sub;
                yield return FadeText(slot, slot.color.a, 1f, 0.85f);
            }
            else if (!title && _sub.color.a > 0.01f)
            {
                yield return FadeText(_sub, _sub.color.a, 0f, 0.45f);
            }

            yield return Hold(hold);
            _skipBeat = false;
        }

        IEnumerator Clear(float dur)
        {
            StartCoroutine(FadeText(_title, _title.color.a, 0f, dur));
            StartCoroutine(FadeText(_line, _line.color.a, 0f, dur));
            yield return FadeText(_sub, _sub.color.a, 0f, dur);
        }

        IEnumerator Drift(Vector2 delta, float dur)
        {
            Vector2 from = _stage.anchoredPosition;
            Vector2 to = from + delta;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                _stage.anchoredPosition = Vector2.Lerp(from, to, Mathf.Clamp01(t / dur));
                yield return null;
            }
            _stage.anchoredPosition = to;
        }

        IEnumerator MoveTo(Image img, Vector2 to, float dur, float fromAlpha, float toAlpha)
        {
            Vector2 from = img.rectTransform.anchoredPosition;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                img.rectTransform.anchoredPosition = Vector2.Lerp(from, to, k);
                float a = Mathf.Lerp(fromAlpha, toAlpha, k);
                img.color = new Color(1f, 1f, 1f, a);
                yield return null;
            }
            img.rectTransform.anchoredPosition = to;
            img.color = new Color(1f, 1f, 1f, toAlpha);
        }

        static Image Img(Transform parent, string name, string sprite, Color tint)
        {
            RectTransform rt = UiKit.Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteBank.Get(sprite);
            img.preserveAspect = false;
            img.raycastTarget = false;
            img.color = tint;
            return img;
        }

        static void SetRect(Image img, Vector2 size, Vector2 pos)
        {
            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
