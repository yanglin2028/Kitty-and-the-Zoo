// ---------------------------------------------------------------------------
//  HiddenObjectsPuzzle.cs
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public class HiddenObjectsPuzzle : PuzzleBase
    {
        readonly List<HiddenSpot> _spots = new List<HiddenSpot>();

        protected override void OnSetup()
        {
            for (int i = 0; i < Def.Order.Length; i++)
            {
                HiddenSpot s = Level.FindAs<HiddenSpot>(Def.Order[i]);
                if (s != null) _spots.Add(s);
            }
        }

        protected override void Tick(float dt)
        {
            int found = 0;
            for (int i = 0; i < _spots.Count; i++)
            {
                if (_spots[i] != null && _spots[i].Revealed) found++;
            }
            if (_spots.Count > 0 && found >= _spots.Count) Solve();
        }

        public override string ProgressText
        {
            get
            {
                int found = 0;
                for (int i = 0; i < _spots.Count; i++)
                {
                    if (_spots[i] != null && _spots[i].Revealed) found++;
                }
                return "痕迹 " + found + " / " + _spots.Count;
            }
        }
    }
}
