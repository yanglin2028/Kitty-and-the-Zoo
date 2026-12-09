// ---------------------------------------------------------------------------
//  PressurePlate.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>A stone plate that lights up while the cat or the crate sits on it.</summary>
    public class PressurePlate : WorldEntity
    {
        public int Order;
        public bool PressedByCat;
        public bool PressedByBlock;
        public bool Latched;

        bool _shown;

        public bool Pressed
        {
            get { return PressedByCat || PressedByBlock || Latched; }
        }

        public void Clear()
        {
            PressedByCat = false;
            PressedByBlock = false;
        }

        public override void ResetToInitial()
        {
            Latched = false;
            Clear();
            _shown = false;
            SetSprite("plate_up");
        }

        /// <summary>True when the point is standing on this plate.</summary>
        public bool Overlaps(Vector2 point, float halfWidth, float halfHeight)
        {
            return Mathf.Abs(point.x - Position.x) < halfWidth &&
                   Mathf.Abs(point.y - Position.y) < halfHeight;
        }

        void Update()
        {
            if (Ghost)
            {
                if (_shown)
                {
                    _shown = false;
                    SetSprite("plate_up");
                }
                return;
            }
            if (_shown != Pressed)
            {
                _shown = Pressed;
                SetSprite(_shown ? "plate_down" : "plate_up");
            }
        }
    }
}
