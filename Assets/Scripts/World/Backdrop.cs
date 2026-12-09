// ---------------------------------------------------------------------------
//  Backdrop.cs
//
//  Sky, clouds, hills and the exhibit silhouettes behind the level.
//
//  Each exhibit gets its own set when the art is there (sky_panda, hills_panda,
//  exhibit_panda ...), and the original shared bg_* layers are used when it is
//  not.  Flipping into 异世界 swaps in the violet "mirror" set, so the two
//  worlds do not merely share a tint.
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    /// <summary>Sky, clouds, hills and the exhibit silhouettes behind the level.</summary>
    public class Backdrop : MonoBehaviour
    {
        public Camera Cam;
        public GameTheme Theme = GameTheme.Plaza;

        Transform _sky;
        Transform _clouds;
        Transform _hills;
        Transform _exhibit;
        WorldMode _mode = WorldMode.Normal;
        string _key = "plaza";

        public void Build()
        {
            _key = GameConfig.ThemeKey(Theme);
            // Sorting orders sit well below the level geometry (-240 and up) so
            // the backdrop can never fight with tiles or props for draw order.
            _sky = Layer("sky", -420, 0f, 0f, false);
            _clouds = Layer("clouds", -390, 4.4f, 0.10f, true);
            _hills = Layer("hills", -375, 1.1f, 0.28f, true);
            _exhibit = Layer("exhibit", -360, -0.7f, 0.5f, true);
            ApplyTheme(_key);
        }

        /// <summary>Re-find the layers of a backdrop that was saved into the scene.</summary>
        public void Rebind()
        {
            _sky = Find("sky");
            _clouds = Find("clouds");
            _hills = Find("hills");
            _exhibit = Find("exhibit");
            _key = GameConfig.ThemeKey(Theme);
            if (_sky == null && _clouds == null && _hills == null && _exhibit == null)
            {
                Build();
                return;
            }
            // a backdrop baked into the scene by an older build keeps its serialized
            // sort orders / heights / tints — refresh them so code changes land
            ApplyLayout();
            ApplyTheme(_key);
        }

        /// <summary>Re-apply the layer table to an already-existing hierarchy.</summary>
        void ApplyLayout()
        {
            Layout(_sky, -420, 0f, false);
            Layout(_clouds, -390, 4.4f, true);
            Layout(_hills, -375, 1.1f, true);
            Layout(_exhibit, -360, -0.7f, true);
        }

        void Layout(Transform layer, int order, float y, bool parallax)
        {
            if (layer == null) return;
            SpriteRenderer[] all = layer.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < all.Length; i++) all[i].sortingOrder = order;
            layer.position = new Vector3(layer.position.x, y, 30f);
            Parallax p = layer.GetComponent<Parallax>();
            if (parallax && p != null) p.BaseY = y;
        }

        Transform Find(string n)
        {
            Transform[] all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i] != transform && all[i].name == n) return all[i];
            }
            return null;
        }

        Transform Layer(string name, int order, float y, float parallax, bool repeat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one;

            if (!repeat)
            {
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteBank.Pixel;
                sr.sortingOrder = order;
            }
            else
            {
                // five copies side by side: wide enough to cover any 16:9 view
                for (int i = -2; i <= 2; i++)
                {
                    GameObject copy = new GameObject("copy" + i);
                    copy.transform.SetParent(go.transform, false);
                    copy.transform.localPosition = new Vector3(i * 8f, 0f, 0f);
                    SpriteRenderer sr = copy.AddComponent<SpriteRenderer>();
                    sr.sprite = SpriteBank.Pixel;
                    sr.sortingOrder = order;
                }
            }

            if (parallax > 0f)
            {
                Parallax p = go.AddComponent<Parallax>();
                p.Rig = this;
                p.Factor = parallax;
                p.BaseY = y;
            }
            go.transform.position = new Vector3(0f, y, 30f);
            return go.transform;
        }

        /// <summary>Load one theme's set of layers (falls back to the shared bg_* art).</summary>
        public void ApplyTheme(string key)
        {
            _key = key;
            SetLayer(_sky, new[] { "sky_" + key, "bg_sky" });
            SetLayer(_clouds, new[] { "clouds_" + key, "clouds", "bg_clouds" });
            SetLayer(_hills, new[] { "hills_" + key, "bg_hills" });
            SetLayer(_exhibit, new[] { "exhibit_" + key, "bg_exhibit" });
            RelayoutRepeats();
            SetMode(_mode);
        }

        void SetLayer(Transform layer, string[] candidates)
        {
            if (layer == null) return;
            Sprite art = SpriteBank.GetFirst(candidates);
            SpriteRenderer[] all = layer.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < all.Length; i++) all[i].sprite = art;
        }

        /// <summary>Space the repeated copies by the new art's own width.</summary>
        void RelayoutRepeats()
        {
            SpaceRepeats(_clouds);
            SpaceRepeats(_hills);
            SpaceRepeats(_exhibit);
        }

        void SpaceRepeats(Transform layer)
        {
            if (layer == null) return;
            SpriteRenderer first = layer.GetComponentInChildren<SpriteRenderer>();
            if (first == null || first.sprite == null) return;
            float width = first.sprite.rect.width / GameConfig.PixelsPerUnit;
            if (width < 0.5f) width = 8f;

            int n = 0;
            Transform[] kids = layer.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < kids.Length; i++)
            {
                if (kids[i] == null || kids[i] == layer) continue;
                if (!kids[i].name.StartsWith("copy")) continue;
                kids[i].localPosition = new Vector3((n - 2) * width, 0f, 0f);
                n++;
            }
        }

        public void SetMode(WorldMode mode)
        {
            _mode = mode;
            bool mirror = mode == WorldMode.Mirror;
            // if the 异世界 has its own ruined art, use it instead of only tinting
            bool mirrorArt = mirror && SpriteBank.Has("sky_mirror");
            // the theme key never carries the mode: a level change must always be
            // able to put the living world's art back
            string key = string.IsNullOrEmpty(_key) || _key == "mirror" ? "plaza" : _key;

            if (mirrorArt)
            {
                SetLayer(_sky, new[] { "sky_mirror", "bg_sky" });
                SetLayer(_clouds, new[] { "clouds_mirror", "clouds", "bg_clouds" });
                SetLayer(_hills, new[] { "hills_mirror", "bg_hills" });
                SetLayer(_exhibit, new[] { "exhibit_mirror", "bg_exhibit" });
            }
            else if (mirror)
            {
                // no dedicated ruined art for this theme: the old violet tint path
                SetLayer(_sky, new[] { "sky_mirror", "sky_" + key, "bg_sky" });
                SetLayer(_clouds, new[] { "clouds_mirror", "clouds_" + key, "clouds", "bg_clouds" });
                SetLayer(_hills, new[] { "hills_mirror", "hills_" + key, "bg_hills" });
                SetLayer(_exhibit, new[] { "exhibit_mirror", "exhibit_" + key, "bg_exhibit" });
            }
            else
            {
                SetLayer(_sky, new[] { "sky_" + key, "bg_sky" });
                SetLayer(_clouds, new[] { "clouds_" + key, "clouds", "bg_clouds" });
                SetLayer(_hills, new[] { "hills_" + key, "bg_hills" });
                SetLayer(_exhibit, new[] { "exhibit_" + key, "bg_exhibit" });
            }
            RelayoutRepeats();

            SpriteRenderer sky = _sky != null ? _sky.GetComponent<SpriteRenderer>() : null;
            if (sky != null)
            {
                // the sky art is opaque, so let it keep full alpha instead of
                // letting the camera clear colour wash it grey.  The ruined set is
                // already coloured, so it must not be tinted on top of.
                sky.color = !mirror ? Color.white
                    : mirrorArt ? Color.white
                    : new Color(0.62f, 0.58f, 0.95f, 1f);
            }
            Tint(_clouds, mirror, mirrorArt);
            Tint(_hills, mirror, mirrorArt);
            Tint(_exhibit, mirror, mirrorArt);
        }

        /// <summary>Per-layer opacity: clouds stay airy, the skyline reads solid.</summary>
        void Tint(Transform t, bool mirror, bool naturalArt)
        {
            if (t == null) return;
            float alpha = 0.95f;
            if (t == _clouds) alpha = 0.34f;
            else if (t == _hills) alpha = 0.92f;

            SpriteRenderer[] all = t.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (mirror && naturalArt)
                {
                    // the ruined art carries its own colour; only fade it
                    all[i].color = new Color(1f, 1f, 1f, alpha);
                }
                else
                {
                    all[i].color = mirror
                        ? new Color(0.80f, 0.74f, 1f, alpha * 0.72f)
                        : new Color(1f, 1f, 1f, alpha);
                }
                all[i].flipY = mirror;
            }
        }

        void LateUpdate()
        {
            // the menu scene has no Cam assigned yet, but the sky still has to
            // cover the screen — fall back to the main camera
            Camera cam = Cam != null ? Cam : Camera.main;
            if (cam == null) return;
            if (_sky == null) _sky = Find("sky");   // menu: the baked backdrop was never Rebind()ed
            SpriteRenderer sky = _sky != null ? _sky.GetComponent<SpriteRenderer>() : null;
            if (sky != null && sky.sprite != null)
            {
                float worldHeight = cam.orthographicSize * 2f;
                float worldWidth = worldHeight * cam.aspect;
                float artW = sky.sprite.rect.width / GameConfig.PixelsPerUnit;
                float artH = sky.sprite.rect.height / GameConfig.PixelsPerUnit;
                if (artW < 0.1f) artW = 2f;
                if (artH < 0.1f) artH = 4f;
                // cover-fit: one uniform scale, so the art never stretches (the
                // old two-axis version turned the round moon into a wide ellipse)
                float cover = Mathf.Max(worldWidth / artW, worldHeight / artH);
                _sky.localScale = new Vector3(cover, cover, 1f);
                _sky.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 28f);
            }
        }
    }
}
