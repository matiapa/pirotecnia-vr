using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Por dónde puede caminar la gente, en planta: (x, z) del mundo.</summary>
    public sealed class Walkable : MonoBehaviour
    {
        public static Walkable Instance;

        public Rect area = new Rect(-48f, -8.3f, 96f, 16.6f);
        /// <summary>Casas, mesas, auto, postes: no se atraviesan.</summary>
        public Rect[] blocked = new Rect[0];
        /// <summary>La calzada está 10 cm más abajo que las veredas.</summary>
        public float roadHalfWidth = 4.5f, roadDrop = .1f;

        void Awake() => Instance = this;
        void OnEnable() => Instance = this;

        public float GroundY(float z) => Mathf.Abs(z) < roadHalfWidth ? -roadDrop : 0f;

        public bool Inside(Vector2 p)
        {
            for (int i = 0; i < blocked.Length; i++)
                if (blocked[i].Contains(p)) return true;
            return false;
        }

        /// <summary>
        /// Se puede ir derecho de a a b dejando margin de distancia. Lo que ya contiene a <paramref name="a"/>
        /// no cuenta: quien está sentado adentro de su silla tiene que poder salir.
        /// </summary>
        public bool Clear(Vector2 a, Vector2 b, float margin)
        {
            if (!area.Contains(b)) return false;
            for (int i = 0; i < blocked.Length; i++)
            {
                var r = blocked[i];
                if (r.Contains(a)) continue;
                if (Crosses(a, b, new Vector2(r.xMin - margin, r.yMin - margin), new Vector2(r.xMax + margin, r.yMax + margin),
                        r.Contains(b)))
                    return false;
            }
            return true;
        }

        static bool Crosses(Vector2 a, Vector2 b, Vector2 min, Vector2 max, bool endsInside)
        {
            if (endsInside) return true;
            var d = b - a;
            float from = 0f, to = 1f;
            for (int axis = 0; axis < 2; axis++)
            {
                if (Mathf.Abs(d[axis]) < 1e-6f)
                {
                    if (a[axis] < min[axis] || a[axis] > max[axis]) return false;
                    continue;
                }
                float t0 = (min[axis] - a[axis]) / d[axis], t1 = (max[axis] - a[axis]) / d[axis];
                if (t0 > t1) (t0, t1) = (t1, t0);
                from = Mathf.Max(from, t0);
                to = Mathf.Min(to, t1);
                if (from > to) return false;
            }
            // Arrancando dentro del margen, sólo cuenta si se mete más.
            return to > 1e-3f;
        }
    }
}
