// ---------------------------------------------------------------------------
//  Burrow.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>The burrow that links the two worlds.  A level ends here.</summary>
    public class Burrow : WorldEntity
    {
        public bool Opened;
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
            AudioBank.Play("unlock", 0.9f, 1.2f);
            if (Level != null && Level.Player != null)
            {
                Level.Player.ShowToast("地洞显形了", GameConfig.UiGreen);
            }
        }

        void Update()
        {
            _pulse += Time.deltaTime;
            float s = _baseScale * (Opened ? 1f + Mathf.Sin(_pulse * 3f) * 0.05f : 0.92f);
            transform.localScale = new Vector3(s, s, 1f);
            if (Renderer != null)
            {
                Renderer.color = new Color(1f, 1f, 1f, Opened ? 1f : 0.5f);
            }
        }

        public bool WithinReach(Vector2 point)
        {
            return Opened && Vector2.Distance(point, Position) < 1.3f;
        }

        public override void ResetToInitial()
        {
            Opened = false;
            _pulse = 0f;
            if (Renderer != null) Renderer.color = new Color(1f, 1f, 1f, 0.5f);
        }
    }
}
