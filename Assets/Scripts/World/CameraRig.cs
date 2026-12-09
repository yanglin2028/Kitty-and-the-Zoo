// ---------------------------------------------------------------------------
//  CameraRig.cs
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    /// <summary>Follows the cat horizontally and keeps the horizon in the middle of
    /// the screen so both worlds stay readable at once.</summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera Cam;
        public Transform Target;
        public Rect Bounds = new Rect(0f, 0f, 40f, 0f);
        public float Damping = 7.5f;

        Vector3 _velocity;

        public void SetMode(WorldMode mode)
        {
            if (Cam != null)
            {
                Cam.backgroundColor = mode == WorldMode.Mirror
                    ? new Color(0.16f, 0.12f, 0.30f)
                    : new Color(0.55f, 0.72f, 0.86f);
            }
        }

        void LateUpdate()
        {
            if (Cam == null) return;
            float targetX = Cam.transform.position.x;
            float targetY = Cam.transform.position.y;
            if (Target != null)
            {
                targetX = Target.position.x;
                targetY = Target.position.y * 0.25f;
            }
            targetX = Mathf.Clamp(targetX, Bounds.xMin, Bounds.xMax);
            targetY = Mathf.Clamp(targetY, Bounds.yMin, Bounds.yMax);

            Vector3 pos = Cam.transform.position;
            pos.x = Ease.Damp(pos.x, targetX + 1.2f, Damping, Time.deltaTime);
            pos.y = Ease.Damp(pos.y, targetY, Damping * 0.7f, Time.deltaTime);
            pos.z = -10f;
            Cam.transform.position = pos;
        }
    }
}
