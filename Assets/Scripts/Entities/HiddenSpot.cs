// ---------------------------------------------------------------------------
//  HiddenSpot.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>A paw print / clue that only shows itself when Kitty meows.</summary>
    public class HiddenSpot : WorldEntity
    {
        public bool Revealed;
        public string Label = "";
        float _t;
        float _pop;

        void Start()
        {
            if (Renderer != null)
            {
                Renderer.color = new Color(1f, 1f, 1f, 0.16f);
            }
        }

        public void Reveal()
        {
            if (Revealed) return;
            Revealed = true;
            _pop = 0f;
            AudioBank.Play("pickup", 0.8f, 1.35f);
            if (Level != null && Level.Player != null)
            {
                Level.Player.ShowToast("发现了：" + Label, GameConfig.UiGold);
            }
        }

        public override void ResetToInitial()
        {
            Revealed = false;
            _pop = 0f;
            _t = 0f;
            transform.localScale = new Vector3(0.85f, 0.85f, 1f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_pop < 1f) _pop = Mathf.Min(1f, _pop + Time.deltaTime * 3.5f);
            if (Renderer == null) return;

            if (Revealed)
            {
                float s = 0.85f + Ease.OutBack(_pop) * 0.25f + Mathf.Sin(_t * 3.2f) * 0.05f;
                transform.localScale = new Vector3(s, s, 1f);
                float a = Ghost ? 0.2f : 1f;
                Renderer.color = new Color(1f, 0.95f, 0.7f, a);
            }
            else
            {
                // a trace in the other world is barely there at all
                float a = Ghost ? 0.05f : 0.12f + Mathf.Sin(_t * 1.7f) * 0.05f;
                Renderer.color = new Color(0.9f, 0.95f, 1f, a);
            }
        }
    }
}
