// ---------------------------------------------------------------------------
//  WorldManager.cs
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    /// <summary>Owns the normal world / 异世界 switch and the gravity that goes with it.</summary>
    public class WorldManager : MonoBehaviour
    {
        public LevelInstance Level;
        public WorldMode Mode = WorldMode.Normal;
        public CameraRig Rig;

        public bool IsMirror
        {
            get { return Mode == WorldMode.Mirror; }
        }

        public void Init(LevelInstance level, CameraRig rig)
        {
            Level = level;
            Rig = rig;
            Apply(WorldMode.Normal, true);
        }

        public void Flip()
        {
            Apply(Mode == WorldMode.Normal ? WorldMode.Mirror : WorldMode.Normal, false);
        }

        public void Apply(WorldMode mode, bool silent)
        {
            Mode = mode;
            Physics2D.gravity = new Vector2(0f, mode == WorldMode.Mirror ? GameConfig.Gravity : -GameConfig.Gravity);

            if (Level != null)
            {
                if (Level.NormalRoot != null) Level.NormalRoot.SetSolid(mode == WorldMode.Normal);
                if (Level.MirrorRoot != null) Level.MirrorRoot.SetSolid(mode == WorldMode.Mirror);
                Level.ApplyMode(mode);
            }

            if (Rig != null) Rig.SetMode(mode);
            if (!silent) AudioBank.Play("flip", 0.85f, 1f);
        }
    }
}
