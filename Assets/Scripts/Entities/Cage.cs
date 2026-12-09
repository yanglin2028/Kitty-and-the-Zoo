// ---------------------------------------------------------------------------
//  Cage.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>A cage with a baby animal inside.  Opens when its puzzle is done.</summary>
    public class Cage : WorldEntity
    {
        public int AnimalIndex;
        public bool Opened;
        public bool Touched;

        SpriteRenderer _bars;
        SpriteRenderer _animal;
        Sprite _idle;
        readonly SpriteAnim _hopAnim = new SpriteAnim();
        bool _animReady;
        float _slide;
        float _hop;

        public void Build(int animalIndex)
        {
            AnimalIndex = animalIndex;
            int order = Renderer != null ? Renderer.sortingOrder : 10;

            GameObject bars = new GameObject("bars");
            bars.transform.SetParent(transform, false);
            bars.transform.localPosition = Vector3.zero;
            _bars = bars.AddComponent<SpriteRenderer>();
            _bars.sprite = SpriteBank.Get("cage");
            _bars.sortingOrder = order + 1;

            GameObject animal = new GameObject("animal");
            animal.transform.SetParent(transform, false);
            animal.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            animal.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            _animal = animal.AddComponent<SpriteRenderer>();
            // prefer the newer standing pose, fall back to the flat original
            string baseName = Animals.SpriteOf(AnimalIndex);
            _idle = SpriteBank.GetFirst(baseName + "_idle", baseName);
            _animal.sprite = _idle;
            _animal.sortingOrder = order; // drawn behind the bars

            Rebind();
        }

        /// <summary>Re-link the bars and the animal (a baked scene keeps the child
        /// objects but not the private fields pointing at them).</summary>
        public override void Rebind()
        {
            if (Renderer == null) Renderer = GetComponent<SpriteRenderer>();
            _bars = FindChildRenderer("bars");
            _animal = FindChildRenderer("animal");
            if (_animal != null) _idle = AnimalIdleSprite();
            _animReady = false;
            ExtraRenderers = new SpriteRenderer[] { _bars, _animal };
            if (Renderer != null) Renderer.enabled = false;
        }

        Sprite AnimalIdleSprite()
        {
            if (_animal != null && _animal.sprite != null) return _animal.sprite;
            string baseName = Animals.SpriteOf(AnimalIndex);
            return SpriteBank.GetFirst(baseName + "_idle", baseName);
        }

        public override void ResetToInitial()
        {
            Opened = false;
            Touched = false;
            _slide = 0f;
            _hop = 0f;
            _animReady = false;
            if (_bars != null)
            {
                _bars.transform.localPosition = Vector3.zero;
                _bars.color = Color.white;
            }
            if (_animal != null && _idle != null) _animal.sprite = _idle;
        }

        public void Open()
        {
            if (Opened) return;
            Opened = true;
            AudioBank.Play("unlock", 1f, 1f);
            if (Level != null && Level.Player != null)
            {
                Level.Player.ShowToast("笼子开了！", GameConfig.UiGold);
            }
        }

        void Update()
        {
            if (_bars == null) return;
            if (Opened)
            {
                _slide = Ease.Damp(_slide, 1.9f, 4f, Time.deltaTime);
                _hop = Ease.Damp(_hop, 0.2f, 3f, Time.deltaTime);
            }
            _bars.transform.localPosition = new Vector3(0f, _slide, 0f);

            // the baby hops in place while it is still locked up.  The bounce
            // frames are optional art: with only one sprite it simply breathes.
            if (_animal != null)
            {
                if (!_animReady)
                {
                    _animReady = true;
                    _hopAnim.Set(SpriteBank.Sequence(Animals.SpriteOf(AnimalIndex) + "_bounce", 3), 5f, true);
                }
                _hopAnim.Tick(Time.deltaTime);
                if (_hopAnim.Playing && _hopAnim.Current != null) _animal.sprite = _hopAnim.Current;
            }

            if (_animal == null) return;
            float bob = Opened ? Mathf.Sin(Time.time * 3.4f) * 0.05f
                               : (_hopAnim.Playing ? 0f : Mathf.Sin(Time.time * 1.6f) * 0.015f);
            _animal.transform.localPosition = new Vector3(0f, -0.05f - _hop + bob, 0f);
        }

        public bool WithinTouch(Vector2 point)
        {
            return Vector2.Distance(point, Position) < GameConfig.AnimalTouchRadius + 0.6f;
        }
    }
}
