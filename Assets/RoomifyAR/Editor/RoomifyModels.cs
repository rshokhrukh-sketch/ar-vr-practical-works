using System.Collections.Generic;
using ARPractice.Common;
using ARPractice.EditorTools;
using UnityEngine;

namespace Roomify.EditorTools
{
    /// <summary>Материалы интерьера (Scandinavian / MUJI-палитра).</summary>
    public class RoomMats
    {
        public Material oat, graphite, sage, terracottaFabric, linen, oak, walnut, black, white, ceramic, terracotta,
            leaf, leafLight, soil, shade, bulb, brass, book1, book2, book3, book4;
    }

    /// <summary>
    /// Процедурные 3D-модели каталога Roomify AR (v2, детализированные).
    /// Единицы — метры, pivot — центр основания, лицевая сторона смотрит в +Z.
    /// Мягкая мебель — «подушки» со скруглёнными рёбрами и выпуклыми гранями (MeshBuilder.Cushion),
    /// точёные детали — тела вращения (Lathe), гнутые элементы — трубки по кривой (Tube),
    /// листья — изогнутые пластины с жилкой (LeafBlade). Нормали гладкие, рёбра со скруглением.
    /// Каждая модель — один Mesh с несколькими submesh (по одному на материал).
    /// </summary>
    public static class RoomifyModels
    {
        const string MeshFolder = "Assets/RoomifyAR/Models/Meshes";

        static GameObject Finish(string name, MeshBuilder mb, Material[] mats)
        {
            var mesh = EditorKit.SaveMesh(mb.ToMesh("M_" + name), MeshFolder);
            var go = new GameObject(name);
            EditorKit.MeshObject("Model", mesh, mats, go.transform);
            EditorKit.AddCollider(go);
            Debug.Log($"[Models] {name}: {mesh.vertexCount} verts, {mesh.subMeshCount} materials");
            return go;
        }

        // ------------------------------------------------------------ общие детали
        /// <summary>Точёная ножка: сужение книзу, скруглённый торец, опционально — латунный наконечник.</summary>
        static void TurnedLeg(MeshBuilder mb, Vector3 pos, Quaternion rot, float h, float rBottom, float rTop, int sub, int capSub = -1)
        {
            mb.Push(pos, rot);
            float cap = capSub >= 0 ? Mathf.Min(0.03f, h * 0.18f) : 0f;
            if (capSub >= 0)
                mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(rBottom * 0.85f, 0), new Vector2(rBottom * 1.02f, 0.004f), new Vector2(rBottom * 1.02f, cap), new Vector2(0, cap) }, 16, capSub);
            var prof = new List<Vector2>
            {
                new Vector2(0, cap), new Vector2(rBottom * 0.9f, cap), new Vector2(rBottom, cap + 0.004f),
                new Vector2(Mathf.Lerp(rBottom, rTop, 0.55f), h * 0.6f), new Vector2(rTop, h - 0.004f), new Vector2(rTop * 0.9f, h), new Vector2(0, h)
            };
            mb.Lathe(Vector3.zero, prof, 16, sub);
            mb.Pop();
        }

        /// <summary>Поворот ножки «вниз» (локальная +Y → к полу) с наклоном наружу на deg градусов.</summary>
        static Quaternion Splay(Vector3 outward, float deg)
        {
            outward.y = 0;
            var down = Vector3.down;
            if (outward.sqrMagnitude > 1e-8f) down += outward.normalized * Mathf.Tan(deg * Mathf.Deg2Rad);
            return Quaternion.FromToRotation(Vector3.up, down.normalized);
        }

        static List<Vector3> Bezier(Vector3 a, Vector3 b, Vector3 c, int seg)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i <= seg; i++)
            {
                float t = (float)i / seg;
                pts.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c);
            }
            return pts;
        }

        /// <summary>Керамическая ваза/кашпо: стенка с толщиной, загнутый край и внутренняя поверхность.</summary>
        static void Vessel(MeshBuilder mb, Vector3 basePos, float rBase, float rBelly, float rNeck, float rLip, float h, float wall, int sub, int seg = 32)
        {
            var outer = new List<Vector2>
            {
                new Vector2(0, 0), new Vector2(rBase * 0.92f, 0), new Vector2(rBase, 0.006f),
                new Vector2(rBelly, h * 0.38f), new Vector2(Mathf.Lerp(rBelly, rNeck, 0.6f), h * 0.72f),
                new Vector2(rNeck, h * 0.88f), new Vector2(rLip, h - 0.004f), new Vector2(rLip - wall * 0.3f, h),
                new Vector2(rLip - wall, h - 0.003f), new Vector2(rNeck - wall, h * 0.88f),
                new Vector2(Mathf.Lerp(rBelly, rNeck, 0.6f) - wall, h * 0.72f), new Vector2(rBelly - wall, h * 0.38f),
                new Vector2(rBase - wall, wall + 0.004f), new Vector2(0, wall),
            };
            mb.Lathe(basePos, outer, seg, sub, false, false, 50f);
        }

        // ------------------------------------------------------------ 1. Диван
        public static GameObject Sofa(RoomMats m)
        {
            var mb = new MeshBuilder { UvScale = 3f };
            // 0 — ткань (овсяная), 1 — ножки (орех), 2 — акцентная подушка, 3 — светлая подушка
            mb.Cushion(new Vector3(0, 0.28f, 0.02f), new Vector3(1.88f, 0.2f, 0.86f), 0.035f, 0, 0f, 6);                // основание
            mb.Push(new Vector3(0, 0.54f, -0.335f), Quaternion.Euler(-4, 0, 0));
            mb.Cushion(Vector3.zero, new Vector3(1.86f, 0.52f, 0.18f), 0.06f, 0, 0.012f, 8);                            // спинка-рама
            mb.Pop();
            for (int s = -1; s <= 1; s += 2)
                mb.Cushion(new Vector3(s * 0.85f, 0.45f, 0.02f), new Vector3(0.2f, 0.5f, 0.88f), 0.095f, 0, 0.012f, 9); // подлокотники
            for (int i = 0; i < 3; i++)
            {
                float x = -0.5f + i * 0.5f;
                mb.Cushion(new Vector3(x, 0.455f, 0.1f), new Vector3(0.495f, 0.15f, 0.64f), 0.055f, 0, 0.026f, 9);      // подушки сиденья
                mb.Push(new Vector3(x, 0.68f, -0.215f), Quaternion.Euler(-13, 0, 0));
                mb.Cushion(Vector3.zero, new Vector3(0.49f, 0.42f, 0.17f), 0.075f, 0, 0.045f, 9);                         // подушки спинки
                mb.Pop();
            }
            mb.Push(new Vector3(0.5f, 0.66f, -0.05f), Quaternion.Euler(-16, -14, 7));
            mb.Cushion(Vector3.zero, new Vector3(0.4f, 0.38f, 0.1f), 0.05f, 2, 0.05f, 9, true);                         // декоративная подушка
            mb.Pop();
            mb.Push(new Vector3(-0.52f, 0.64f, -0.06f), Quaternion.Euler(-18, 18, -9));
            mb.Cushion(Vector3.zero, new Vector3(0.36f, 0.34f, 0.09f), 0.045f, 3, 0.045f, 9, true);
            mb.Pop();
            foreach (var p in new[] { new Vector3(-0.82f, 0.18f, 0.36f), new Vector3(0.82f, 0.18f, 0.36f), new Vector3(-0.82f, 0.18f, -0.3f), new Vector3(0.82f, 0.18f, -0.3f) })
            {
                // ножка наклонена наружу — от основания вниз
                var rot = Splay(new Vector3(p.x, 0, p.z), 8f);
                TurnedLeg(mb, p, rot, 0.18f, 0.026f, 0.016f, 1);
            }
            return Finish("Sofa", mb, new[] { m.oat, m.walnut, m.terracottaFabric, m.linen });
        }

        // ------------------------------------------------------------ 2. Кресло
        public static GameObject Armchair(RoomMats m)
        {
            var mb = new MeshBuilder { UvScale = 3f };
            mb.Cushion(new Vector3(0, 0.34f, 0.02f), new Vector3(0.72f, 0.13f, 0.72f), 0.035f, 0, 0f, 6);
            mb.Cushion(new Vector3(0, 0.455f, 0.07f), new Vector3(0.58f, 0.12f, 0.6f), 0.05f, 0, 0.028f, 9);
            mb.Push(new Vector3(0, 0.67f, -0.27f), Quaternion.Euler(-14, 0, 0));
            mb.Cushion(Vector3.zero, new Vector3(0.7f, 0.54f, 0.15f), 0.07f, 0, 0.035f, 9);
            mb.Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Cushion(new Vector3(s * 0.33f, 0.5f, 0.0f), new Vector3(0.1f, 0.22f, 0.68f), 0.045f, 0, 0.01f, 8);
                // деревянная накладка подлокотника
                mb.Cushion(new Vector3(s * 0.33f, 0.62f, 0.02f), new Vector3(0.09f, 0.022f, 0.6f), 0.009f, 1, 0f, 4);
            }
            mb.Push(new Vector3(0.0f, 0.73f, -0.22f), Quaternion.Euler(-14, 0, 0));
            mb.Cushion(Vector3.zero, new Vector3(0.36f, 0.24f, 0.08f), 0.04f, 2, 0.035f, 8, true);                       // поясничная подушка
            mb.Pop();
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + 90f * i;
                var dir = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0, Mathf.Cos(a * Mathf.Deg2Rad));
                var top = dir * 0.36f + Vector3.up * 0.28f;
                TurnedLeg(mb, top, Splay(dir, 10f), 0.285f, 0.024f, 0.015f, 1);
            }
            // царги под сиденьем
            mb.Cushion(new Vector3(0, 0.27f, 0.3f), new Vector3(0.6f, 0.03f, 0.025f), 0.008f, 1, 0f, 4);
            mb.Cushion(new Vector3(0, 0.27f, -0.27f), new Vector3(0.6f, 0.03f, 0.025f), 0.008f, 1, 0f, 4);
            return Finish("Armchair", mb, new[] { m.sage, m.oak, m.oat });
        }

        // ------------------------------------------------------------ 3. Журнальный столик
        public static GameObject CoffeeTable(RoomMats m)
        {
            var mb = new MeshBuilder { UvScale = 2f };
            // столешница с профилированной кромкой
            mb.Lathe(Vector3.zero, new[]
            {
                new Vector2(0, 0.385f), new Vector2(0.425f, 0.385f), new Vector2(0.44f, 0.39f), new Vector2(0.448f, 0.4f),
                new Vector2(0.45f, 0.41f), new Vector2(0.446f, 0.417f), new Vector2(0.438f, 0.42f), new Vector2(0, 0.42f)
            }, 64, 0);
            // нижняя полка
            mb.Lathe(Vector3.zero, new[]
            {
                new Vector2(0, 0.11f), new Vector2(0.34f, 0.11f), new Vector2(0.35f, 0.12f), new Vector2(0.34f, 0.13f), new Vector2(0, 0.13f)
            }, 56, 0);
            for (int i = 0; i < 3; i++)
            {
                float a = (90 + i * 120) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                TurnedLeg(mb, dir * 0.3f + Vector3.up * 0.385f, Splay(dir, 6f), 0.386f, 0.026f, 0.019f, 0);
            }
            // декор: керамическая чаша, стопка книг, свеча
            Vessel(mb, new Vector3(-0.16f, 0.42f, 0.06f), 0.045f, 0.11f, 0.12f, 0.12f, 0.07f, 0.006f, 1);
            mb.Cushion(new Vector3(0.15f, 0.435f, -0.05f), new Vector3(0.24f, 0.03f, 0.17f), 0.004f, 2, 0f, 3);
            mb.Push(new Vector3(0.16f, 0.465f, -0.05f), Quaternion.Euler(0, 12, 0));
            mb.Cushion(Vector3.zero, new Vector3(0.21f, 0.028f, 0.15f), 0.004f, 3, 0f, 3);
            mb.Pop();
            mb.Lathe(new Vector3(0.15f, 0.479f, -0.05f), new[] { new Vector2(0, 0), new Vector2(0.03f, 0), new Vector2(0.03f, 0.055f), new Vector2(0, 0.055f) }, 20, 1);
            return Finish("CoffeeTable", mb, new[] { m.oak, m.ceramic, m.book2, m.book3 });
        }

        // ------------------------------------------------------------ 4. Обеденный стол
        public static GameObject DiningTable(RoomMats m)
        {
            var mb = new MeshBuilder { UvScale = 1.5f };
            mb.Cushion(new Vector3(0, 0.735f, 0), new Vector3(1.6f, 0.04f, 0.9f), 0.012f, 0, 0f, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Box(new Vector3(0, 0.67f, s * 0.37f), new Vector3(1.36f, 0.08f, 0.024f), 0, 0.004f);
                mb.Box(new Vector3(s * 0.69f, 0.67f, 0), new Vector3(0.024f, 0.08f, 0.7f), 0, 0.004f);
            }
            foreach (var p in new[] { new Vector3(-0.71f, 0.715f, 0.35f), new Vector3(0.71f, 0.715f, 0.35f), new Vector3(-0.71f, 0.715f, -0.35f), new Vector3(0.71f, 0.715f, -0.35f) })
                TurnedLeg(mb, p, Splay(Vector3.zero, 0f), 0.715f, 0.034f, 0.022f, 0);
            // ваза с веткой эвкалипта в центре
            Vessel(mb, new Vector3(0, 0.755f, 0), 0.04f, 0.058f, 0.028f, 0.032f, 0.17f, 0.004f, 1);
            mb.Tube(Bezier(new Vector3(0, 0.78f, 0), new Vector3(0.02f, 0.95f, 0.0f), new Vector3(0.09f, 1.12f, 0.02f), 10), 0.0035f, 6, 2, true, 0.0018f);
            mb.Tube(Bezier(new Vector3(0, 0.8f, 0), new Vector3(-0.03f, 0.93f, 0.01f), new Vector3(-0.1f, 1.02f, -0.03f), 10), 0.003f, 6, 2, true, 0.0016f);
            var rnd = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {
                float t = 0.35f + 0.6f * (i / 16f);
                bool right = i % 2 == 0;
                var p = right
                    ? (1 - t) * (1 - t) * new Vector3(0, 0.78f, 0) + 2 * (1 - t) * t * new Vector3(0.02f, 0.95f, 0) + t * t * new Vector3(0.09f, 1.12f, 0.02f)
                    : (1 - t) * (1 - t) * new Vector3(0, 0.8f, 0) + 2 * (1 - t) * t * new Vector3(-0.03f, 0.93f, 0.01f) + t * t * new Vector3(-0.1f, 1.02f, -0.03f);
                var dir = Quaternion.Euler(0, i * 97f + (float)rnd.NextDouble() * 40f, 0) * Vector3.forward;
                mb.LeafBlade(p, dir, 0.045f, 0.035f, 0.02f, 0.12f, 2, 5, 2);
            }
            // сервировка: две тарелки
            foreach (var x in new[] { -0.45f, 0.45f })
                mb.Lathe(new Vector3(x, 0.755f, 0.22f), new[]
                {
                    new Vector2(0, 0), new Vector2(0.07f, 0), new Vector2(0.08f, 0.004f), new Vector2(0.125f, 0.016f), new Vector2(0.13f, 0.02f),
                    new Vector2(0.124f, 0.021f), new Vector2(0.078f, 0.008f), new Vector2(0, 0.007f)
                }, 40, 1, false, false, 50f);
            return Finish("DiningTable", mb, new[] { m.oak, m.ceramic, m.leaf });
        }

        // ------------------------------------------------------------ 5. Стул
        public static GameObject Chair(RoomMats m)
        {
            var mb = new MeshBuilder { UvScale = 2f };
            // сиденье: деревянная рама + мягкая вставка
            mb.Cushion(new Vector3(0, 0.45f, 0), new Vector3(0.46f, 0.032f, 0.44f), 0.012f, 0, 0f, 5);
            mb.Cushion(new Vector3(0, 0.485f, 0.015f), new Vector3(0.41f, 0.04f, 0.38f), 0.018f, 1, 0.012f, 8);
            // передние ножки
            foreach (var x in new[] { -0.19f, 0.19f })
                TurnedLeg(mb, new Vector3(x, 0.435f, 0.18f), Splay(new Vector3(x, 0, 1), 3f), 0.436f, 0.021f, 0.016f, 0);
            // задние ножки переходят в изогнутые стойки спинки
            foreach (var x in new[] { -0.19f, 0.19f })
                mb.Tube(Bezier(new Vector3(x, 0f, -0.21f), new Vector3(x, 0.45f, -0.17f), new Vector3(x * 0.937f, 0.86f, -0.19f), 14), 0.017f, 12, 0, true, 0.014f);
            // гнутая спинка: доска по дуге, вогнута к сидящему (трубка с вытянутым сечением)
            const float R = 0.355f, cz = 0.12f;
            var rail = new List<Vector3>();
            for (int i = 0; i <= 16; i++)
            {
                float a = Mathf.Lerp(-31f, 31f, i / 16f) * Mathf.Deg2Rad;
                rail.Add(new Vector3(Mathf.Sin(a) * R, 0.79f, cz - Mathf.Cos(a) * R));
            }
            mb.Tube(rail, 0.0095f, 16, 0, true, -1f, 5.2f);
            // вертикальные стойки спинки
            for (int i = -1; i <= 1; i++)
            {
                float a = i * 14f * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Sin(a) * R, 0, cz - Mathf.Cos(a) * R);
                mb.Tube(new List<Vector3> { p + Vector3.up * 0.5f, p + Vector3.up * 0.75f }, 0.0075f, 8, 0, false);
            }
            // царги-проножки
            mb.Tube(new List<Vector3> { new Vector3(-0.186f, 0.17f, 0.17f), new Vector3(0.186f, 0.17f, 0.17f) }, 0.009f, 8, 0);
            mb.Tube(new List<Vector3> { new Vector3(-0.19f, 0.15f, -0.19f), new Vector3(-0.19f, 0.15f, 0.17f) }, 0.009f, 8, 0);
            mb.Tube(new List<Vector3> { new Vector3(0.19f, 0.15f, -0.19f), new Vector3(0.19f, 0.15f, 0.17f) }, 0.009f, 8, 0);
            return Finish("Chair", mb, new[] { m.oak, m.graphite });
        }

        // ------------------------------------------------------------ 6. Кровать
        public static GameObject Bed(RoomMats m)
        {
            var mb = new MeshBuilder { UvScale = 2.5f };
            // 0 — дуб, 1 — лён, 2 — шалфей (одеяло), 3 — графит (изголовье), 4 — орех (ножки)
            mb.Cushion(new Vector3(0, 0.2f, 0.02f), new Vector3(1.66f, 0.2f, 2.1f), 0.02f, 0, 0f, 5);                     // каркас
            mb.Cushion(new Vector3(0, 0.4f, 0.03f), new Vector3(1.56f, 0.2f, 1.98f), 0.06f, 1, 0.012f, 9);               // матрас
            // одеяло: верх и свисающие края
            mb.Cushion(new Vector3(0, 0.525f, 0.375f), new Vector3(1.62f, 0.06f, 1.33f), 0.03f, 2, 0.018f, 9);
            for (int s = -1; s <= 1; s += 2)
                mb.Cushion(new Vector3(s * 0.8f, 0.4f, 0.375f), new Vector3(0.04f, 0.3f, 1.33f), 0.018f, 2, 0.006f, 6);
            mb.Cushion(new Vector3(0, 0.4f, 1.035f), new Vector3(1.64f, 0.3f, 0.04f), 0.018f, 2, 0.006f, 6);
            mb.Cushion(new Vector3(0, 0.565f, -0.3f), new Vector3(1.63f, 0.05f, 0.26f), 0.024f, 1, 0.012f, 8);           // отворот простыни
            // плед поперёк изножья
            mb.Cushion(new Vector3(0, 0.565f, 0.72f), new Vector3(1.66f, 0.035f, 0.42f), 0.016f, 3, 0.008f, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Push(new Vector3(s * 0.38f, 0.6f, -0.73f), Quaternion.Euler(-24, 0, 0));
                mb.Cushion(Vector3.zero, new Vector3(0.64f, 0.15f, 0.4f), 0.065f, 1, 0.045f, 10, true);                  // подушки
                mb.Pop();
            }
            mb.Push(new Vector3(0.0f, 0.64f, -0.55f), Quaternion.Euler(-30, 0, 0));
            mb.Cushion(Vector3.zero, new Vector3(0.48f, 0.12f, 0.3f), 0.05f, 2, 0.04f, 9, true);                        // декоративный валик
            mb.Pop();
            // изголовье: рама и стёганые вертикальные каналы
            mb.Cushion(new Vector3(0, 0.62f, -1.08f), new Vector3(1.66f, 1.0f, 0.08f), 0.03f, 0, 0f, 5);
            for (int i = -3; i <= 3; i++)
                mb.Cushion(new Vector3(i * 0.218f, 0.72f, -1.03f), new Vector3(0.21f, 0.74f, 0.05f), 0.024f, 3, 0.022f, 9);
            foreach (var p in new[] { new Vector3(-0.76f, 0.1f, 0.98f), new Vector3(0.76f, 0.1f, 0.98f), new Vector3(-0.76f, 0.1f, -0.98f), new Vector3(0.76f, 0.1f, -0.98f) })
                TurnedLeg(mb, p, Splay(Vector3.zero, 0f), 0.1f, 0.032f, 0.026f, 4);
            return Finish("Bed", mb, new[] { m.oak, m.linen, m.sage, m.graphite, m.walnut });
        }

        // ------------------------------------------------------------ 7. Шкаф
        public static GameObject Wardrobe(RoomMats m)
        {
            var mb = new MeshBuilder { UvScale = 1.5f };
            // 0 — белый лак, 1 — дуб, 2 — орех, 3 — латунь
            mb.Cushion(new Vector3(0, 0.05f, 0), new Vector3(0.94f, 0.1f, 0.52f), 0.01f, 2, 0f, 4);                      // цоколь
            mb.Box(new Vector3(0, 1.05f, 0), new Vector3(1.0f, 1.9f, 0.58f), 0, 0.006f);                     // корпус
            mb.Cushion(new Vector3(0, 2.015f, 0), new Vector3(1.03f, 0.03f, 0.61f), 0.008f, 1, 0f, 4);                  // крышка (дуб)
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 0.2465f;
                mb.Box(new Vector3(x, 1.05f, 0.298f), new Vector3(0.487f, 1.86f, 0.022f), 0, 0.004f);      // двери
                // фрезерованные филёнки
                mb.Box(new Vector3(x, 1.5f, 0.311f), new Vector3(0.38f, 0.78f, 0.006f), 0, 0.0025f);
                mb.Box(new Vector3(x, 0.6f, 0.311f), new Vector3(0.38f, 0.78f, 0.006f), 0, 0.0025f);
                // вертикальная латунная ручка на держателях
                float hx = s * 0.035f;
                mb.Tube(new List<Vector3> { new Vector3(hx, 0.9f, 0.345f), new Vector3(hx, 1.3f, 0.345f) }, 0.0085f, 12, 3);
                foreach (var y in new[] { 0.93f, 1.27f })
                    mb.Tube(new List<Vector3> { new Vector3(hx, y, 0.31f), new Vector3(hx, y, 0.345f) }, 0.005f, 8, 3);
            }
            return Finish("Wardrobe", mb, new[] { m.white, m.oak, m.walnut, m.brass });
        }

        // ------------------------------------------------------------ 8. Книжный шкаф
        public static GameObject Bookshelf(RoomMats m)
        {
            var mb = new MeshBuilder { UvScale = 2f };
            var rnd = new System.Random(42);
            float W = 0.9f, D = 0.32f, H = 1.8f;
            for (int s = -1; s <= 1; s += 2) mb.Cushion(new Vector3(s * (W / 2 - 0.0125f), H / 2, 0), new Vector3(0.025f, H, D), 0.004f, 0, 0f, 4);
            float[] shelves = { 0.03f, 0.43f, 0.83f, 1.23f, 1.62f, 1.7875f };
            foreach (var y in shelves) mb.Cushion(new Vector3(0, y, 0), new Vector3(W - 0.05f, 0.025f, D), 0.004f, 0, 0f, 4);
            mb.Box(new Vector3(0, H / 2, -D / 2 + 0.006f), new Vector3(W - 0.05f, H - 0.02f, 0.01f), 1);
            int[] bookSubs = { 2, 3, 4, 5 };
            for (int k = 0; k < 4; k++)
            {
                float y = shelves[k] + 0.0125f;
                float x = -W / 2 + 0.05f;
                float limit = k % 2 == 0 ? 0.1f : 0.13f;    // справа — наклонная книга и декор
                while (x < limit)
                {
                    float bw = 0.022f + (float)rnd.NextDouble() * 0.03f;
                    float bh = 0.2f + (float)rnd.NextDouble() * 0.12f;
                    float bd = 0.19f + (float)rnd.NextDouble() * 0.05f;
                    int sub = bookSubs[rnd.Next(4)];
                    // корешок скруглён, обрез страниц — светлый блок чуть утоплен
                    mb.Cushion(new Vector3(x + bw / 2, y + bh / 2, 0.02f), new Vector3(bw, bh, bd), Mathf.Min(0.006f, bw * 0.3f), sub, 0f, 3);
                    x += bw + 0.002f;
                }
                mb.Push(new Vector3(x + 0.004f, y, 0.02f), Quaternion.Euler(0, 0, -22));
                mb.Cushion(new Vector3(0.012f, 0.12f, 0), new Vector3(0.025f, 0.24f, 0.2f), 0.005f, bookSubs[k], 0f, 3);
                mb.Pop();
                if (k % 2 == 0)
                {
                    // кашпо с суккулентом
                    Vessel(mb, new Vector3(0.345f, y, 0.02f), 0.04f, 0.055f, 0.05f, 0.052f, 0.09f, 0.004f, 6, 24);
                    for (int i = 0; i < 7; i++)
                        mb.LeafBlade(new Vector3(0.345f, y + 0.08f, 0.02f), Quaternion.Euler(0, i * 51f + k * 20, 0) * Vector3.forward, 0.09f, 0.045f, 0.06f, 0.15f, 7, 6, 2);
                }
                else
                {
                    Vessel(mb, new Vector3(0.345f, y, 0.02f), 0.03f, 0.05f, 0.016f, 0.02f, 0.16f, 0.003f, 8, 24);
                }
            }
            return Finish("Bookshelf", mb, new[] { m.oak, m.white, m.book1, m.book2, m.book3, m.book4, m.terracotta, m.leaf, m.ceramic });
        }

        // ------------------------------------------------------------ 9. Торшер
        public static GameObject FloorLamp(RoomMats m)
        {
            var mb = new MeshBuilder { UvScale = 2f };
            // 0 — чёрный металл, 1 — латунь, 2 — абажур, 3 — лампа (свечение)
            mb.Lathe(Vector3.zero, new[]
            {
                new Vector2(0, 0), new Vector2(0.155f, 0), new Vector2(0.16f, 0.006f), new Vector2(0.155f, 0.016f),
                new Vector2(0.11f, 0.028f), new Vector2(0.04f, 0.036f), new Vector2(0, 0.037f)
            }, 48, 0);
            mb.Lathe(new Vector3(0, 0.035f, 0), new[] { new Vector2(0, 0), new Vector2(0.024f, 0), new Vector2(0.02f, 0.03f), new Vector2(0, 0.03f) }, 20, 1);
            mb.Tube(new List<Vector3> { new Vector3(0, 0.06f, 0), new Vector3(0, 0.7f, 0), new Vector3(0, 1.32f, 0) }, 0.011f, 14, 0);
            mb.Lathe(new Vector3(0, 0.68f, 0), new[] { new Vector2(0, 0), new Vector2(0.017f, 0), new Vector2(0.018f, 0.02f), new Vector2(0.017f, 0.04f), new Vector2(0, 0.04f) }, 20, 1); // муфта
            mb.Lathe(new Vector3(0, 1.3f, 0), new[] { new Vector2(0, 0), new Vector2(0.022f, 0), new Vector2(0.022f, 0.06f), new Vector2(0.012f, 0.07f), new Vector2(0, 0.07f) }, 20, 1); // патрон
            mb.Sphere(new Vector3(0, 1.41f, 0), Vector3.one * 0.045f, 20, 14, 3);
            // абажур: внешняя и внутренняя поверхности, подвёрнутые кромки
            mb.Lathe(new Vector3(0, 1.27f, 0), new[]
            {
                new Vector2(0.226f, 0.0f), new Vector2(0.232f, 0.004f), new Vector2(0.232f, 0.012f), new Vector2(0.15f, 0.33f),
                new Vector2(0.152f, 0.338f), new Vector2(0.146f, 0.342f), new Vector2(0.143f, 0.334f), new Vector2(0.222f, 0.012f), new Vector2(0.226f, 0.0f)
            }, 64, 2, false, false, 50f);
            mb.Torus(new Vector3(0, 1.274f, 0), 0.229f, 0.0035f, 64, 6, 1);
            mb.Torus(new Vector3(0, 1.608f, 0), 0.149f, 0.0035f, 48, 6, 1);
            for (int i = 0; i < 4; i++)                                            // спицы-держатели абажура
            {
                float a = i * Mathf.PI / 2f;
                mb.Tube(new List<Vector3> { new Vector3(0, 1.36f, 0), new Vector3(Mathf.Cos(a) * 0.145f, 1.6f, Mathf.Sin(a) * 0.145f) }, 0.0022f, 6, 1);
            }
            // шнур с выключателем
            mb.Tube(Bezier(new Vector3(0.012f, 0.05f, -0.01f), new Vector3(0.05f, 0.0f, -0.1f), new Vector3(0.12f, 0.004f, -0.24f), 12), 0.003f, 6, 0);
            return Finish("FloorLamp", mb, new[] { m.black, m.brass, m.shade, m.bulb });
        }

        // ------------------------------------------------------------ 10. Комнатное растение
        public static GameObject IndoorPlant(RoomMats m)
        {
            var mb = new MeshBuilder { UvScale = 3f };
            // кашпо с валиком по краю и внутренней стенкой; грунт с камешками
            mb.Lathe(Vector3.zero, new[]
            {
                new Vector2(0, 0), new Vector2(0.115f, 0), new Vector2(0.122f, 0.008f), new Vector2(0.15f, 0.2f),
                new Vector2(0.162f, 0.28f), new Vector2(0.172f, 0.29f), new Vector2(0.172f, 0.305f), new Vector2(0.164f, 0.312f),
                new Vector2(0.152f, 0.306f), new Vector2(0.15f, 0.26f), new Vector2(0, 0.26f)
            }, 48, 0, false, false, 50f);
            mb.Disc(new Vector3(0, 0.272f, 0), 0.151f, 48, 1, true);
            var rnd = new System.Random(7);
            for (int i = 0; i < 8; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 0.04f + (float)rnd.NextDouble() * 0.09f;
                mb.Sphere(new Vector3(Mathf.Cos(a) * r, 0.273f, Mathf.Sin(a) * r), new Vector3(0.011f, 0.006f, 0.009f), 10, 6, 1);
            }
            // стебли-дуги и широкие листья (монстера/филодендрон)
            for (int i = 0; i < 13; i++)
            {
                float yaw = i * 137.5f;
                var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                float h = 0.16f + (float)rnd.NextDouble() * 0.3f;
                float out_ = 0.08f + (float)rnd.NextDouble() * 0.14f;
                var a = new Vector3(0, 0.27f, 0) + dir * 0.02f;
                var c = a + dir * out_ + Vector3.up * h;
                var b = a + dir * (out_ * 0.2f) + Vector3.up * (h * 0.85f);
                mb.Tube(Bezier(a, b, c, 10), 0.0055f, 6, 2, true, 0.0035f);
                float len = 0.2f + (float)rnd.NextDouble() * 0.12f;
                mb.LeafBlade(c, dir, len, len * 0.8f, len * 0.55f, 0.18f, i % 3 == 0 ? 3 : 2, 10, 4, (i % 2 == 0 ? 14f : -14f));
            }
            return Finish("IndoorPlant", mb, new[] { m.ceramic, m.soil, m.leaf, m.leafLight });
        }
    }
}
