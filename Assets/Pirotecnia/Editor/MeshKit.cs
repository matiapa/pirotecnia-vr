using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Pirotecnia.EditorTools
{
    /// <summary>Arma mallas de pocas caras con color de vértice y UV al atlas de etiquetas.</summary>
    public sealed class MeshKit
    {
        readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        public int VertexCount => vertices.Count;

        int Add(Vector3 p, Vector3 n, Color c, Vector2 uv)
        {
            vertices.Add(p);
            normals.Add(n);
            colors.Add(c);
            uvs.Add(uv);
            return vertices.Count - 1;
        }

        void Tri(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        /// <summary>Una cara rectangular vista desde donde apunta normal; up es el arriba de la etiqueta.</summary>
        public void Face(Vector3 center, Vector3 normal, Vector3 up, float width, float height, Color color, Rect? label = null)
        {
            var right = Vector3.Cross(normal, up).normalized * (width * .5f);
            var half = up.normalized * (height * .5f);
            var r = label ?? new Rect(LabelArt.White, Vector2.zero);
            int a = Add(center - right - half, normal, color, new Vector2(r.xMin, r.yMin));
            int b = Add(center - right + half, normal, color, new Vector2(r.xMin, r.yMax));
            int c = Add(center + right + half, normal, color, new Vector2(r.xMax, r.yMax));
            int d = Add(center + right - half, normal, color, new Vector2(r.xMax, r.yMin));
            Tri(a, b, c);
            Tri(a, c, d);
        }

        /// <summary>Caja; con label las cuatro caras de costado la llevan y van en blanco.</summary>
        public void Box(Vector3 center, Vector3 size, Color color, Rect? label = null, Color? top = null)
        {
            var side = label != null ? Color.white : color;
            float x = size.x * .5f, y = size.y * .5f, z = size.z * .5f;
            Face(center + Vector3.back * z, Vector3.back, Vector3.up, size.x, size.y, side, label);
            Face(center + Vector3.forward * z, Vector3.forward, Vector3.up, size.x, size.y, side, label);
            Face(center + Vector3.left * x, Vector3.left, Vector3.up, size.z, size.y, side, label);
            Face(center + Vector3.right * x, Vector3.right, Vector3.up, size.z, size.y, side, label);
            Face(center + Vector3.up * y, Vector3.up, Vector3.forward, size.x, size.z, top ?? color);
            Face(center + Vector3.down * y, Vector3.down, Vector3.back, size.x, size.z, color * .6f);
        }

        /// <summary>
        /// Tronco de cono de a hasta b. Con label la envuelve <paramref name="wraps"/> veces. inside: se ve de adentro.
        /// </summary>
        public void Tube(Vector3 a, Vector3 b, float radiusA, float radiusB, int sides, Color color, bool capA = true,
            bool capB = true, Rect? label = null, int wraps = 1, bool inside = false, bool vertical = false)
        {
            var axis = b - a;
            float length = axis.magnitude;
            var turn = Quaternion.FromToRotation(Vector3.up, axis / length);
            var r = label ?? new Rect(LabelArt.White, Vector2.zero);
            var sideColor = label != null ? Color.white : color;
            float slope = (radiusA - radiusB) / length;
            int perWrap = Mathf.Max(1, sides / wraps);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides - Mathf.PI * .5f, a1 = (i + 1) * Mathf.PI * 2f / sides - Mathf.PI * .5f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                float u0 = Mathf.Lerp(r.xMin, r.xMax, (i % perWrap) / (float)perWrap);
                float u1 = Mathf.Lerp(r.xMin, r.xMax, (i % perWrap + 1) / (float)perWrap);
                Vector3 n0 = turn * (d0 + Vector3.up * slope).normalized, n1 = turn * (d1 + Vector3.up * slope).normalized;
                if (inside)
                {
                    n0 = -n0;
                    n1 = -n1;
                }
                Vector2 ubl = new Vector2(u0, r.yMin), utl = new Vector2(u0, r.yMax), utr = new Vector2(u1, r.yMax),
                    ubr = new Vector2(u1, r.yMin);
                if (vertical && label != null)
                {
                    // Se lee de abajo hacia arriba.
                    float v0 = Mathf.Lerp(r.yMax, r.yMin, (i % perWrap) / (float)perWrap);
                    float v1 = Mathf.Lerp(r.yMax, r.yMin, (i % perWrap + 1) / (float)perWrap);
                    ubl = new Vector2(r.xMin, v0);
                    utl = new Vector2(r.xMax, v0);
                    utr = new Vector2(r.xMax, v1);
                    ubr = new Vector2(r.xMin, v1);
                }
                int bl = Add(a + turn * (d0 * radiusA), n0, sideColor, ubl);
                int tl = Add(b + turn * (d0 * radiusB), n0, sideColor, utl);
                int tr = Add(b + turn * (d1 * radiusB), n1, sideColor, utr);
                int br = Add(a + turn * (d1 * radiusA), n1, sideColor, ubr);
                if (inside)
                {
                    Tri(bl, tr, tl);
                    Tri(bl, br, tr);
                }
                else
                {
                    Tri(bl, tl, tr);
                    Tri(bl, tr, br);
                }
            }
            if (capA && radiusA > 0f) Disc(a, -axis, radiusA, sides, color);
            if (capB && radiusB > 0f) Disc(b, axis, radiusB, sides, color);
        }

        /// <summary>Disco (o anillo, con inner) mirando hacia normal.</summary>
        public void Disc(Vector3 center, Vector3 normal, float radius, int sides, Color color, float inner = 0f)
        {
            var turn = Quaternion.FromToRotation(Vector3.up, normal.normalized);
            var n = normal.normalized;
            var uv = LabelArt.White;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = turn * new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = turn * new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                if (inner <= 0f)
                {
                    Tri(Add(center, n, color, uv), Add(center + d1 * radius, n, color, uv), Add(center + d0 * radius, n, color, uv));
                    continue;
                }
                int o0 = Add(center + d0 * radius, n, color, uv), o1 = Add(center + d1 * radius, n, color, uv);
                int i0 = Add(center + d0 * inner, n, color, uv), i1 = Add(center + d1 * inner, n, color, uv);
                Tri(i0, o1, o0);
                Tri(i0, i1, o1);
            }
        }

        /// <summary>Perfil de revolución: (radio, alto) de abajo hacia arriba.</summary>
        public void Lathe(Vector2[] profile, int sides, Color color)
        {
            for (int i = 0; i + 1 < profile.Length; i++)
                Tube(Vector3.up * profile[i].y, Vector3.up * profile[i + 1].y, profile[i].x, profile[i + 1].x, sides, color,
                    false, false);
        }

        /// <summary>Bola envuelta: las franjas del medio llevan la etiqueta, repetida dos veces.</summary>
        public void Ball(Vector3 center, float radius, int sides, int stacks, Color color, Rect label)
        {
            for (int s = 0; s < stacks; s++)
            {
                float v0 = s / (float)stacks, v1 = (s + 1f) / stacks;
                float l0 = (v0 - .5f) * Mathf.PI, l1 = (v1 - .5f) * Mathf.PI;
                bool printed = s > 0 && s < stacks - 1;
                for (int i = 0; i < sides; i++)
                {
                    float u0 = i / (float)sides, u1 = (i + 1f) / sides;
                    var p = new[] { Point(u0, l0), Point(u0, l1), Point(u1, l1), Point(u1, l0) };
                    var uv = new Vector2[4];
                    float x0 = Mathf.Lerp(label.xMin, label.xMax, u0 * 2f % 1f);
                    float x1 = Mathf.Lerp(label.xMin, label.xMax, u0 * 2f % 1f + 2f / sides);
                    float y0 = Mathf.Lerp(label.yMin, label.yMax, (s - 1f) / (stacks - 2f));
                    float y1 = Mathf.Lerp(label.yMin, label.yMax, s / (stacks - 2f));
                    uv[0] = new Vector2(x0, y0);
                    uv[1] = new Vector2(x0, y1);
                    uv[2] = new Vector2(x1, y1);
                    uv[3] = new Vector2(x1, y0);
                    int first = VertexCount;
                    for (int k = 0; k < 4; k++)
                        Add(center + p[k] * radius, p[k], printed ? Color.white : color, printed ? uv[k] : LabelArt.White);
                    Tri(first, first + 1, first + 2);
                    Tri(first, first + 2, first + 3);
                }
            }

            static Vector3 Point(float u, float lat)
            {
                float a = u * Mathf.PI * 2f - Mathf.PI * .5f;
                return new Vector3(Mathf.Cos(a) * Mathf.Cos(lat), Mathf.Sin(lat), Mathf.Sin(a) * Mathf.Cos(lat));
            }
        }

        /// <summary>Guarda la malla como asset; si ya existe la reescribe y conserva el GUID.</summary>
        public Mesh Save(string path)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh();
            else mesh.Clear();
            mesh.name = Path.GetFileNameWithoutExtension(path);
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
