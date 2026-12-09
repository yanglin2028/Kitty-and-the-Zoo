// ---------------------------------------------------------------------------
//  NumberLockPuzzle.cs
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public class NumberLockPuzzle : PuzzleBase
    {
        readonly List<Dial> _dials = new List<Dial>();
        int _expectedLength;

        protected override void OnSetup()
        {
            for (int i = 0; i < Def.Order.Length; i++)
            {
                Dial d = Level.FindAs<Dial>(Def.Order[i]);
                if (d != null) _dials.Add(d);
            }
            _expectedLength = Mathf.Min(_dials.Count, Def.Code.Length);
        }

        protected override void Tick(float dt)
        {
            if (_expectedLength <= 0) return;
            bool match = true;
            for (int i = 0; i < _expectedLength; i++)
            {
                int want = Def.Code[i] - '0';
                if (_dials[i].Digit != want) { match = false; break; }
            }
            if (match) Solve();
        }

        string Current
        {
            get
            {
                string s = "";
                for (int i = 0; i < _dials.Count; i++)
                {
                    if (i > 0) s += "-";
                    s += _dials[i].Digit;
                }
                return s;
            }
        }

        public override string ProgressText
        {
            get { return "刻痕 " + Current + "（目标 " + Def.Code + "）"; }
        }
    }
}
