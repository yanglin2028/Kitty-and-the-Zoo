// ---------------------------------------------------------------------------
//  VexActor.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>Vex.  She only ever shows up to say something unkind.</summary>
    public class VexActor : WorldEntity
    {
        public string Line = "";
        public bool Said;
        public float Radius = 3.2f;
        float _t;
        readonly SpriteAnim _anim = new SpriteAnim();
        bool _animReady;
        bool _wasSaid;
        Sprite[] _taunt;

        void Update()
        {
            _t += Time.deltaTime;

            // she switches to her gloating pose the moment she has spoken
            if (Said && !_wasSaid)
            {
                _wasSaid = true;
                if (_taunt == null && SpriteBank.Has("cat_vex_taunt"))
                {
                    _taunt = new Sprite[] { SpriteBank.GetFirst("cat_vex_taunt", "cat_vex_idle") };
                }
                if (_taunt != null) _anim.Set(_taunt, 1f, false);
            }

            if (!_animReady && !Said)
            {
                _animReady = true;
                _anim.Set(SpriteBank.Sequence("cat_vex_idle", 2), 2f, true);
            }
            _anim.Tick(Time.deltaTime);
            if (_anim.Playing && _anim.Current != null && Renderer != null)
            {
                Renderer.sprite = _anim.Current;
            }

            if (Renderer != null)
            {
                float a = Said ? 0.55f : 1f;
                if (Ghost) a *= 0.4f;
                Renderer.color = new Color(1f, 1f, 1f, a);
            }
            // bob around wherever Apply() decided this actor belongs - never
            // recompute the mirror here, or Vex would float up in 正常世界
            transform.localPosition = new Vector3(
                AppliedHome.x, AppliedHome.y + Mathf.Sin(_t * 1.4f) * 0.06f, 0f);
        }

        public bool WithinTalk(Vector2 point)
        {
            return !Said && Vector2.Distance(point, Position) < Radius;
        }

        public override void ResetToInitial()
        {
            Said = false;
            _t = 0f;
            _animReady = false;
            _wasSaid = false;
        }
    }
}
