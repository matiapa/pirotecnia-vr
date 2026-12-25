using System;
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

        readonly List<BoneWeight> weights = new List<BoneWeight>();

        /// <summary>Se aplica a todo lo que se agrega: para armar algo en coordenadas propias y ubicarlo.</summary>
        public Matrix4x4 Xform = Matrix4x4.identity;
        /// <summary>Con esto puesto, cada vértice nuevo queda atado a los huesos que diga.</summary>
        public Func<Vector3, BoneWeight> Skin;

        public int VertexCount => vertices.Count;
        public int TriangleCount => triangles.Count / 3;

        int Add(Vector3 p, Vector3 n, Color c, Vector2 uv)
        {
            if (Skin != null) weights.Add(Skin(p));
            p = Xform.MultiplyPoint3x4(p);
            n = Xform.MultiplyVector(n).normalized;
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

        /// <summary>
        /// Paño de dos triángulos o más: p0 abajo a la izquierda, p1 arriba a la izquierda, p2 arriba a la derecha,
        /// p3 abajo a la derecha (mirándolo de frente). Se parte en celdas de hasta <paramref name="cell"/> metros
        /// para que los faroles, que se calculan por vértice, se noten.
        /// </summary>
        public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color color, float cell = 0f,
            Func<Vector3, Color> paint = null)
        {
            var normal = Vector3.Cross(p1 - p0, p3 - p0).normalized;
            int nu = cell > 0f ? Mathf.Max(1, Mathf.CeilToInt(Mathf.Max((p3 - p0).magnitude, (p2 - p1).magnitude) / cell)) : 1;
            int nv = cell > 0f ? Mathf.Max(1, Mathf.CeilToInt(Mathf.Max((p1 - p0).magnitude, (p2 - p3).magnitude) / cell)) : 1;
            int first = VertexCount;
            var uv = LabelArt.White;
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++)
                {
                    float u = i / (float)nu, v = j / (float)nv;
                    var p = Vector3.Lerp(Vector3.Lerp(p0, p3, u), Vector3.Lerp(p1, p2, u), v);
                    Add(p, normal, paint != null ? paint(p) : color, uv);
                }
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    int a = first + j * (nu + 1) + i, b = a + nu + 1;
                    Tri(a, b, b + 1);
                    Tri(a, b + 1, a + 1);
                }
        }

        /// <summary>Triángulo suelto, visto desde donde a, b, c giran como las agujas del reloj.</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            var normal = Vector3.Cross(b - a, c - a).normalized;
            var uv = LabelArt.White;
            Tri(Add(a, normal, color, uv), Add(b, normal, color, uv), Add(c, normal, color, uv));
        }

        /// <summary>
        /// Superficie redondeada a lo largo de anillos horizontales (elipses de radios x, z), de abajo hacia arriba.
        /// El color se pide por anillo y ángulo (0 = derecha, π/2 = adelante).
        /// </summary>
        public void Loft(Vector3[] centres, Vector2[] radii, int sides, Func<int, float, Color> paint, bool capBottom = true,
            bool capTop = true)
        {
            int rings = centres.Length, first = VertexCount;
            var uv = LabelArt.White;
            Vector3 Point(int r, int i)
            {
                float a = i * Mathf.PI * 2f / sides;
                return centres[r] + new Vector3(Mathf.Cos(a) * radii[r].x, 0f, Mathf.Sin(a) * radii[r].y);
            }
            for (int r = 0; r < rings; r++)
                for (int i = 0; i < sides; i++)
                {
                    var across = Point(r, (i + 1) % sides) - Point(r, (i + sides - 1) % sides);
                    var along = Point(Mathf.Min(r + 1, rings - 1), i) - Point(Mathf.Max(r - 1, 0), i);
                    var n = Vector3.Cross(along, across).normalized;
                    if (n.sqrMagnitude < .5f) n = (Point(r, i) - centres[r]).normalized;
                    Add(Point(r, i), n, paint(r, i * Mathf.PI * 2f / sides), uv);
                }
            for (int r = 0; r + 1 < rings; r++)
                for (int i = 0; i < sides; i++)
                {
                    int a = first + r * sides + i, b = first + r * sides + (i + 1) % sides;
                    Tri(a, a + sides, b + sides);
                    Tri(a, b + sides, b);
                }
            for (int end = 0; end < 2; end++)
            {
                if (end == 0 ? !capBottom : !capTop) continue;
                int r = end == 0 ? 0 : rings - 1;
                var n = end == 0 ? Vector3.down : Vector3.up;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    int c = Add(centres[r], n, paint(r, a0), uv);
                    int p = Add(Point(r, i), n, paint(r, a0), uv), q = Add(Point(r, (i + 1) % sides), n, paint(r, a1), uv);
                    if (end == 0) Tri(c, p, q);
                    else Tri(c, q, p);
                }
            }
        }

        public void Ellipsoid(Vector3 centre, Vector3 radii, int sides, int stacks, Color color, Func<Vector3, Color> paint = null)
        {
            int first = VertexCount;
            var uv = LabelArt.White;
            for (int s = 0; s <= stacks; s++)
            {
                float lat = (s / (float)stacks - .5f) * Mathf.PI;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(lat), Mathf.Sin(lat), Mathf.Sin(a) * Mathf.Cos(lat));
                    var p = centre + Vector3.Scale(d, radii);
                    var n = new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).normalized;
                    Add(p, n, paint != null ? paint(d) : color, uv);
                }
            }
            for (int s = 0; s < stacks; s++)
                for (int i = 0; i < sides; i++)
                {
                    int a = first + s * sides + i, b = first + s * sides + (i + 1) % sides;
                    if (s > 0) Tri(a, b + sides, b);
                    if (s < stacks - 1) Tri(a, a + sides, b + sides);
                }
        }

        /// <summary>
        /// Letras de puntos sobre un plano: center en el medio, right y up del cartel (se lee mirando hacia
        /// Cross(right, up)), pixel = lado de cada punto. '|' separa renglones.
        /// </summary>
        public void Text(string text, Vector3 center, Vector3 right, Vector3 up, float pixel, Color color)
        {
            var lines = text.Split('|');
            right = right.normalized;
            up = up.normalized;
            float step = pixel * 11f;
            for (int l = 0; l < lines.Length; l++)
            {
                var line = lines[l];
                float width = (line.Length * 6 - 1) * pixel;
                var origin = center - right * (width * .5f) + up * ((lines.Length - 1) * step * .5f - l * step - 3.5f * pixel);
                for (int i = 0; i < line.Length; i++)
                {
                    var at = origin + right * (i * 6f * pixel);
                    void Dot(float x, float y, float w, float h)
                    {
                        var p = at + right * (x * pixel) + up * (y * pixel);
                        Quad(p, p + up * (h * pixel), p + up * (h * pixel) + right * (w * pixel), p + right * (w * pixel), color);
                    }
                    var rows = LabelArt.Glyph(char.ToUpperInvariant(line[i]), out bool acute, out bool tilde);
                    if (rows == null) continue;
                    for (int r = 0; r < 7; r++)
                        for (int k = 0; k < 5; k++)
                        {
                            if (rows[r * 6 + k] != '#') continue;
                            int run = 1;
                            while (k + run < 5 && rows[r * 6 + k + run] == '#') run++;
                            Dot(k, 6 - r, run, 1f);
                            k += run;
                        }
                    if (acute) Dot(2f, 7.4f, 2f, 1f);
                    if (tilde) Dot(1f, 7.4f, 3f, 1f);
                }
            }
        }

        /// <summary>Guarda la malla como asset; si ya existe la reescribe y conserva el GUID.</summary>
        public Mesh Save(string path, Matrix4x4[] bindposes = null)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh();
            else mesh.Clear();
            mesh.name = Path.GetFileNameWithoutExtension(path);
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            if (bindposes != null)
            {
                mesh.boneWeights = weights.ToArray();
                mesh.bindposes = bindposes;
            }
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
