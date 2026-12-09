// ---------------------------------------------------------------------------
//  Lever.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>A wall lever.  Pushing it flips the sprite and latches it on.</summary>
    public class Lever : WorldEntity
    {
        public bool On;

        public override bool CanInteract
        {
            get { return !On; }
        }

        public override string Prompt
        {
            get { return On ? "" : "拉下拉杆"; }
        }

        public override void Interact(CatController cat)
        {
            if (On) return;
            On = true;
            SetSprite("lever_right");
            AudioBank.Play("unlock", 0.75f, 1.25f);
        }

        public void ResetLever()
        {
            On = false;
            SetSprite("lever_left");
        }

        public override void ResetToInitial()
        {
            ResetLever();
        }

        /// <summary>Does the cat's body overlap this lever's little zone?</summary>
        public bool WithinReach(Vector2 point, float radius)
        {
            return Mathf.Abs(point.x - Position.x) < radius &&
                   Mathf.Abs(point.y - Position.y) < radius + 0.6f;
        }
    }
}
