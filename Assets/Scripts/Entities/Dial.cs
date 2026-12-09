// ---------------------------------------------------------------------------
//  Dial.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>A rotating dial with a single digit window.  E cycles 0-9.</summary>
    public class Dial : WorldEntity
    {
        public int Digit;
        public int InitialDigit;
        SpriteRenderer _digitRenderer;
        Transform _plate;
        float _pop;

        /// <summary>Re-link the digit child (a level baked into the scene keeps the
        /// child object but not the private reference to it).  The digit is drawn
        /// with a sprite made in code, so it is rebuilt rather than saved.</summary>
        public override void Rebind()
        {
            if (Renderer == null) Renderer = GetComponent<SpriteRenderer>();
            _digitRenderer = FindChildRenderer("digit");
            _plate = FindChild("digitPlate");
            // the digit must NOT flip with the world, or the number is upside down
            ExtraRenderers = new SpriteRenderer[0];
            if (_digitRenderer == null || _plate == null) BuildDigit();
            else RefreshDigit();
        }

        public override void ResetToInitial()
        {
            SetDigit(InitialDigit);
        }

        public void BuildDigit()
        {
            // a dark inset plate first: the window moulded into dial.png is much
            // smaller than a readable number, so the digit needs its own backing
            if (_plate == null)
            {
                GameObject p = new GameObject("digitPlate");
                p.transform.SetParent(transform, false);
                p.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                SpriteRenderer pr = p.AddComponent<SpriteRenderer>();
                pr.sprite = SpriteBank.Get("dial_plaque");
                pr.sortingOrder = (Renderer != null ? Renderer.sortingOrder : 10) + 1;
                float pw = pr.sprite.rect.width / GameConfig.PixelsPerUnit;
                float ph = pr.sprite.rect.height / GameConfig.PixelsPerUnit;
                if (pw < 0.01f) pw = 0.75f;
                if (ph < 0.01f) ph = 0.87f;
                p.transform.localScale = new Vector3(0.50f / pw, 0.50f / ph, 1f);
                _plate = p.transform;
            }

            if (_digitRenderer == null)
            {
                GameObject go = new GameObject("digit");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                _digitRenderer = go.AddComponent<SpriteRenderer>();
                _digitRenderer.sortingOrder = (Renderer != null ? Renderer.sortingOrder : 10) + 3;
            }
            RefreshDigit();
        }

        public void RefreshDigit()
        {
            if (_digitRenderer == null) return;
            // cream on the dark plate, and big: the old dark-ink digit at scale 7
            // was the same value as the dial it sat on, so the number vanished
            _digitRenderer.sprite = BitmapFont.Make(Digit.ToString(), GameConfig.Paper, 8);
            _pop = 1f;
        }

        void Update()
        {
            if (_pop <= 0f || _digitRenderer == null) return;
            _pop = Mathf.Max(0f, _pop - Time.deltaTime * 3.4f);
            float k = 1f + 0.30f * _pop * _pop;   // a quick pop so the change is noticed
            _digitRenderer.transform.localScale = new Vector3(k, k, 1f);
        }

        public override bool CanInteract
        {
            get { return true; }
        }

        public override string Prompt
        {
            get { return "拨动 " + Digit + "　·　E / 左键 +1　·　Shift+E / 右键 -1"; }
        }

        public override void Interact(CatController cat)
        {
            Turn(1);
        }

        public override void ReverseInteract(CatController cat)
        {
            Turn(-1);
        }

        /// <summary>Move the dial by one notch; it wraps, so the player can always
        /// get back to a number they passed (no dead end on the third lock).</summary>
        public void Turn(int delta)
        {
            if (delta == 0) return;
            Digit = ((Digit + delta) % 10 + 10) % 10;
            RefreshDigit();
            AudioBank.Play("pickup", 0.55f, 0.95f + 0.04f * Digit);
        }

        public void SetDigit(int value)
        {
            Digit = Mathf.Clamp(value, 0, 9);
            RefreshDigit();
        }

        /// <summary>Called once when the level is built or adopted.</summary>
        public void CaptureInitialDigit()
        {
            InitialDigit = Digit;
        }
    }
}
