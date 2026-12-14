using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ARPractice.Common
{
    /// <summary>
    /// Процедурный построитель низкополигональных мешей.
    /// Каждый примитив добавляется в общий меш с учётом текущей матрицы
    /// трансформации и номера подмеша (= номер материала). Итог — один
    /// оптимизированный Mesh с несколькими submesh вместо десятков объектов.
    /// Грани выпуклых фигур автоматически ориентируются наружу.
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Vector3> _n = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<List<int>> _sub = new List<List<int>>();
        readonly Stack<Matrix4x4> _stack = new Stack<Matrix4x4>();
        Matrix4x4 _m = Matrix4x4.identity;

        public float UvScale = 2f;
        /// <summary>Вывернуть грани внутрь (для внутренней поверхности абажура, кашпо и т.п.).</summary>
        public bool Invert;

        // ------------------------------------------------------------ матрицы
        public void Push(Vector3 pos, Quaternion rot, Vector3 scale)
        {
            _stack.Push(_m);
            _m = _m * Matrix4x4.TRS(pos, rot, scale);
        }

        public void Push(Vector3 pos, Quaternion rot) => Push(pos, rot, Vector3.one);
        public void Push(Vector3 pos) => Push(pos, Quaternion.identity, Vector3.one);
        public void Pop() => _m = _stack.Count > 0 ? _stack.Pop() : Matrix4x4.identity;

        List<int> Sub(int i)
        {
            while (_sub.Count <= i) _sub.Add(new List<int>());
            return _sub[i];
        }

        // ------------------------------------------------------------ низкий уровень
        Vector2 PlanarUV(Vector3 p, Vector3 n)
        {
            var a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            if (a.y >= a.x && a.y >= a.z) return new Vector2(p.x, p.z) * UvScale;
            if (a.x >= a.z) return new Vector2(p.z, p.y) * UvScale;
            return new Vector2(p.x, p.y) * UvScale;
        }

        /// <summary>Треугольник в локальных координатах примитива; нормаль по вершинам (smooth) или плоская.</summary>
        void Tri(Vector3 a, Vector3 b, Vector3 c, int sub, Vector3? na = null, Vector3? nb = null, Vector3? nc = null)
        {
            Vector3 wa = _m.MultiplyPoint3x4(a), wb = _m.MultiplyPoint3x4(b), wc = _m.MultiplyPoint3x4(c);
            // зеркальная матрица (отрицательный масштаб) меняет порядок обхода
            bool flip = (_m.determinant < 0) ^ Invert;
            Vector3 flat = Vector3.Cross(wb - wa, wc - wa).normalized * (flip ? -1f : 1f);
            Matrix4x4 nm = _m.inverse.transpose;
            float ns = Invert ? -1f : 1f;
            Vector3 n0 = na.HasValue ? nm.MultiplyVector(na.Value).normalized * ns : flat;
            Vector3 n1 = nb.HasValue ? nm.MultiplyVector(nb.Value).normalized * ns : flat;
            Vector3 n2 = nc.HasValue ? nm.MultiplyVector(nc.Value).normalized * ns : flat;
            int i = _v.Count;
            _v.Add(wa); _v.Add(wb); _v.Add(wc);
            _n.Add(n0); _n.Add(n1); _n.Add(n2);
            _uv.Add(PlanarUV(wa, flat)); _uv.Add(PlanarUV(wb, flat)); _uv.Add(PlanarUV(wc, flat));
            var s = Sub(sub);
            if (flip) { s.Add(i); s.Add(i + 2); s.Add(i + 1); }
            else { s.Add(i); s.Add(i + 1); s.Add(i + 2); }
        }

        /// <summary>Плоский выпуклый многоугольник, развёрнутый наружу относительно точки center.</summary>
        public void Face(IList<Vector3> pts, Vector3 center, int sub)
        {
            Vector3 n = Vector3.zero, c = Vector3.zero;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 a = pts[i], b = pts[(i + 1) % pts.Count];
                n.x += (a.y - b.y) * (a.z + b.z);
                n.y += (a.z - b.z) * (a.x + b.x);
                n.z += (a.x - b.x) * (a.y + b.y);
                c += a;
            }
            c /= pts.Count;
            // Нормаль Ньюэлла совпадает с Cross(b-a, c-a) для порядка pts — это лицевая сторона в Unity.
            // Если она смотрит внутрь фигуры, обходим вершины в обратном порядке.
            bool outward = Vector3.Dot(n, c - center) > 0f;
            for (int i = 1; i < pts.Count - 1; i++)
            {
                if (outward) Tri(pts[0], pts[i], pts[i + 1], sub);
                else Tri(pts[0], pts[i + 1], pts[i], sub);
            }
        }

        // ------------------------------------------------------------ примитивы
        /// <summary>Коробка с фаской (bevel). При bevel=0 — обычный параллелепипед.</summary>
        public void Box(Vector3 center, Vector3 size, int sub, float bevel = 0f)
        {
            Vector3 h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
            if (b <= 0.0001f)
            {
                for (int axis = 0; axis < 3; axis++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var pts = new List<Vector3>(4);
                        for (int k = 0; k < 4; k++)
                        {
                            float u = (k == 0 || k == 3) ? -1 : 1;
                            float v = (k < 2) ? -1 : 1;
                            Vector3 p = Vector3.zero;
                            p[axis] = s * h[axis];
                            p[(axis + 1) % 3] = u * h[(axis + 1) % 3];
                            p[(axis + 2) % 3] = v * h[(axis + 2) % 3];
                            pts.Add(center + p);
                        }
                        Face(pts, center, sub);
                    }
                return;
            }

            // точки углов: для каждого угла 3 вершины, сдвинутые по осям
            Vector3 P(int axis, int sx, int sy, int sz)
            {
                var sgn = new Vector3(sx, sy, sz);
                Vector3 p = new Vector3(sgn.x * (h.x - b), sgn.y * (h.y - b), sgn.z * (h.z - b));
                p[axis] = sgn[axis] * h[axis];
                return center + p;
            }

            // 6 основных граней
            for (int axis = 0; axis < 3; axis++)
                for (int s = -1; s <= 1; s += 2)
                {
                    var pts = new List<Vector3>();
                    int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
                    int[,] q = { { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, 1 } };
                    for (int k = 0; k < 4; k++)
                    {
                        var sg = new int[3];
                        sg[axis] = s; sg[a1] = q[k, 0]; sg[a2] = q[k, 1];
                        pts.Add(P(axis, sg[0], sg[1], sg[2]));
                    }
                    Face(pts, center, sub);
                }
            // 12 рёбер-фасок
            for (int axis = 0; axis < 3; axis++)
            {
                int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
                for (int s1 = -1; s1 <= 1; s1 += 2)
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                    {
                        var pts = new List<Vector3>();
                        foreach (int sa in new[] { -1, 1 })
                        {
                            var sg = new int[3]; sg[axis] = sa; sg[a1] = s1; sg[a2] = s2;
                            pts.Add(P(a1, sg[0], sg[1], sg[2]));
                        }
                        foreach (int sa in new[] { 1, -1 })
                        {
                            var sg = new int[3]; sg[axis] = sa; sg[a1] = s1; sg[a2] = s2;
                            pts.Add(P(a2, sg[0], sg[1], sg[2]));
                        }
                        Face(pts, center, sub);
                    }
            }
            // 8 угловых треугольников
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        Face(new[] { P(0, sx, sy, sz), P(1, sx, sy, sz), P(2, sx, sy, sz) }, center, sub);
        }

        /// <summary>Цилиндр / усечённый конус от основания (y=0) вверх. smooth — гладкие боковые нормали.</summary>
        public void Cylinder(Vector3 baseCenter, float rBottom, float rTop, float height, int seg, int sub,
            bool smooth = true, bool capBottom = true, bool capTop = true, float startAngle = 0f, float arc = 360f, int capSub = -1)
        {
            if (capSub < 0) capSub = sub;
            bool full = arc >= 359.9f;
            int ring = full ? seg : seg + 1;
            var bot = new Vector3[ring];
            var top = new Vector3[ring];
            var nrm = new Vector3[ring];
            float slope = (rBottom - rTop) / Mathf.Max(height, 1e-4f);
            for (int i = 0; i < ring; i++)
            {
                float a = (startAngle + arc * i / seg) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                bot[i] = baseCenter + dir * rBottom;
                top[i] = baseCenter + dir * rTop + Vector3.up * height;
                nrm[i] = (dir + Vector3.up * slope).normalized;
            }
            int count = full ? seg : seg;
            for (int i = 0; i < count; i++)
            {
                int j = full ? (i + 1) % seg : i + 1;
                if (smooth)
                {
                    Tri(bot[i], top[i], top[j], sub, nrm[i], nrm[i], nrm[j]);
                    Tri(bot[i], top[j], bot[j], sub, nrm[i], nrm[j], nrm[j]);
                }
                else
                {
                    var c = baseCenter + Vector3.up * height * 0.5f;
                    if (rTop > 1e-5f) Face(new[] { bot[i], bot[j], top[j], top[i] }, c, sub);
                    else Face(new[] { bot[i], bot[j], top[i] }, c, sub);
                }
            }
            var center = baseCenter + Vector3.up * height * 0.5f;
            if (capTop && rTop > 1e-5f)
            {
                var tc = baseCenter + Vector3.up * height;
                for (int i = 0; i < count; i++)
                {
                    int j = full ? (i + 1) % seg : i + 1;
                    Tri(tc, top[j], top[i], capSub, Vector3.up, Vector3.up, Vector3.up);
                }
            }
            if (capBottom && rBottom > 1e-5f)
            {
                for (int i = 0; i < count; i++)
                {
                    int j = full ? (i + 1) % seg : i + 1;
                    Tri(baseCenter, bot[i], bot[j], capSub, Vector3.down, Vector3.down, Vector3.down);
                }
            }
            if (!full)
            {
                // торцы сектора (полуцилиндр крышки сундука и т.п.)
                Face(new[] { baseCenter, bot[0], top[0], baseCenter + Vector3.up * height }, center + (bot[seg / 2] - baseCenter) * 0.5f, capSub);
                Face(new[] { baseCenter, bot[seg], top[seg], baseCenter + Vector3.up * height }, center + (bot[seg / 2] - baseCenter) * 0.5f, capSub);
            }
        }

        /// <summary>Эллипсоид (UV-сфера) с центром center и радиусами radii.</summary>
        public void Sphere(Vector3 center, Vector3 radii, int lon, int lat, int sub, bool smooth = true, float latFrom = 0f, float latTo = 1f)
        {
            Vector3 Pt(int i, int j, out Vector3 n)
            {
                float th = Mathf.Lerp(latFrom, latTo, (float)j / lat) * Mathf.PI;  // 0 — верх
                float ph = 2f * Mathf.PI * i / lon;
                var unit = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                n = new Vector3(unit.x / radii.x, unit.y / radii.y, unit.z / radii.z).normalized;
                return center + Vector3.Scale(unit, radii);
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    var a = Pt(i, j, out var na); var b = Pt(i + 1, j, out var nb);
                    var c = Pt(i + 1, j + 1, out var nc); var d = Pt(i, j + 1, out var nd);
                    if (smooth)
                    {
                        if ((a - b).sqrMagnitude > 1e-12f) Tri(a, b, c, sub, na, nb, nc);
                        if ((c - d).sqrMagnitude > 1e-12f) Tri(a, c, d, sub, na, nc, nd);
                    }
                    else
                    {
                        if ((a - b).sqrMagnitude > 1e-12f) Face(new[] { a, b, c }, center, sub);
                        if ((c - d).sqrMagnitude > 1e-12f) Face(new[] { a, c, d }, center, sub);
                    }
                }
        }

        /// <summary>Тор в плоскости XZ.</summary>
        public void Torus(Vector3 center, float R, float r, int seg, int side, int sub)
        {
            Vector3 Pt(int i, int j, out Vector3 n)
            {
                float u = 2f * Mathf.PI * i / seg, v = 2f * Mathf.PI * j / side;
                var dir = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u));
                n = dir * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                return center + dir * R + n * r;
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    var a = Pt(i, j, out var na); var b = Pt(i + 1, j, out var nb);
                    var c = Pt(i + 1, j + 1, out var nc); var d = Pt(i, j + 1, out var nd);
                    Tri(a, c, b, sub, na, nc, nb);
                    Tri(a, d, c, sub, na, nd, nc);
                }
        }

        /// <summary>Выпуклая многоугольная призма вдоль Y (контур в XZ).</summary>
        public void Prism(IList<Vector2> outline, float y0, float y1, int sub, int capSub = -1)
        {
            if (capSub < 0) capSub = sub;
            int n = outline.Count;
            var c = Vector3.zero;
            foreach (var p in outline) c += new Vector3(p.x, 0, p.y);
            c /= n; c.y = (y0 + y1) * 0.5f;
            var bottom = new List<Vector3>(); var top = new List<Vector3>();
            foreach (var p in outline) { bottom.Add(new Vector3(p.x, y0, p.y)); top.Add(new Vector3(p.x, y1, p.y)); }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Face(new[] { bottom[i], bottom[j], top[j], top[i] }, c, sub);
            }
            Face(top, c, capSub);
            Face(bottom, c, capSub);
        }

        /// <summary>Объёмная пятиконечная звезда с «гранёным» центром (лицевая и тыльная стороны — пирамидки).</summary>
        public void Star(Vector3 center, float rOuter, float rInner, float depth, int sub, int points = 5)
        {
            int n = points * 2;
            var rim = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / points;
                float r = i % 2 == 0 ? rOuter : rInner;
                rim[i] = center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0);
            }
            var front = center + Vector3.back * depth;
            var back = center + Vector3.forward * depth;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Face(new[] { rim[i], rim[j], front }, center, sub);
                Face(new[] { rim[i], rim[j], back }, center, sub);
            }
        }

        /// <summary>Шестигранный кристалл: призма + острые пирамиды сверху и снизу.</summary>
        public void Crystal(Vector3 baseCenter, float radius, float bodyH, float tipH, float bottomH, int sides, int sub)
        {
            var ring0 = new Vector3[sides]; var ring1 = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius;
                ring0[i] = baseCenter + d + Vector3.up * bottomH;
                ring1[i] = baseCenter + d * 0.92f + Vector3.up * (bottomH + bodyH);
            }
            var tip = baseCenter + Vector3.up * (bottomH + bodyH + tipH);
            var bot = baseCenter;
            var c = baseCenter + Vector3.up * (bottomH + bodyH * 0.5f);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Face(new[] { ring0[i], ring0[j], ring1[j], ring1[i] }, c, sub);
                Face(new[] { ring1[i], ring1[j], tip }, c, sub);
                Face(new[] { ring0[i], ring0[j], bot }, c, sub);
            }
        }

        /// <summary>Лист растения: изогнутая двусторонняя полоса.</summary>
        public void Leaf(Vector3 root, Vector3 dir, float length, float width, float droop, int sub, int seg = 5)
        {
            dir.y = 0; dir.Normalize();
            var side = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 prevL = root, prevR = root, prevC = root;
            for (int i = 1; i <= seg; i++)
            {
                float t = (float)i / seg;
                float w = Mathf.Sin(Mathf.PI * Mathf.Min(t * 1.1f, 1f)) * width * 0.5f;
                Vector3 c = root + dir * (length * t) + Vector3.up * (length * 0.7f * t - droop * t * t);
                Vector3 l = c + side * w + Vector3.up * w * 0.25f;
                Vector3 r = c - side * w + Vector3.up * w * 0.25f;
                var below = (prevC + c) * 0.5f - Vector3.up * 0.5f; // для ориентации
                Face(new[] { prevC, prevL, l, c }, below, sub);
                Face(new[] { prevC, c, r, prevR }, below, sub);
                var above = (prevC + c) * 0.5f + Vector3.up * 0.5f;
                Face(new[] { prevC, prevL, l, c }, above, sub);
                Face(new[] { prevC, c, r, prevR }, above, sub);
                prevL = l; prevR = r; prevC = c;
            }
        }

        // ------------------------------------------------------------ гладкие формы (мебель, персонажи)
        /// <summary>Треугольник, развёрнутый лицом по заданным нормалям (для гладких сеток).</summary>
        void TriN(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, int sub)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb + nc) < 0f) Tri(a, c, b, sub, na, nc, nb);
            else Tri(a, b, c, sub, na, nb, nc);
        }

        void Grid(Vector3[,] p, Vector3[,] n, int sub)
        {
            int nu = p.GetLength(0), nv = p.GetLength(1);
            for (int i = 0; i < nu - 1; i++)
                for (int j = 0; j < nv - 1; j++)
                {
                    TriN(p[i, j], p[i + 1, j], p[i + 1, j + 1], n[i, j], n[i + 1, j], n[i + 1, j + 1], sub);
                    TriN(p[i, j], p[i + 1, j + 1], p[i, j + 1], n[i, j], n[i + 1, j + 1], n[i, j + 1], sub);
                }
        }

        /// <summary>
        /// Мягкая подушка: коробка со скруглёнными рёбрами радиуса radius и «набивкой» puff (м) —
        /// грани выпуклые, как у обивки. Нормали аналитические, швов между гранями нет.
        /// </summary>
        public void Cushion(Vector3 center, Vector3 size, float radius, int sub, float puff = 0f, int res = 10, bool puffBottom = false)
        {
            Vector3 h = size * 0.5f;
            float r = Mathf.Clamp(radius, 0.0005f, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.98f);
            Vector3 inner = h - Vector3.one * r;
            for (int axis = 0; axis < 3; axis++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
                    var dir = Vector3.zero; dir[axis] = s;
                    bool doPuff = puff > 0f && (puffBottom || !(axis == 1 && s < 0));
                    var P = new Vector3[res + 1, res + 1];
                    var N = new Vector3[res + 1, res + 1];
                    for (int i = 0; i <= res; i++)
                        for (int j = 0; j <= res; j++)
                        {
                            // больше вершин у краёв — там скругление
                            float u = Mathf.Sin((-1f + 2f * i / res) * Mathf.PI * 0.5f);
                            float v = Mathf.Sin((-1f + 2f * j / res) * Mathf.PI * 0.5f);
                            var p = Vector3.zero; p[axis] = s * h[axis]; p[a1] = u * h[a1]; p[a2] = v * h[a2];
                            var q = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                            var nn = p - q;
                            nn = nn.sqrMagnitude < 1e-12f ? dir : nn.normalized;
                            var pos = q + nn * r;
                            if (doPuff)
                            {
                                float iu = Mathf.Max(inner[a1], 1e-4f), iv = Mathf.Max(inner[a2], 1e-4f);
                                float fu = Mathf.Clamp(q[a1] / iu, -1f, 1f), fv = Mathf.Clamp(q[a2] / iv, -1f, 1f);
                                float face = Mathf.Max(0f, Vector3.Dot(nn, dir)); face *= face;
                                float w = (1f - fu * fu) * (1f - fv * fv) * face;
                                pos += dir * puff * w;
                                var t1 = Vector3.zero; t1[a1] = 1f; var t2 = Vector3.zero; t2[a2] = 1f;
                                float du = -2f * fu / iu * (1f - fv * fv) * face * puff;
                                float dv = -2f * fv / iv * (1f - fu * fu) * face * puff;
                                nn = (nn - t1 * du - t2 * dv).normalized;
                            }
                            P[i, j] = center + pos; N[i, j] = nn;
                        }
                    Grid(P, N, sub);
                }
        }

        /// <summary>
        /// Тело вращения вокруг оси Y: профиль (x = радиус, y = высота) снизу вверх.
        /// Излом профиля больше 40° даёт жёсткое ребро (фаска столешницы, край абажура).
        /// </summary>
        public void Lathe(Vector3 baseCenter, IList<Vector2> profile, int seg, int sub, bool capBottom = false, bool capTop = false, float hardAngle = 40f, System.Func<float, float> radiusScale = null)
        {
            int n = profile.Count;
            if (n < 2) return;
            var segN = new Vector2[n - 1];
            for (int k = 0; k < n - 1; k++)
            {
                var t = profile[k + 1] - profile[k];
                segN[k] = new Vector2(t.y, -t.x).normalized;
            }
            float cosHard = Mathf.Cos(hardAngle * Mathf.Deg2Rad);
            for (int k = 0; k < n - 1; k++)
            {
                // нормали концов сегмента: сглаживаем с соседом, если излом небольшой
                Vector2 n0 = segN[k], n1 = segN[k];
                if (k > 0 && Vector2.Dot(segN[k - 1], segN[k]) > cosHard) n0 = (segN[k - 1] + segN[k]).normalized;
                if (k < n - 2 && Vector2.Dot(segN[k + 1], segN[k]) > cosHard) n1 = (segN[k + 1] + segN[k]).normalized;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = 2f * Mathf.PI * i / seg, a1 = 2f * Mathf.PI * (i + 1) / seg;
                    var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                    var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    float s0 = radiusScale != null ? radiusScale(a0) : 1f, s1 = radiusScale != null ? radiusScale(a1) : 1f;
                    Vector3 P(Vector3 d, Vector2 pr) => baseCenter + d * (pr.x * (d == d0 ? s0 : s1)) + Vector3.up * pr.y;
                    Vector3 Nn(Vector3 d, Vector2 nr) => (d * nr.x + Vector3.up * nr.y).normalized;
                    var p00 = P(d0, profile[k]); var p01 = P(d1, profile[k]);
                    var p10 = P(d0, profile[k + 1]); var p11 = P(d1, profile[k + 1]);
                    TriN(p00, p10, p11, Nn(d0, n0), Nn(d0, n1), Nn(d1, n1), sub);
                    TriN(p00, p11, p01, Nn(d0, n0), Nn(d1, n1), Nn(d1, n0), sub);
                }
            }
            if (capTop && profile[n - 1].x > 1e-5f) Disc(baseCenter + Vector3.up * profile[n - 1].y, profile[n - 1].x, seg, sub, true);
            if (capBottom && profile[0].x > 1e-5f) Disc(baseCenter + Vector3.up * profile[0].y, profile[0].x, seg, sub, false);
        }

        /// <summary>Плоский круг (крышка) с нормалью вверх или вниз.</summary>
        public void Disc(Vector3 c, float r, int seg, int sub, bool up)
        {
            var nrm = up ? Vector3.up : Vector3.down;
            for (int i = 0; i < seg; i++)
            {
                float a0 = 2f * Mathf.PI * i / seg, a1 = 2f * Mathf.PI * (i + 1) / seg;
                TriN(c, c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r, c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r, nrm, nrm, nrm, sub);
            }
        }

        /// <summary>Трубка по ломаной (параллельный перенос рамки): дуги, стебли, ручки, гнутые спинки.</summary>
        public void Tube(IList<Vector3> path, float radius, int sides, int sub, bool caps = true, float radiusEnd = -1f, float stretchU = 1f)
        {
            int n = path.Count;
            if (n < 2) return;
            if (radiusEnd < 0f) radiusEnd = radius;
            var T = new Vector3[n];
            for (int i = 0; i < n; i++)
                T[i] = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            var up = Mathf.Abs(Vector3.Dot(T[0], Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            var U = new Vector3[n];
            U[0] = Vector3.Cross(T[0], Vector3.Cross(up, T[0])).normalized;
            for (int i = 1; i < n; i++)
            {
                var u = U[i - 1] - T[i] * Vector3.Dot(U[i - 1], T[i]);
                U[i] = u.sqrMagnitude < 1e-10f ? U[i - 1] : u.normalized;
            }
            var ring = new Vector3[n, sides + 1]; var nr = new Vector3[n, sides + 1];
            for (int i = 0; i < n; i++)
            {
                var V = Vector3.Cross(T[i], U[i]);
                float r = Mathf.Lerp(radius, radiusEnd, (float)i / (n - 1));
                for (int k = 0; k <= sides; k++)
                {
                    float a = 2f * Mathf.PI * k / sides;
                    var d = U[i] * (Mathf.Cos(a) * stretchU) + V * Mathf.Sin(a);
                    ring[i, k] = path[i] + d * r;
                    nr[i, k] = (U[i] * (Mathf.Cos(a) / stretchU) + V * Mathf.Sin(a)).normalized;
                }
            }
            Grid(ring, nr, sub);
            if (caps)
            {
                for (int k = 0; k < sides; k++)
                {
                    TriN(path[0], ring[0, k], ring[0, k + 1], -T[0], -T[0], -T[0], sub);
                    TriN(path[n - 1], ring[n - 1, k], ring[n - 1, k + 1], T[n - 1], T[n - 1], T[n - 1], sub);
                }
            }
        }

        /// <summary>
        /// Лист с центральной жилкой: гладкая изогнутая пластина, края приподняты (fold),
        /// две стороны с правильными нормалями.
        /// </summary>
        public void LeafBlade(Vector3 root, Vector3 dir, float length, float width, float droop, float fold, int sub, int seg = 9, int across = 4, float twist = 0f)
        {
            dir.y = 0; dir.Normalize();
            var side = Vector3.Cross(Vector3.up, dir).normalized;
            int nu = seg + 1, nv = across * 2 + 1;
            var P = new Vector3[nu, nv];
            for (int i = 0; i < nu; i++)
            {
                float t = (float)i / seg;
                var c = root + dir * (length * t) + Vector3.up * (length * 0.55f * t - droop * t * t);
                float w = width * 0.5f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.75f))), 0.85f);
                var sd = Quaternion.AngleAxis(twist * t, dir) * side;
                for (int j = 0; j < nv; j++)
                {
                    float s = -1f + 2f * j / (nv - 1);
                    P[i, j] = c + sd * (s * w) + Vector3.up * (fold * Mathf.Abs(s) * w) - Vector3.up * (0.15f * w * s * s * t);
                }
            }
            var N = new Vector3[nu, nv];
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    var dt = P[Mathf.Min(i + 1, nu - 1), j] - P[Mathf.Max(i - 1, 0), j];
                    var ds = P[i, Mathf.Min(j + 1, nv - 1)] - P[i, Mathf.Max(j - 1, 0)];
                    var nn = Vector3.Cross(ds, dt);
                    if (nn.sqrMagnitude < 1e-14f) nn = Vector3.up;
                    nn.Normalize();
                    if (nn.y < 0f) nn = -nn;
                    N[i, j] = nn;
                }
            Grid(P, N, sub);
            // тыльная сторона
            var Pb = new Vector3[nu, nv]; var Nb = new Vector3[nu, nv];
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++) { Nb[i, j] = -N[i, j]; Pb[i, j] = P[i, j] - N[i, j] * 0.0012f; }
            Grid(Pb, Nb, sub);
        }

        // ------------------------------------------------------------ результат
        public Mesh ToMesh(string name)
        {
            int bad = 0;
            for (int i = 0; i < _v.Count; i++)
                if (float.IsNaN(_v[i].x + _v[i].y + _v[i].z) || float.IsNaN(_n[i].x + _n[i].y + _n[i].z)) { bad++; _v[i] = Vector3.zero; _n[i] = Vector3.up; }
            if (bad > 0) Debug.LogWarning($"[MeshBuilder] {name}: {bad} NaN vertices fixed");
            var mesh = new Mesh { name = name };
            if (_v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_v);
            mesh.SetNormals(_n);
            mesh.SetUVs(0, _uv);
            mesh.subMeshCount = _sub.Count;
            for (int i = 0; i < _sub.Count; i++) mesh.SetTriangles(_sub[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            mesh.Optimize();
            return mesh;
        }

        public int VertexCount => _v.Count;
        public int SubmeshCount => _sub.Count;
    }
}
