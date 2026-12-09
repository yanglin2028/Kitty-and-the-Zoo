// ---------------------------------------------------------------------------
//  Portal.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>The passage core.  Only opens at the very end of the game.</summary>
    public class Portal : WorldEntity
    {
        public bool Opened;
        public bool Consumed;
        float _pulse;
        float _baseScale = 1f;

        public void SetBaseScale(float s)
        {
            _baseScale = s;
        }

        public void Open()
        {
            if (Opened) return;
            Opened = true;
            AudioBank.Play("flip", 0.9f, 1.15f);
        }

        void Update()
        {
            _pulse += Time.deltaTime;
            float s = _baseScale * ((Opened ? 1f : 0.75f) + Mathf.Sin(_pulse * 2.2f) * 0.05f);
            transform.localScale = new Vector3(s, s, 1f);
            if (Renderer != null)
            {
                Renderer.color = new Color(1f, 1f, 1f, Opened ? 1f : 0.5f);
            }
        }

        public bool WithinReach(Vector2 point)
        {
            return Opened && Vector2.Distance(point, Position) < 1.4f;
        }

        public override void ResetToInitial()
        {
            Opened = false;
            Consumed = false;
            _pulse = 0f;
            if (Renderer != null) Renderer.color = new Color(1f, 1f, 1f, 0.5f);
        }
    }
}
