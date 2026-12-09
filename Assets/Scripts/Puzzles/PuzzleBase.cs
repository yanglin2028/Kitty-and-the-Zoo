// ---------------------------------------------------------------------------
//  PuzzleBase.cs - shared plumbing for the six puzzle types from the design
//  document.  Every puzzle polls the world instead of listening for events, so
//  the order in which components update can never break a puzzle.
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    public abstract class PuzzleBase : MonoBehaviour
    {
        public PuzzleDef Def;
        public LevelInstance Level;
        public bool Solved;

        float _clock;

        /// <summary>Seconds since the puzzle started, used by the hint system.</summary>
        public float Clock
        {
            get { return _clock; }
        }

        public virtual void Init(LevelInstance level, PuzzleDef def)
        {
            Level = level;
            Def = def;
            _clock = 0f;
            OnSetup();
        }

        protected virtual void OnSetup()
        {
        }

        void Update()
        {
            if (Def == null || Level == null) return;
            Step(Time.deltaTime);
        }

        /// <summary>Advance the puzzle.  Called from Update, and directly by the
        /// editor smoke test so a whole solution can be replayed head-less.</summary>
        public void Step(float dt)
        {
            if (Def == null || Level == null) return;
            _clock += dt;
            if (!Solved) Tick(dt);
        }

        protected abstract void Tick(float dt);

        /// <summary>Reveal the next hint tier.  Returns the text to show.</summary>
        public string HintText(int tier)
        {
            if (Def == null) return "";
            if (tier <= 1) return Def.Hint1;
            if (tier == 2) return Def.Hint2;
            return Def.Hint3;
        }

        public virtual string ProgressText
        {
            get { return ""; }
        }

        public virtual void OnMeow(Vector2 at)
        {
        }

        protected void Solve()
        {
            if (Solved) return;
            Solved = true;
            Level.OnPuzzleSolved(Def);
            AudioBank.Play("success", 0.9f, 1f);
            if (Level.Player != null)
            {
                Level.Player.ShowToast("解开了！", GameConfig.UiGreen);
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPuzzleSolved(Def);
            }
        }

        protected void Fail(string message)
        {
            AudioBank.Play("error", 0.8f, 1f);
            if (GameManager.Instance != null && !string.IsNullOrEmpty(message))
            {
                GameManager.Instance.ShowToast(message, GameConfig.UiRed);
            }
        }

        protected CatController Cat
        {
            get { return Level != null ? Level.Player : null; }
        }

        protected bool CatOn(WorldEntity target, float halfWidth, float halfHeight)
        {
            if (target == null || !target.Live || Cat == null) return false;
            return Mathf.Abs(Cat.Center.x - target.Position.x) < halfWidth &&
                   Mathf.Abs(Cat.Center.y - target.Position.y) < halfHeight;
        }
    }
}
