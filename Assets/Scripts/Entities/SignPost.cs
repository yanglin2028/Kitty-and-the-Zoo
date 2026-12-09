// ---------------------------------------------------------------------------
//  SignPost.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>A notice board.  Walking close enough shows its text on the HUD.</summary>
    public class SignPost : WorldEntity
    {
        public string Text = "";
        public float Radius = 2.2f;

        public bool WithinRead(Vector2 point)
        {
            return Vector2.Distance(point, Position) < Radius;
        }
    }
}
