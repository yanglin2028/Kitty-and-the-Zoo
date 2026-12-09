// ---------------------------------------------------------------------------
//  OrderedPlatesPuzzle.cs
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    /// <summary>Press the anchors in the given order.  Used by 顺序排列 (per-step
    /// timer) and by the finale (one overall timer).</summary>
    public class OrderedPlatesPuzzle : PuzzleBase
    {
        readonly List<PressurePlate> _plates = new List<PressurePlate>();
        readonly List<bool> _wasPressed = new List<bool>();
        int _step;
        float _timer;
        bool _running;

        protected override void OnSetup()
        {
            for (int i = 0; i < Def.Order.Length; i++)
            {
                PressurePlate p = Level.FindAs<PressurePlate>(Def.Order[i]);
                _plates.Add(p);
                _wasPressed.Add(false);
            }
            _timer = Def.TimeLimit;
        }

        protected override void Tick(float dt)
        {
            if (_plates.Count == 0) return;

            // who is being touched right now?
            for (int i = 0; i < _plates.Count; i++)
            {
                PressurePlate p = _plates[i];
                if (p == null) continue;
                bool touched = CatOn(p, 1.0f, 0.55f);
                p.PressedByCat = touched;

                bool rising = touched && !_wasPressed[i];
                _wasPressed[i] = touched;

                if (!rising) continue;
                if (!p.Live) continue;   // a ghost of the other world cannot be pressed

                if (i == _step)
                {
                    p.Latched = true;
                    PopSpark.Spawn(p.Position, GameConfig.UiGreen);
                    _step++;
                    if (_step >= _plates.Count)
                    {
                        Solve();
                        return;
                    }
                    if (!_running)
                    {
                        _running = true;
                        _timer = Def.StepTimeout > 0f ? Def.StepTimeout : Def.TimeLimit;
                    }
                    else if (Def.StepTimeout > 0f)
                    {
                        _timer = Def.StepTimeout;
                    }
                }
                else
                {
                    ResetAll("顺序错了，从头再来");
                }
            }

            if (!_running || _step == 0) return;

            _timer -= dt;
            if (_timer <= 0f)
            {
                ResetAll("太慢了——锚点熄灭了");
            }
        }

        void ResetAll(string message)
        {
            _step = 0;
            _running = false;
            _timer = Def.TimeLimit > 0f ? Def.TimeLimit : Def.StepTimeout;
            for (int i = 0; i < _plates.Count; i++)
            {
                if (_plates[i] != null) _plates[i].Latched = false;
            }
            Fail(message);
        }

        public override string ProgressText
        {
            get
            {
                if (_plates.Count == 0) return "";
                string s = "锚点 " + _step + " / " + _plates.Count;
                if (_running && _timer > 0f) s += "　剩余 " + Mathf.CeilToInt(_timer) + "s";
                return s;
            }
        }
    }
}
