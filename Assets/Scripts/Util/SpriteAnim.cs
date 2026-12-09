// ---------------------------------------------------------------------------
//  SpriteAnim.cs - a very small frame animator, used by the characters.
//
//  Deliberately a plain C# class: the cat owns one, ticks it every frame and
//  pushes the current frame into her SpriteRenderer.  Keeping it out of the
//  component list means the animation state never has to be serialised (which
//  matters because the level can be baked into a scene).
//
//  A sequence that does not exist is simply empty, in which case the caller
//  keeps showing its single fallback sprite - so the game looks right both with
//  the full art set and with the older one-sprite-per-state files.
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    public class SpriteAnim
    {
        public Sprite[] Frames;
        public float Fps = 8f;
        public bool Loop = true;

        float _clock;
        int _index;

        public bool Playing
        {
            get { return Frames != null && Frames.Length > 0; }
        }

        public Sprite Current
        {
            get
            {
                if (!Playing) return null;
                if (_index < 0) _index = 0;
                if (_index >= Frames.Length) _index = Frames.Length - 1;
                return Frames[_index];
            }
        }

        /// <summary>Swap to a new sequence.  Restarts only when something changed,
        /// so holding the same state does not reset the cycle every frame.</summary>
        public void Set(Sprite[] frames, float fps, bool loop)
        {
            bool same = ReferenceEquals(frames, Frames) && Mathf.Approximately(fps, Fps) && loop == Loop;
            Frames = frames;
            Fps = Mathf.Max(0.01f, fps);
            Loop = loop;
            if (!same)
            {
                _clock = 0f;
                _index = 0;
            }
        }

        public void Tick(float dt)
        {
            if (!Playing) return;
            _clock += dt;
            float step = 1f / Fps;
            while (_clock >= step)
            {
                _clock -= step;
                _index++;
                if (_index >= Frames.Length)
                {
                    _index = Loop ? 0 : Frames.Length - 1;
                }
            }
        }
    }
}
