// ---------------------------------------------------------------------------
//  TimedLeversPuzzle.cs
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public class TimedLeversPuzzle : PuzzleBase
    {
        readonly List<Lever> _levers = new List<Lever>();
        readonly List<bool> _wasOn = new List<bool>();
        int _step;
        float _timer;
        bool _running;

        protected override void OnSetup()
        {
            for (int i = 0; i < Def.Order.Length; i++)
            {
                Lever l = Level.FindAs<Lever>(Def.Order[i]);
                _levers.Add(l);
                _wasOn.Add(false);
            }
            _timer = Def.TimeLimit;
        }

        protected override void Tick(float dt)
        {
            if (_levers.Count == 0) return;

            for (int i = 0; i < _levers.Count; i++)
            {
                Lever l = _levers[i];
                if (l == null) continue;
                bool rising = l.On && !_wasOn[i];
                _wasOn[i] = l.On;
                if (!rising) continue;

                if (i == _step)
                {
                    _step++;
                    PopSpark.Spawn(l.Position, GameConfig.UiGold);
                    if (!_running)
                    {
                        _running = true;
                        _timer = Def.TimeLimit > 0f ? Def.TimeLimit : 15f;
                    }
                    if (_step >= _levers.Count)
                    {
                        Solve();
                        return;
                    }
                }
                else
                {
                    ResetAll("顺序错了，拉杆全部弹回去了");
                    return;
                }
            }

            if (!_running) return;
            _timer -= dt;
            if (_timer <= 0f) ResetAll("猎豹跑掉了——重新来");
        }

        void ResetAll(string message)
        {
            _step = 0;
            _running = false;
            _timer = Def.TimeLimit > 0f ? Def.TimeLimit : 15f;
            for (int i = 0; i < _levers.Count; i++)
            {
                if (_levers[i] != null)
                {
                    _levers[i].ResetLever();
                    _wasOn[i] = false;
                }
            }
            Fail(message);
        }

        public override string ProgressText
        {
            get
            {
                if (_levers.Count == 0) return "";
                string s = "拉杆 " + _step + " / " + _levers.Count;
                if (_running && _timer > 0f) s += "　剩余 " + Mathf.CeilToInt(_timer) + "s";
                return s;
            }
        }
    }
}
