// ---------------------------------------------------------------------------
//  PushableBlock.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>A crate the cat can push.  It is the 组合运用 half of the kangaroo level.</summary>
    public class PushableBlock : WorldEntity
    {
        Rigidbody2D _body;

        public void Build()
        {
            _body = GetComponent<Rigidbody2D>();
            if (_body == null) _body = gameObject.AddComponent<Rigidbody2D>();
            Configure();
        }

        public override void Rebind()
        {
            if (Renderer == null) Renderer = GetComponent<SpriteRenderer>();
            _body = GetComponent<Rigidbody2D>();
            ExtraRenderers = new SpriteRenderer[0];
            Configure();
        }

        void Configure()
        {
            if (_body == null) return;
            _body.gravityScale = 1f;
            _body.freezeRotation = true;
            _body.mass = 2.5f;
            _body.drag = 6f;
            _body.angularDrag = 6f;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        public override void ResetToInitial()
        {
            ResetHome();
        }

        public Vector2 BodyPosition
        {
            get { return _body != null ? _body.position : Position; }
        }

        public override void Apply(WorldMode mode)
        {
            bool on = ActiveInMode(mode);
            bool wasOn = gameObject.activeSelf;
            if (wasOn != on) gameObject.SetActive(on);
            if (!on) return;

            if (Side == WorldSide.Both)
            {
                Vector2 target = new Vector2(Home.x, MirrorMath.FlipY(Home.y, Horizon));
                if (_body != null)
                {
                    _body.position = target;
                    _body.velocity = Vector2.zero;
                }
                transform.localPosition = new Vector3(target.x, target.y, 0f);
            }
            if (FlipSpriteInMirror && Renderer != null)
            {
                Renderer.flipY = mode == WorldMode.Mirror;
            }
        }

        /// <summary>Put the crate back where it started (used by R / when it is lost).</summary>
        public void ResetHome()
        {
            if (_body != null)
            {
                _body.position = Home;
                _body.velocity = Vector2.zero;
            }
            transform.localPosition = new Vector3(Home.x, Home.y, 0f);
        }

        void Update()
        {
            if (_body == null) return;
            // keep the crate from spinning off the world
            if (Mathf.Abs(transform.position.y) > GameConfig.VoidLimit)
            {
                ResetHome();
            }
        }
    }
}
