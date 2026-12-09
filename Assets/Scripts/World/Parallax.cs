// ---------------------------------------------------------------------------
//  Parallax.cs
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    /// <summary>Moves a backdrop layer more slowly than the camera.</summary>
    public class Parallax : MonoBehaviour
    {
        public Backdrop Rig;
        public float Factor;
        public float BaseY;

        void LateUpdate()
        {
            if (Rig == null || Rig.Cam == null) return;
            float camX = Rig.Cam.transform.position.x;
            transform.position = new Vector3(camX * Factor, BaseY, transform.position.z);
        }
    }
}
