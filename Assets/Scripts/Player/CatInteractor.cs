// ---------------------------------------------------------------------------
//  CatInteractor.cs - the cat's two quiet verbs: swipe (E) and meow (Q).
//  Everything is found by distance, so no trigger volumes are involved.
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    public class CatInteractor : MonoBehaviour
    {
        public CatController Cat;

        WorldEntity _target;
        float _meowCooldown;

        public WorldEntity Target
        {
            get { return _target; }
        }

        public string Prompt
        {
            get
            {
                if (_target == null) return "";
                string p = _target.Prompt;
                return string.IsNullOrEmpty(p) ? "" : p;
            }
        }

        bool Active
        {
            get
            {
                return Cat != null && Cat.ControlEnabled && Cat.Level != null &&
                       GameManager.Instance != null && GameManager.Instance.AcceptsGameplayInput;
            }
        }

        void Update()
        {
            if (_meowCooldown > 0f) _meowCooldown -= Time.deltaTime;

            if (!Active)
            {
                _target = null;
                return;
            }

            _target = FindNearest();

            if (KeyBindings.Down(GameAction.Interact))
            {
                if (_target != null && _target.CanInteract)
                {
                    // Shift runs the verb backwards: dials go down instead of up
                    bool back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                    Cat.PlaySwipe();
                    if (back) _target.ReverseInteract(Cat);
                    else _target.Interact(Cat);
                    _target = null;
                }
            }

            if (KeyBindings.Down(GameAction.Meow) && _meowCooldown <= 0f)
            {
                Meow();
            }
        }

        WorldEntity FindNearest()
        {
            LevelInstance level = Cat.Level;
            if (level == null) return null;

            WorldEntity best = null;
            float bestDistance = GameConfig.InteractRadius;
            Vector2 me = Cat.Center;
            for (int i = 0; i < level.Entities.Count; i++)
            {
                WorldEntity e = level.Entities[i];
                if (e == null || !e.gameObject.activeInHierarchy) continue;
                if (e.Ghost) continue;          // the other world's copy cannot be touched
                if (!e.CanInteract) continue;
                float d = Vector2.Distance(me, e.Position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = e;
                }
            }
            return best;
        }

        public void Meow()
        {
            _meowCooldown = 0.5f;
            Cat.PlayMeow();

            LevelInstance level = Cat.Level;
            if (level == null) return;

            Vector2 me = Cat.Center;
            int found = 0;
            for (int i = 0; i < level.Entities.Count; i++)
            {
                HiddenSpot spot = level.Entities[i] as HiddenSpot;
                if (spot == null || !spot.gameObject.activeInHierarchy) continue;
                if (spot.Revealed) continue;
                if (!spot.Live) continue;       // only the world the cat is standing in
                if (Vector2.Distance(me, spot.Position) <= GameConfig.MeowRadius)
                {
                    spot.Reveal();
                    found++;
                }
            }

            // a ripple so the meow has some presence in the world
            MeowRipple.Spawn(me);

            if (found == 0 && GameManager.Instance != null)
            {
                GameManager.Instance.ShowToast("喵……附近好像什么都没有", new Color(1f, 1f, 1f, 0.75f));
            }
            else
            {
                for (int i = 0; i < level.Puzzles.Count; i++)
                {
                    level.Puzzles[i].OnMeow(me);
                }
            }
        }
    }
}
