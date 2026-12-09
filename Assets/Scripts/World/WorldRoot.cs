// ---------------------------------------------------------------------------
//  WorldRoot.cs
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    /// <summary>One side of the world: a bag of renderers and colliders that can be
    /// switched between "solid and lit" and "ghost".</summary>
    public class WorldRoot : MonoBehaviour
    {
        readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
        readonly List<int> _baseOrder = new List<int>();
        readonly List<Color> _baseColour = new List<Color>();
        readonly List<Collider2D> _colliders = new List<Collider2D>();

        public void Cache()
        {
            _renderers.Clear();
            _baseOrder.Clear();
            _baseColour.Clear();
            _colliders.Clear();

            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                _renderers.Add(renderers[i]);
                _baseOrder.Add(renderers[i].sortingOrder);
                // geometry always starts fully opaque, whatever state the scene was
                // saved in - otherwise re-caching a ghosted world would bake the
                // ghost alpha in as the "solid" colour
                Color c = renderers[i].color;
                _baseColour.Add(new Color(c.r, c.g, c.b, 1f));
            }
            Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                _colliders.Add(colliders[i]);
            }
        }

        public void SetSolid(bool solid)
        {
            for (int i = 0; i < _colliders.Count; i++)
            {
                if (_colliders[i] != null) _colliders[i].enabled = solid;
            }
            for (int i = 0; i < _renderers.Count; i++)
            {
                SpriteRenderer sr = _renderers[i];
                if (sr == null) continue;
                Color c = _baseColour[i];
                sr.color = new Color(c.r, c.g, c.b, solid ? c.a : c.a * 0.24f);
                sr.sortingOrder = solid ? _baseOrder[i] : _baseOrder[i] - 120;
            }
        }
    }
}
