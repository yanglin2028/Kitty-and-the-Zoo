// ---------------------------------------------------------------------------
//  PopSpark.cs
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>A little burst of sparks, used when a puzzle step lands.</summary>
    public class PopSpark : MonoBehaviour
    {
        SpriteRenderer[] _parts;
        Vector2[] _vel;
        float _life;
        float _duration = 0.6f;

        public static void Spawn(Vector2 position, Color colour)
        {
            GameObject go = new GameObject("popSpark");
            go.transform.position = new Vector3(position.x, position.y, 0f);
            PopSpark p = go.AddComponent<PopSpark>();
            p.Build(colour);
        }

        void Build(Color colour)
        {
            const int count = 6;
            _parts = new SpriteRenderer[count];
            _vel = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("p" + i);
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteBank.Get("icon_paw");
                sr.sortingOrder = 29;
                sr.color = colour;
                go.transform.localScale = new Vector3(0.16f, 0.16f, 1f);
                _parts[i] = sr;
                float a = (Mathf.PI * 2f / count) * i + Random.Range(-0.2f, 0.2f);
                _vel[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(1.6f, 3.2f);
            }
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
            for (int i = 0; i < _parts.Length; i++)
            {
                _parts[i].transform.localPosition += (Vector3)(_vel[i] * Time.deltaTime);
                _vel[i] *= 0.9f;
                Color c = _parts[i].color;
                _parts[i].color = new Color(c.r, c.g, c.b, 1f - k);
            }
        }
    }
}
