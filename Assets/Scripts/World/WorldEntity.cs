// ---------------------------------------------------------------------------
//  WorldEntity.cs - base class for everything that lives in a level, plus the
//  LevelInstance container the puzzles and the cat talk to.
//
//  An object that is not in the current world is not deleted: it stays visible
//  as a faint ghost of the other side.  That is what lets the player look up
//  and see the upside-down zoo she is about to step into.
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public enum WorldMode
    {
        Normal = 0,
        Mirror = 1
    }

    public class WorldEntity : MonoBehaviour
    {
        public const float GhostAlpha = 0.22f;

        public string Id = "";
        public WorldSide Side = WorldSide.Both;
        public Vector2 Home;
        public float Horizon;
        public SpriteRenderer Renderer;
        public SpriteRenderer[] ExtraRenderers;
        public bool FlipSpriteInMirror = true;
        public LevelInstance Level;

        /// <summary>True when this thing only exists on the *other* side right now.</summary>
        public bool Ghost { get; protected set; }

        /// <summary>Where Apply() last put this object (mirrored or not).  Subclasses
        /// that animate their own position should build on this, never on Home.</summary>
        public Vector2 AppliedHome { get; protected set; }

        public Vector2 Position
        {
            get { return new Vector2(transform.position.x, transform.position.y); }
        }

        public bool ActiveInMode(WorldMode mode)
        {
            if (Side == WorldSide.Both) return true;
            if (mode == WorldMode.Mirror) return Side == WorldSide.MirrorOnly;
            return Side == WorldSide.NormalOnly;
        }

        public virtual void Apply(WorldMode mode)
        {
            bool inWorld = ActiveInMode(mode);
            Ghost = !inWorld;
            if (!gameObject.activeSelf) gameObject.SetActive(true);

            if (inWorld && Side == WorldSide.Both)
            {
                transform.localPosition = new Vector3(Home.x, MirrorMath.FlipY(Home.y, Horizon), 0f);
            }
            AppliedHome = new Vector2(transform.localPosition.x, transform.localPosition.y);

            bool flip = mode == WorldMode.Mirror;
            if (Renderer != null)
            {
                if (FlipSpriteInMirror) Renderer.flipY = flip;
                Color c = Renderer.color;
                Renderer.color = new Color(c.r, c.g, c.b, inWorld ? 1f : GhostAlpha);
            }
            if (ExtraRenderers != null)
            {
                for (int i = 0; i < ExtraRenderers.Length; i++)
                {
                    SpriteRenderer sr = ExtraRenderers[i];
                    if (sr == null) continue;
                    if (FlipSpriteInMirror) sr.flipY = flip;
                    Color c = sr.color;
                    sr.color = new Color(c.r, c.g, c.b, inWorld ? 1f : GhostAlpha);
                }
            }
        }

        // ---- things the cat can do to it -----------------------------------
        public virtual bool CanInteract
        {
            get { return false; }
        }

        public virtual string Prompt
        {
            get { return "互动"; }
        }

        public virtual void Interact(CatController cat)
        {
        }

        /// <summary>The same verb run backwards (Shift+E / right click): only the
        /// things that can be dialled up have anything to do here.</summary>
        public virtual void ReverseInteract(CatController cat)
        {
        }

        public virtual void Meow(CatController cat)
        {
        }

        /// <summary>True while the cat is allowed to touch this thing at all.</summary>
        public bool Live
        {
            get { return !Ghost; }
        }

        public void SetSprite(string spriteName)
        {
            if (Renderer != null) Renderer.sprite = SpriteBank.Get(spriteName);
        }

        /// <summary>Re-link the references a level built at runtime would have set up.
        /// Called both right after building and when a level that was baked into the
        /// scene is adopted, because Unity does not serialise private fields.</summary>
        public virtual void Rebind()
        {
            if (Renderer == null) Renderer = GetComponent<SpriteRenderer>();
            SpriteRenderer[] all = GetComponentsInChildren<SpriteRenderer>(true);
            List<SpriteRenderer> extra = new List<SpriteRenderer>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i] != Renderer) extra.Add(all[i]);
            }
            ExtraRenderers = extra.ToArray();
        }

        /// <summary>Put the object back to how the level starts.  Used by R / restart.</summary>
        public virtual void ResetToInitial()
        {
        }

        protected Transform FindChild(string childName)
        {
            Transform[] all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i] != transform && all[i].name == childName) return all[i];
            }
            return null;
        }

        protected SpriteRenderer FindChildRenderer(string childName)
        {
            Transform t = FindChild(childName);
            return t != null ? t.GetComponent<SpriteRenderer>() : null;
        }
    }

    /// <summary>One built level: its geometry roots, its entities, its puzzles.</summary>
    public class LevelInstance
    {
        public LevelDef Def;
        public WorldRoot NormalRoot;
        public WorldRoot MirrorRoot;
        public Transform EntityRoot;
        public CatController Player;
        public WorldMode Mode = WorldMode.Normal;
        public bool PuzzleSolved;
        public bool Completed;
        /// <summary>True when the level was taken over from the scene rather than
        /// generated from LevelLibrary.</summary>
        public bool Adopted;

        public readonly List<WorldEntity> Entities = new List<WorldEntity>();
        readonly Dictionary<string, WorldEntity> _byId = new Dictionary<string, WorldEntity>();
        public readonly List<PuzzleBase> Puzzles = new List<PuzzleBase>();

        public float Horizon
        {
            get { return Def != null ? Def.Horizon : 0f; }
        }

        public void Register(WorldEntity e)
        {
            Entities.Add(e);
            if (!string.IsNullOrEmpty(e.Id))
            {
                if (_byId.ContainsKey(e.Id))
                {
                    Debug.LogWarning("[KittyZoo] duplicate entity id: " + e.Id);
                }
                else
                {
                    _byId[e.Id] = e;
                }
            }
        }

        public WorldEntity Find(string id)
        {
            WorldEntity e;
            if (!string.IsNullOrEmpty(id) && _byId.TryGetValue(id, out e)) return e;
            return null;
        }

        public T FindAs<T>(string id) where T : WorldEntity
        {
            return Find(id) as T;
        }

        public void ApplyMode(WorldMode mode)
        {
            Mode = mode;
            for (int i = 0; i < Entities.Count; i++)
            {
                WorldEntity e = Entities[i];
                if (e != null) e.Apply(mode);
            }
        }

        // ---- puzzle plumbing -----------------------------------------------
        public void OnPuzzleSolved(PuzzleDef def)
        {
            PuzzleSolved = true;
            if (def == null) return;

            Cage cage = FindAs<Cage>(def.CageId);
            if (cage != null) cage.Open();

            Gate gate = FindAs<Gate>(def.GateId);
            if (gate != null) gate.Open();

            if (def.Kind == PuzzleKind.HiddenObjects)
            {
                OpenAllBurrows();
            }
            else if (def.Kind == PuzzleKind.Finale)
            {
                OpenAllPortals();
            }
        }

        void OpenAllBurrows()
        {
            for (int i = 0; i < Entities.Count; i++)
            {
                Burrow b = Entities[i] as Burrow;
                if (b != null) b.Open();
            }
        }

        void OpenAllPortals()
        {
            for (int i = 0; i < Entities.Count; i++)
            {
                Portal p = Entities[i] as Portal;
                if (p != null) p.Open();
            }
        }
    }
}
