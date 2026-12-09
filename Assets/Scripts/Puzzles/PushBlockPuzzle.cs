// ---------------------------------------------------------------------------
//  PushBlockPuzzle.cs
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public class PushBlockPuzzle : PuzzleBase
    {
        PushableBlock _crate;
        PressurePlate _plate;

        protected override void OnSetup()
        {
            if (Def.Order.Length > 0) _crate = Level.FindAs<PushableBlock>(Def.Order[0]);
            if (Def.Order.Length > 1) _plate = Level.FindAs<PressurePlate>(Def.Order[1]);
        }

        protected override void Tick(float dt)
        {
            if (_crate == null || _plate == null) return;
            bool on = Mathf.Abs(_crate.BodyPosition.x - _plate.Position.x) < 1.1f &&
                      Mathf.Abs(_crate.BodyPosition.y - _plate.Position.y) < 0.9f;
            _plate.PressedByBlock = on;
            if (on)
            {
                _plate.Latched = true;
                Solve();
            }
        }

        public override string ProgressText
        {
            get
            {
                if (_crate == null || _plate == null) return "";
                float d = Mathf.Abs(_crate.BodyPosition.x - _plate.Position.x);
                return d < 1.1f ? "石块已就位" : "石块离铁板还有 " + Mathf.RoundToInt(d) + " 格";
            }
        }
    }
}
