// ---------------------------------------------------------------------------
//  Gate.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>A solid stone door.  Blocks both worlds, so the only way past is
    /// the puzzle — and when it opens the slab is physically lifted, collider and
    /// all, instead of the collider simply vanishing behind a still-closed wall.</summary>
    public class Gate : WorldEntity
    {
        public bool Opened;
        BoxCollider2D _collider;
        Transform _art;
        float _slide;

        public Vector2 Size = new Vector2(1f, 6f);

        public void Build()
        {
            GameObject art = new GameObject("gateArt");
            art.transform.SetParent(transform, false);
            art.transform.localPosition = Vector3.zero;
            _art = art.transform;
            BuildArt();
            Rebind();
        }

        /// <summary>Create the door art under gateArt.  Called on Build, and again
        /// from Rebind for a level adopted from a baked scene, whose gate still
        /// carries the old stack-of-boxes children.</summary>
        void BuildArt()
        {
            if (_art == null) return;
            for (int i = _art.childCount - 1; i >= 0; i--)
            {
                Transform child = _art.GetChild(i);
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            if (SpriteBank.Has("gate_stone"))
            {
                Sprite stone = SpriteBank.Get("gate_stone");
                GameObject slab = new GameObject("gateSlab");
                slab.transform.SetParent(_art, false);
                SpriteRenderer sr = slab.AddComponent<SpriteRenderer>();
                sr.sprite = stone;
                sr.sortingOrder = Renderer != null ? Renderer.sortingOrder : 5;
                float w = stone.rect.width / GameConfig.PixelsPerUnit;
                float h = stone.rect.height / GameConfig.PixelsPerUnit;
                if (w < 0.01f) w = 1f;
                if (h < 0.01f) h = Size.y;
                slab.transform.localScale = new Vector3(Size.x / w, Size.y / h, 1f);
                return;
            }

            // fallback: stack whole gate sprites, so the visual is still made of
            // ordinary asset sprites that a baked scene can save
            Sprite gate = SpriteBank.Get("gate");
            float unit = GameConfig.PixelsPerUnit;
            float pieceH = gate != null && gate.rect.height > 1f ? gate.rect.height / unit : 1.25f;
            int count = Mathf.Max(1, Mathf.CeilToInt(Size.y / pieceH));
            for (int i = 0; i < count; i++)
            {
                float top = Size.y * 0.5f - i * pieceH;
                float h = Mathf.Min(pieceH, top);
                if (h <= 0.01f) break;

                GameObject piece = new GameObject("gatePiece" + i);
                piece.transform.SetParent(_art, false);
                piece.transform.localPosition = new Vector3(0f, top - h * 0.5f, 0f);
                piece.transform.localScale = new Vector3(1f, h / pieceH, 1f);
                SpriteRenderer sr = piece.AddComponent<SpriteRenderer>();
                sr.sprite = gate;
                sr.sortingOrder = Renderer != null ? Renderer.sortingOrder : 5;
            }
        }

        public override void Rebind()
        {
            if (Renderer == null) Renderer = GetComponent<SpriteRenderer>();
            _collider = GetComponent<BoxCollider2D>();
            _art = FindChild("gateArt");
            if (_art != null && SpriteBank.Has("gate_stone") && _art.Find("gateSlab") == null)
            {
                BuildArt();      // adopted from a baked scene: swap in the stone door
                _art.localPosition = new Vector3(0f, _slide, 0f);
            }
            ExtraRenderers = _art != null
                ? _art.GetComponentsInChildren<SpriteRenderer>(true)
                : new SpriteRenderer[0];
            if (Renderer != null) Renderer.enabled = false;
        }

        public override void ResetToInitial()
        {
            Opened = false;
            _slide = 0f;
            if (_collider != null)
            {
                _collider.enabled = true;
                _collider.offset = Vector2.zero;
            }
            if (_art != null) _art.localPosition = Vector3.zero;
        }

        public void Open()
        {
            if (Opened) return;
            Opened = true;
            // the collider is NOT switched off here: it rides up with the slab, so
            // the doorway only opens as far as the stone has actually lifted
            AudioBank.Play("unlock", 0.8f, 0.85f);
        }

        void Update()
        {
            if (!Opened || _art == null) return;
            float target = Size.y + 1.2f;
            _slide = Ease.Damp(_slide, target, 2.2f, Time.deltaTime);
            _art.localPosition = new Vector3(0f, _slide, 0f);
            if (_collider != null)
            {
                _collider.offset = new Vector2(0f, _slide);
                if (_slide >= Size.y - 0.3f) _collider.enabled = false;
            }
        }
    }
}
