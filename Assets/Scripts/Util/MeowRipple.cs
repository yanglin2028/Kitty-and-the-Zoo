// ---------------------------------------------------------------------------
//  MeowRipple.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    public class MeowRipple : MonoBehaviour
    {
        SpriteRenderer _sr;
        float _life;
        float _duration = 0.55f;

        public static void Spawn(Vector2 position)
        {
            GameObject go = new GameObject("meowRipple");
            go.transform.position = new Vector3(position.x, position.y, 0f);
            MeowRipple r = go.AddComponent<MeowRipple>();
            r.Build();
        }

        void Build()
        {
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = SpriteBank.Get("ui_ring");
            _sr.sortingOrder = 28;
            _sr.color = new Color(1f, 0.95f, 0.8f, 0.55f);
            transform.localScale = new Vector3(0.4f, 0.4f, 1f);
        }

        void Update()
        {
            _life += Time.deltaTime;
            float k = _life / _duration;
            if (k >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            float s = Mathf.Lerp(0.4f, 7f, Ease.OutCubic(k));
            transform.localScale = new Vector3(s, s, 1f);
            if (_sr != null) _sr.color = new Color(1f, 0.95f, 0.8f, (1f - k) * 0.55f);
        }
    }
}
