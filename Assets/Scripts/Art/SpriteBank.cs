// ---------------------------------------------------------------------------
//  SpriteBank.cs - loads every sprite from Resources/Art at runtime.
//  If an art file is missing the bank builds a readable procedural stand-in so
//  the game always runs, even with an incomplete art drop.
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public static class SpriteBank
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, bool> Exists = new Dictionary<string, bool>();
        static Sprite _pixel;

        /// <summary>Where art is looked for.  Only the original flat drop in
        /// Resources/Art is shipped - the later "proper" art set is kept outside the
        /// project (dsh工作区/ArtSet_New_2026) because the flat one is what we play with.</summary>
        static readonly string[] Folders =
        {
            "Art/"
        };

        /// <summary>Is there an asset with this name in any art folder?</summary>
        public static bool Has(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            bool found;
            if (Exists.TryGetValue(name, out found)) return found;

            found = LoadDirect(name) != null;
            if (!found)
            {
                string alias;
                if (Aliases.TryGetValue(name, out alias)) found = LoadDirect(alias) != null;
            }
            Exists[name] = found;
            return found;
        }

        /// <summary>First name that actually exists, so new art can be used when it is
        /// there and an older file when it is not.</summary>
        public static Sprite GetFirst(params string[] names)
        {
            if (names == null || names.Length == 0) return Pixel;
            for (int i = 0; i < names.Length; i++)
            {
                if (Has(names[i])) return Get(names[i]);
            }
            return Get(names[0]);
        }

        /// <summary>Try the numbered frames prefix_1..prefix_count.  Returns an empty
        /// array when fewer than two exist, which means "no animation, use one sprite".</summary>
        public static Sprite[] Sequence(string prefix, int count)
        {
            if (string.IsNullOrEmpty(prefix) || count < 2) return new Sprite[0];
            List<Sprite> frames = new List<Sprite>();
            for (int i = 1; i <= count; i++)
            {
                string n = prefix + "_" + i;
                if (!Has(n)) return new Sprite[0];
                frames.Add(Get(n));
            }
            return frames.ToArray();
        }

        /// <summary>A 1x1 white sprite, handy for solid colour panels.</summary>
        public static Sprite Pixel
        {
            get
            {
                if (_pixel == null)
                {
                    Texture2D t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    Color32[] px = new Color32[16];
                    for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                    t.SetPixels32(px);
                    t.Apply();
                    t.filterMode = FilterMode.Bilinear;
                    _pixel = Sprite.Create(t, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f),
                        GameConfig.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                    _pixel.name = "pixel";
                }
                return _pixel;
            }
        }

        /// <summary>Fetch an art sprite by file name (no extension).
        ///
        /// The imported Sprite asset is preferred over a sprite made at runtime,
        /// because only a real asset can be saved into a scene - a scene that
        /// references a code-made sprite cannot be serialised into a player build.</summary>
        public static Sprite Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return Pixel;
            Sprite s;
            if (Cache.TryGetValue(name, out s) && s != null) return s;

            s = LoadDirect(name);

            // the old names keep working: map them onto the proper art set
            if (s == null)
            {
                string alias;
                if (Aliases.TryGetValue(name, out alias)) s = LoadDirect(alias);
            }

            // a readable stand-in so a missing file is never fatal
            if (s == null) s = Fallback(name);

            Cache[name] = s;
            return s;
        }

        /// <summary>Fetch a nine-sliced sprite for UI panels and buttons.
        /// This one *is* made at runtime on purpose (the import settings give the
        /// texture no border), which is fine because the UI is only ever built
        /// while playing - never saved into a scene.</summary>
        public static Sprite GetSliced(string name, float border)
        {
            string key = name + "#slice";
            Sprite s;
            if (Cache.TryGetValue(key, out s) && s != null) return s;

            Texture2D tex = null;
            for (int i = 0; i < Folders.Length && tex == null; i++)
            {
                tex = Resources.Load<Texture2D>(Folders[i] + name);
            }
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f), GameConfig.PixelsPerUnit, 0,
                    SpriteMeshType.FullRect, new Vector4(border, border, border, border));
                s.name = key;
            }
            else
            {
                s = Pixel;
            }
            Cache[key] = s;
            return s;
        }

        /// <summary>Turn a loaded texture into a sprite. Used by the level builder
        /// for tiling, where the same texture is sliced many times.</summary>
        public static Sprite Slice(Texture2D tex, Rect rect, float ppu)
        {
            return Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        }

        // -------------------------------------------------------------------
        //  name aliases: the levels and entities were written against the first
        //  art drop, and the proper art set uses clearer names.  Rather than
        //  touch every call site, an old name maps to its new file here.
        // -------------------------------------------------------------------
        static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>
        {
            { "lever_left", "lever_off" },
            { "lever_right", "lever_on" },
            { "dial", "dial_frame" },
            { "plate_up", "plate_off" },
            { "plate_down", "plate_on" },
            { "block", "crate_push" },
            { "cage", "cage_closed" },
            { "gate", "gate_door" },
            { "spring", "spring_pad" },
            { "sign", "prop_sign_wood" },
            { "hidden_spot", "hidden_glow" },
            { "bounce_pad", "spring" },
            { "portal", "portal_idle" },
            { "bamboo", "prop_bamboo_cluster" },
            { "statue_flamingo", "prop_flamingo_statue" },
            { "tile_plaza", "plaza_fill" },
            { "tile_panda", "panda_fill" },
            { "tile_kangaroo", "kangaroo_fill" },
            { "tile_flamingo", "flamingo_fill" },
            { "tile_cheetah", "cheetah_fill" }
        };

        /// <summary>Load one name's sprite from the art folders, without aliasing
        /// and without the procedural stand-in.  Null when it is not there.</summary>
        static Sprite LoadDirect(string name)
        {
            for (int i = 0; i < Folders.Length; i++)
            {
                Sprite asset = Resources.Load<Sprite>(Folders[i] + name);
                if (asset != null) return asset;
            }
            for (int i = 0; i < Folders.Length; i++)
            {
                Texture2D tex = Resources.Load<Texture2D>(Folders[i] + name);
                if (tex == null) continue;
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                Sprite made = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f), GameConfig.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                made.name = name;
                return made;
            }
            return null;
        }

        // -------------------------------------------------------------------
        //  procedural stand-ins
        // -------------------------------------------------------------------
        static Sprite Fallback(string name)
        {
            int size = 128;
            Color body = FallbackColour(name);
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 fill = body;
            Color32 edge = new Color(body.r * 0.55f, body.g * 0.55f, body.b * 0.6f, 1f);
            float r = size * 0.5f - 3f;
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    Color32 col;
                    if (d > r) col = clear;
                    else if (d > r - 3.5f) col = edge;
                    else col = fill;
                    px[y * size + x] = col;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            Sprite s = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                GameConfig.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            s.name = name + "(fallback)";
            return s;
        }

        static Color FallbackColour(string name)
        {
            if (name == null) return new Color(0.85f, 0.85f, 0.9f, 1f);
            if (name.StartsWith("tile_")) return new Color(0.62f, 0.66f, 0.72f, 1f);
            if (name.StartsWith("cat_kitty")) return new Color(0.98f, 0.72f, 0.36f, 1f);
            if (name.StartsWith("cat_vex")) return new Color(0.28f, 0.24f, 0.34f, 1f);
            if (name.StartsWith("animal_panda")) return new Color(0.95f, 0.95f, 0.95f, 1f);
            if (name.StartsWith("animal_kangaroo")) return new Color(0.78f, 0.55f, 0.34f, 1f);
            if (name.StartsWith("animal_flamingo")) return new Color(0.98f, 0.62f, 0.72f, 1f);
            if (name.StartsWith("animal_cheetah")) return new Color(0.94f, 0.76f, 0.42f, 1f);
            if (name == "cage" || name == "gate") return new Color(0.42f, 0.45f, 0.55f, 1f);
            if (name == "block") return new Color(0.72f, 0.58f, 0.40f, 1f);
            if (name == "bounce_pad") return new Color(0.98f, 0.66f, 0.72f, 1f);
            if (name.StartsWith("canopy")) return new Color(0.46f, 0.72f, 0.44f, 1f);
            if (name == "cliff") return new Color(0.62f, 0.55f, 0.46f, 1f);
            if (name == "portal" || name == "burrow") return new Color(0.62f, 0.45f, 0.95f, 1f);
            if (name.StartsWith("ui_")) return new Color(0.98f, 0.95f, 0.88f, 1f);
            if (name.StartsWith("icon_")) return new Color(1f, 0.78f, 0.35f, 1f);
            return new Color(0.90f, 0.80f, 0.55f, 1f);
        }
    }
}
