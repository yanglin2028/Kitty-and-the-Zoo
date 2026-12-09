// ---------------------------------------------------------------------------
//  UiKit.cs - builds the whole interface in code: canvas, panels, labels,
//  buttons.  Nothing here needs a prefab, which keeps the project to scripts
//  only and makes the UI easy to re-skin.
// ---------------------------------------------------------------------------
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KittyZoo
{
    public static class UiKit
    {
        static Font _font;

        /// <summary>A dynamic font that can draw Chinese, with fallbacks.</summary>
        public static Font MainFont
        {
            get
            {
                if (_font != null) return _font;
                // UI-style CJK faces first: they have wider, flatter strokes that
                // stay legible at HUD sizes, unlike 宋体/SimSun which turns to
                // hairline mush at 24 px.
                string[] wanted =
                {
                    "Microsoft YaHei UI", "HarmonyOS Sans SC", "MiSans",
                    "Source Han Sans SC", "Noto Sans SC", "PingFang SC",
                    "Microsoft YaHei", "微软雅黑",
                    "SimHei", "黑体", "Noto Sans CJK SC", "Arial Unicode MS", "Arial"
                };
                try
                {
                    _font = UnityEngine.Font.CreateDynamicFontFromOSFont(wanted, 42);
                }
                catch (Exception)
                {
                    _font = null;
                }
                if (_font == null)
                {
                    try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
                    catch (Exception) { _font = null; }
                }
                if (_font == null)
                {
                    try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
                    catch (Exception) { _font = null; }
                }
                return _font;
            }
        }

        // -------------------------------------------------------------------
        //  canvas
        // -------------------------------------------------------------------
        public static Canvas CreateCanvas(string name, int sortOrder)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(GameConfig.UiReferenceWidth, GameConfig.UiReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        // -------------------------------------------------------------------
        //  primitives
        // -------------------------------------------------------------------
        public static RectTransform Node(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(200f, 60f);
            rt.localScale = Vector3.one;
            return rt;
        }

        /// <summary>Anchor a rect to a corner/edge. min and max are viewport anchors.</summary>
        public static RectTransform Anchor(RectTransform rt, Vector2 min, Vector2 max,
            Vector2 pivot, Vector2 offset, Vector2 size)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color colour, bool sliced)
        {
            RectTransform rt = Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sliced ? SpriteBank.GetSliced("ui_panel", 26f) : SpriteBank.Pixel;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.color = colour;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A nine-sliced image with an explicit tint — frames, dividers and
        /// other ornaments that come from the art set rather than the palette.</summary>
        public static Image Sliced(Transform parent, string name, string sprite, float border,
            Color tint)
        {
            RectTransform rt = Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteBank.GetSliced(sprite, border);
            img.type = Image.Type.Sliced;
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A full-bleed picture that is allowed to stretch (veils, patterns).</summary>
        public static Image Backdrop(Transform parent, string name, string sprite, Color tint)
        {
            if (!SpriteBank.Has(sprite))
            {
                Image flat = Panel(parent, name, tint, false);
                Stretch(flat.rectTransform);
                return flat;
            }

            RectTransform rt = Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteBank.Get(sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = tint;
            img.raycastTarget = false;
            Stretch(rt);
            return img;
        }

        /// <summary>The thin gold rule used to separate a heading from its body.</summary>
        public static Image Divider(Transform parent, string name, float width)
        {
            Image img = Backdrop(parent, name, "ui_divider", new Color(1f, 1f, 1f, 0.9f));
            Anchor(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 16f));
            return img;
        }

        /// <summary>The dark slate panel used for in-game HUD boxes, with its own
        /// ornamental frame so it reads as the same family as the menu cards.</summary>
        public static Image DarkPanel(Transform parent, string name, bool framed)
        {
            RectTransform rt = Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteBank.GetSliced("ui_panel_dark", 26f);
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = false;

            if (framed && SpriteBank.Has("ui_frame"))
            {
                Image frame = Sliced(rt, "Frame", "ui_frame", 26f, new Color(1f, 0.95f, 0.85f, 0.16f));
                Stretch(frame.rectTransform);
                frame.rectTransform.offsetMin = new Vector2(9f, 9f);
                frame.rectTransform.offsetMax = new Vector2(-9f, -9f);
            }
            return img;
        }

        public static Image Picture(Transform parent, string name, string sprite)
        {
            RectTransform rt = Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteBank.Get(sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Add a picture only when that art actually exists, so optional
        /// decoration never shows a placeholder shape.</summary>
        public static Image PictureIfExists(Transform parent, string name, string sprite)
        {
            if (!SpriteBank.Has(sprite)) return null;
            return Picture(parent, name, sprite);
        }

        /// <summary>A soft dark band behind HUD text: opaque at one screen edge and
        /// fully transparent at the other, so the copy stays readable over the
        /// parallax art without cutting a hard line across it.</summary>
        public static Image FadeBand(Transform parent, string name, bool opaqueAtTop, Color tint)
        {
            RectTransform rt = Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = FadeSprite(opaqueAtTop);
            img.type = Image.Type.Simple;
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        static Sprite _fadeTop;
        static Sprite _fadeBottom;

        static Sprite FadeSprite(bool opaqueAtTop)
        {
            if (opaqueAtTop ? _fadeTop != null : _fadeBottom != null)
                return opaqueAtTop ? _fadeTop : _fadeBottom;
            const int w = 4, h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.name = opaqueAtTop ? "fadeTop" : "fadeBottom";
            for (int y = 0; y < h; y++)
            {
                float t = y / (h - 1f);                 // 0 = bottom row, 1 = top row
                float a = opaqueAtTop ? t : 1f - t;
                a = a * a;
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            Sprite s = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect);
            s.name = tex.name;
            if (opaqueAtTop) _fadeTop = s; else _fadeBottom = s;
            return s;
        }

        public static Text Label(Transform parent, string name, string text, int size,
            TextAnchor anchor, Color colour)
        {
            return Label(parent, name, text, size, anchor, colour, FontStyle.Normal);
        }

        public static Text Label(Transform parent, string name, string text, int size,
            TextAnchor anchor, Color colour, FontStyle style)
        {
            RectTransform rt = Node(parent, name);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = MainFont;
            t.fontSize = size;
            t.fontStyle = style;
            t.text = text;
            t.alignment = anchor;
            t.color = colour;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.15f;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        public static Text LabelShadowed(Transform parent, string name, string text, int size,
            TextAnchor anchor, Color colour)
        {
            return LabelShadowed(parent, name, text, size, anchor, colour, FontStyle.Normal);
        }

        /// <summary>Text with a soft drop shadow — the readable default over art.</summary>
        public static Text LabelShadowed(Transform parent, string name, string text, int size,
            TextAnchor anchor, Color colour, FontStyle style)
        {
            Text t = Label(parent, name, text, size, anchor, colour, style);
            Shadow s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.72f);
            s.effectDistance = new Vector2(1.5f, -1.5f);
            s.useGraphicAlpha = true;
            return t;
        }

        /// <summary>A sprite stretched to whatever rect the caller anchors (no
        /// aspect preservation) — used for scrims and other full-width strips.</summary>
        public static Image StretchImage(Transform parent, string name, string sprite)
        {
            RectTransform rt = Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteBank.Get(sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.raycastTarget = false;
            return img;
        }

        public static Button TextButton(Transform parent, string name, string caption, int fontSize,
            Action onClick)
        {
            RectTransform rt = Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteBank.GetSliced("ui_btn", 26f);
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.96f, 0.82f, 1f);
            cb.pressedColor = new Color(0.85f, 0.82f, 0.72f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            cb.fadeDuration = 0.06f;
            b.colors = cb;

            Text label = Label(rt, "Caption", caption, fontSize, TextAnchor.MiddleCenter, GameConfig.Ink);
            Anchor(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            if (onClick != null) b.onClick.AddListener(delegate { onClick(); });
            return b;
        }

        /// <summary>The quieter button: slate slab, cream text.  Used for "back" and
        /// other secondary actions so the primary button stays the loudest thing
        /// on the page.</summary>
        public static Button SecondaryButton(Transform parent, string name, string caption,
            int fontSize, Action onClick)
        {
            RectTransform rt = Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteBank.GetSliced("ui_btn_dark", 26f);
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.14f, 1.10f, 1.24f, 1f);
            cb.pressedColor = new Color(0.78f, 0.74f, 0.88f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.55f, 0.55f);
            cb.fadeDuration = 0.06f;
            b.colors = cb;

            Text label = Label(rt, "Caption", caption, fontSize, TextAnchor.MiddleCenter,
                new Color(0.98f, 0.95f, 0.87f, 1f));
            Anchor(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            if (onClick != null) b.onClick.AddListener(delegate { onClick(); });
            return b;
        }

        /// <summary>A button with a picture on the left and its caption on the right,
        /// used by the level picker.</summary>
        public static Button ThumbButton(Transform parent, string name, string thumbSprite,
            string caption, int fontSize, Action onClick)
        {
            RectTransform rt = Node(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteBank.GetSliced("btn_normal", 26f);
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.98f, 0.88f, 1f);
            cb.pressedColor = new Color(0.88f, 0.85f, 0.76f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.62f, 0.62f, 0.66f, 0.7f);
            cb.fadeDuration = 0.06f;
            b.colors = cb;

            if (SpriteBank.Has(thumbSprite))
            {
                Image thumb = Picture(rt, "Thumb", thumbSprite);
                Anchor(thumb.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(120f, 68f));
            }

            Text label = Label(rt, "Caption", caption, fontSize, TextAnchor.MiddleLeft,
                GameConfig.Ink);
            Anchor(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            label.rectTransform.offsetMin = new Vector2(146f, 8f);
            label.rectTransform.offsetMax = new Vector2(-16f, -8f);

            if (onClick != null) b.onClick.AddListener(delegate { onClick(); });
            return b;
        }

        /// <summary>Stretch a child rect to fill its parent completely.</summary>
        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static CanvasGroup Group(GameObject go)
        {
            CanvasGroup g = go.GetComponent<CanvasGroup>();
            if (g == null) g = go.AddComponent<CanvasGroup>();
            return g;
        }
    }
}
