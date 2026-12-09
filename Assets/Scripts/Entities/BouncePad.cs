// ---------------------------------------------------------------------------
//  BouncePad.cs - 弹跳蘑菇
//
//  袋鼠区的新动词：一块能把猫弹出去的软垫（美术上是一丛发光蘑菇）。
//
//  方向和重力绑在一起，而不是写死成"+y"：弹开的朝向永远是
//  "背对脚下的那块地面"，也就是 MirrorMath.UpSign()。所以
//      * 正常世界：猫被往上弹（+y）
//      * 异世界：猫被往天花板的反方向弹（-y）——猫自己觉得还是"往上"
//  这正是本作"一个机关，两个世界都能用"的做法。
//
//  判定是距离式的（和 CatInteractor 一样），不用触发器，所以无头自检可以
//  直接调 TryBounce() 把弹跳验证一遍。
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    public class BouncePad : WorldEntity
    {
        /// <summary>Launch speed along the cat's "up".  ~17 gives a 4.5 unit dive,
        /// which is a little over twice the cat's ordinary 2.4 unit hop.</summary>
        public float Power = 17f;

        /// <summary>How close the cat's centre has to be.</summary>
        public float Radius = 0.85f;

        /// <summary>Stops the pad from firing again while the cat is still on it.</summary>
        public float Cooldown = 0.28f;

        float _cool;
        float _pulse;
        float _squash = 1f;
        float _baseScale = 1f;

        public void SetBaseScale(float s)
        {
            _baseScale = s;
        }

        public override void ResetToInitial()
        {
            _cool = 0f;
            _squash = 1f;
            _pulse = 0f;
            transform.localScale = new Vector3(_baseScale, _baseScale, 1f);
        }

        void Update()
        {
            if (_cool > 0f) _cool -= Time.deltaTime;

            // a little idle breathing, plus the squash left behind by a launch
            _pulse += Time.deltaTime;
            _squash = Ease.Damp(_squash, 1f, 9f, Time.deltaTime);
            float s = _baseScale * (1f + Mathf.Sin(_pulse * 3f) * 0.03f);
            transform.localScale = new Vector3(s * (2f - _squash), s * _squash, 1f);

            if (Ghost || Level == null) return;
            TryBounce(Level.Player);
        }

        /// <summary>Fire the pad if the cat is standing on it.  Public so the editor
        /// smoke test can drive the bounce without entering play mode.</summary>
        public bool TryBounce(CatController cat)
        {
            if (cat == null || Ghost || _cool > 0f) return false;
            if (Vector2.Distance(cat.Center, Position) > Radius) return false;

            _cool = Cooldown;
            _squash = 1.35f;

            float up = MirrorMath.UpSign();
            Rigidbody2D body = cat.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                Vector2 v = body.velocity;
                body.velocity = new Vector2(v.x, up * Power);
            }
            else
            {
                cat.Teleport(cat.Center + new Vector2(0f, up * 0.6f));
            }

            AudioBank.Play("jump", 0.85f, 0.72f);
            PopSpark.Spawn(Position, GameConfig.UiGreen);
            return true;
        }

        /// <summary>Where the pad launches the cat to, for the designers' own
        /// checks: this is how far the dive reaches before gravity brings her back.</summary>
        public float Reach
        {
            get { return Power * Power / (2f * GameConfig.Gravity); }
        }
    }
}
