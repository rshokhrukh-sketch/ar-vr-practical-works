using System.Collections.Generic;
using ARPractice.Common;
using ARPractice.EditorTools;
using UnityEngine;

namespace TreasureHunt.EditorTools
{
    public class GameMats
    {
        public Material grass, grassDark, dirt, rock, foliage, foliageLight, trunk, water, flowerPink, flowerYellow,
            gold, starGold, crystal, crystalDark, robotWhite, robotTeal, robotDark, robotEye, crate, crateDark, chestWood, metal;
    }

    /// <summary>
    /// Процедурные low-poly модели игры (стиль: stylized cartoon, плоское затенение граней).
    /// Масштаб — «настольный»: остров ≈ 60 см в диаметре при масштабе мира 1.
    /// </summary>
    public static class TreasureModels
    {
        public const string MeshFolder = "Assets/TreasureHunt/Models/Meshes";
        public const float Top = 0.12f;          // высота поверхности острова (локально, от корня острова)
        public const float IslandLift = 0.07f;   // остров «парит» над плоскостью

        public static readonly Vector2[] Trees =
        {
            Polar(0.215f, 25f), Polar(0.22f, 145f), Polar(0.215f, 212f), Polar(0.21f, 328f)
        };
        public static readonly Vector2[] Crates = { Polar(0.13f, 70f), Polar(0.14f, 190f), Polar(0.12f, 325f) };
        public static readonly Vector2 Pond = Polar(0.16f, 110f);
        public static readonly Vector2 ChestPoint = new Vector2(0f, -0.13f);

        static Vector2 Polar(float r, float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad) * r, Mathf.Sin(deg * Mathf.Deg2Rad) * r);

        static float IslandR(float a) => 0.29f * (1f + 0.05f * Mathf.Sin(3 * a + 0.4f) + 0.035f * Mathf.Sin(7 * a + 1.3f));

        static Mesh Save(MeshBuilder mb, string name) => EditorKit.SaveMesh(mb.ToMesh(name), MeshFolder);

        // ------------------------------------------------------------ остров
        static List<Vector3> Curve(Vector3 a, Vector3 b, Vector3 c, int seg)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i <= seg; i++) { float t = (float)i / seg; pts.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c); }
            return pts;
        }

        public static GameObject Island(GameMats m)
        {
            var mb = new MeshBuilder { UvScale = 6f };
            // 0 grass, 1 grassDark, 2 dirt, 3 rock, 4 foliage, 5 foliageLight, 6 trunk, 7 water, 8 pink, 9 yellow
            float tip = -IslandLift + 0.012f;
            System.Func<float, float> shape = a => IslandR(a) / 0.29f;
            const int SEG = 72;
            const float R0 = 0.29f;
            // скала (снизу вверх), земля, кромка травы с подворотом, купол травы
            mb.Lathe(Vector3.zero, new[] { new Vector2(0, tip), new Vector2(R0 * 0.22f, tip + 0.016f), new Vector2(R0 * 0.48f, -0.002f), new Vector2(R0 * 0.7f, 0.028f), new Vector2(R0 * 0.86f, 0.054f) }, SEG, 3, false, false, 30f, shape);
            mb.Lathe(Vector3.zero, new[] { new Vector2(R0 * 0.86f, 0.054f), new Vector2(R0 * 0.92f, 0.072f), new Vector2(R0 * 0.95f, 0.088f) }, SEG, 2, false, false, 30f, shape);
            mb.Lathe(Vector3.zero, new[] { new Vector2(R0 * 0.95f, 0.088f), new Vector2(R0 * 0.99f, Top - 0.019f), new Vector2(R0 * 1.005f, Top - 0.01f), new Vector2(R0 * 1.0f, Top - 0.004f) }, SEG, 1, false, false, 70f, shape);
            mb.Lathe(Vector3.zero, new[] { new Vector2(R0 * 1.0f, Top - 0.004f), new Vector2(R0 * 0.975f, Top - 0.0008f), new Vector2(R0 * 0.9f, Top), new Vector2(R0 * 0.6f, Top + 0.0008f), new Vector2(R0 * 0.3f, Top + 0.0012f), new Vector2(0, Top + 0.0012f) }, SEG, 0, false, false, 70f, shape);
            var rnd = new System.Random(3);
            // каменные выступы на склоне (огранённые — характер stylized)
            for (int i = 0; i < 16; i++)
            {
                float a = (i * 22.5f + (float)rnd.NextDouble() * 10f) * Mathf.Deg2Rad;
                float k = 0.5f + (float)rnd.NextDouble() * 0.32f;
                float r = IslandR(a) * k;
                float y = Mathf.Lerp(-0.002f, 0.05f, (k - 0.5f) / 0.36f);
                float sz = 0.016f + (float)rnd.NextDouble() * 0.014f;
                mb.Sphere(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(sz, sz * 0.75f, sz), 6, 4, 3, false);
            }

            // деревья: ели (ярусы-конусы с опущенными краями) и лиственные (кроны из сфер)
            for (int i = 0; i < Trees.Length; i++)
            {
                var p = new Vector3(Trees[i].x, Top, Trees[i].y);
                mb.Lathe(p, new[] { new Vector2(0, 0), new Vector2(0.012f, 0), new Vector2(0.01f, 0.01f), new Vector2(0.007f, 0.06f), new Vector2(0, 0.06f) }, 10, 6);
                if (i % 2 == 0)
                {
                    float[] ys = { 0.03f, 0.062f, 0.092f }; float[] rs = { 0.052f, 0.042f, 0.03f }; float[] hs = { 0.06f, 0.052f, 0.048f };
                    for (int k = 0; k < 3; k++)
                        mb.Lathe(p + Vector3.up * ys[k], new[]
                        {
                            new Vector2(0, 0.004f), new Vector2(rs[k] * 0.8f, 0.002f), new Vector2(rs[k], -0.004f), new Vector2(rs[k] * 1.02f, 0.0f),
                            new Vector2(rs[k] * 0.55f, hs[k] * 0.45f), new Vector2(0.004f, hs[k] * 0.96f), new Vector2(0, hs[k])
                        }, 18, k == 2 ? 5 : 4, false, false, 55f);
                }
                else
                {
                    mb.Sphere(p + Vector3.up * 0.078f, new Vector3(0.046f, 0.043f, 0.046f), 18, 12, 4);
                    mb.Sphere(p + new Vector3(0.026f, 0.064f, 0.012f), new Vector3(0.03f, 0.028f, 0.03f), 14, 10, 5);
                    mb.Sphere(p + new Vector3(-0.022f, 0.07f, -0.016f), new Vector3(0.028f, 0.026f, 0.028f), 14, 10, 4);
                    mb.Sphere(p + new Vector3(0.006f, 0.108f, 0.004f), new Vector3(0.026f, 0.022f, 0.026f), 14, 10, 5);
                }
            }
            // пруд: вода, мягкий берег и камешки
            var pond = new Vector3(Pond.x, Top, Pond.y);
            mb.Disc(pond + Vector3.up * 0.0016f, 0.047f, 32, 7, true);
            mb.Torus(pond + Vector3.up * 0.0012f, 0.049f, 0.0035f, 32, 6, 2);
            for (int i = 0; i < 11; i++)
            {
                float a = (i * 32.7f) * Mathf.Deg2Rad;
                mb.Sphere(pond + new Vector3(Mathf.Cos(a) * 0.054f, 0.002f, Mathf.Sin(a) * 0.054f), new Vector3(0.009f, 0.006f, 0.008f) * (0.8f + 0.3f * (i % 3) / 2f), 6, 4, 3, false);
            }
            // камни по краю
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 61f + 15f) * Mathf.Deg2Rad;
                float r = IslandR(a) * 0.86f;
                var p = new Vector3(Mathf.Cos(a) * r, Top, Mathf.Sin(a) * r);
                mb.Sphere(p, new Vector3(0.02f, 0.014f, 0.017f) * (0.8f + 0.1f * (i % 3)), 7, 5, 3, false);
            }
            // цветы (стебель, 5 лепестков, серединка) и пучки травы (изогнутые травинки)
            for (int i = 0; i < 34; i++)
            {
                float a = (i * 137.5f) * Mathf.Deg2Rad;
                float r = 0.06f + (i % 11) * 0.018f;
                var p = new Vector3(Mathf.Cos(a) * r, Top, Mathf.Sin(a) * r);
                if (Vector2.Distance(new Vector2(p.x, p.z), Pond) < 0.072f) continue;
                if (Vector2.Distance(new Vector2(p.x, p.z), ChestPoint) < 0.05f) continue;
                if (i % 3 == 0)
                {
                    mb.Tube(new List<Vector3> { p, p + new Vector3(0.001f, 0.009f, 0), p + new Vector3(0, 0.016f, 0.001f) }, 0.0011f, 5, 1);
                    var c = p + Vector3.up * 0.017f;
                    int petal = i % 2 == 0 ? 8 : 9;
                    for (int k = 0; k < 5; k++)
                    {
                        float pa = k * 72f * Mathf.Deg2Rad + a;
                        mb.Sphere(c + new Vector3(Mathf.Cos(pa), 0, Mathf.Sin(pa)) * 0.0042f, new Vector3(0.0036f, 0.0014f, 0.0036f), 8, 5, petal);
                    }
                    mb.Sphere(c + Vector3.up * 0.0008f, Vector3.one * 0.0022f, 8, 5, petal == 8 ? 9 : 8);
                }
                else
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float ba = a + k * 1.7f;
                        var d = new Vector3(Mathf.Cos(ba), 0, Mathf.Sin(ba));
                        float h = 0.012f + (k % 2) * 0.006f;
                        mb.Tube(Curve(p + d * 0.002f, p + d * 0.003f + Vector3.up * h * 0.7f, p + d * 0.008f + Vector3.up * h, 4), 0.0017f, 4, k % 2 == 0 ? 1 : 0, false, 0.0002f);
                    }
                }
            }
            var mesh = Save(mb, "M_Island");
            var go = new GameObject("IslandMesh");
            EditorKit.MeshObject("Mesh", mesh, new[] { m.grass, m.grassDark, m.dirt, m.rock, m.foliage, m.foliageLight, m.trunk, m.water, m.flowerPink, m.flowerYellow }, go.transform, false);
            return go;
        }

        // ------------------------------------------------------------ робот
        public static GameObject Robot(GameMats m)
        {
            var root = new GameObject("TH_Robot");
            var mats = new[] { m.robotWhite, m.robotTeal, m.robotDark, m.robotEye, m.gold };

            var body = new MeshBuilder { UvScale = 10f };
            // корпус-«яйцо», панель на груди с кнопкой, рюкзак-аккумулятор, руки-манипуляторы, шея
            body.Lathe(Vector3.zero, new[]
            {
                new Vector2(0, 0.011f), new Vector2(0.014f, 0.012f), new Vector2(0.021f, 0.018f), new Vector2(0.0245f, 0.03f),
                new Vector2(0.0235f, 0.043f), new Vector2(0.018f, 0.052f), new Vector2(0.008f, 0.0555f), new Vector2(0, 0.056f)
            }, 32, 0);
            body.Push(new Vector3(0, 0.033f, 0.0226f), Quaternion.Euler(-4, 0, 0));
            body.Cushion(Vector3.zero, new Vector3(0.019f, 0.014f, 0.0036f), 0.0025f, 1, 0.0006f, 6);
            body.Sphere(new Vector3(0, 0.0003f, 0.0019f), new Vector3(0.0028f, 0.0028f, 0.0014f), 12, 8, 3);
            body.Pop();
            body.Push(new Vector3(0, 0.037f, -0.022f), Quaternion.identity);
            body.Cushion(Vector3.zero, new Vector3(0.026f, 0.024f, 0.012f), 0.004f, 4, 0.0012f, 6);
            body.Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                var sh = new Vector3(s * 0.0225f, 0.042f, 0.002f);
                body.Sphere(sh, Vector3.one * 0.0052f, 12, 8, 1);
                body.Tube(Curve(sh, sh + new Vector3(s * 0.008f, -0.008f, 0.002f), sh + new Vector3(s * 0.007f, -0.019f, 0.009f), 8), 0.0026f, 8, 2, false);
                body.Sphere(sh + new Vector3(s * 0.007f, -0.02f, 0.0095f), Vector3.one * 0.0042f, 12, 8, 1);
            }
            body.Lathe(new Vector3(0, 0.053f, 0), new[] { new Vector2(0, 0), new Vector2(0.008f, 0), new Vector2(0.0068f, 0.003f), new Vector2(0.0068f, 0.006f), new Vector2(0.0085f, 0.008f), new Vector2(0, 0.008f) }, 16, 2);
            var bodyGO = EditorKit.MeshObject("Body", Save(body, "M_RobotBody"), mats, root.transform);

            var head = new MeshBuilder { UvScale = 10f };
            head.Cushion(new Vector3(0, 0.014f, 0), new Vector3(0.048f, 0.034f, 0.04f), 0.012f, 0, 0.0015f, 10);
            head.Cushion(new Vector3(0, 0.0135f, 0.0185f), new Vector3(0.038f, 0.022f, 0.006f), 0.0065f, 2, 0.0008f, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                // глаза: светящиеся «капли» с бликом
                head.Sphere(new Vector3(s * 0.0085f, 0.0145f, 0.0218f), new Vector3(0.0045f, 0.0058f, 0.0022f), 14, 10, 3);
                head.Sphere(new Vector3(s * 0.0085f + 0.0016f, 0.0168f, 0.0236f), Vector3.one * 0.0011f, 8, 6, 0);
                head.Push(new Vector3(s * 0.024f, 0.014f, 0), Quaternion.Euler(0, 0, s * -90));
                head.Lathe(Vector3.zero, new[] { new Vector2(0, -0.001f), new Vector2(0.0085f, -0.001f), new Vector2(0.009f, 0.002f), new Vector2(0.0075f, 0.0052f), new Vector2(0, 0.0058f) }, 20, 1);
                head.Pop();
            }
            // улыбка
            var smile = new List<Vector3>();
            for (int i = 0; i <= 8; i++) { float t = Mathf.Lerp(-1f, 1f, i / 8f); smile.Add(new Vector3(t * 0.0055f, 0.0062f + t * t * 0.0022f, 0.0219f)); }
            head.Tube(smile, 0.0007f, 6, 3, true);
            var headGO = EditorKit.MeshObject("Head", Save(head, "M_RobotHead"), mats, bodyGO.transform);
            headGO.transform.localPosition = new Vector3(0, 0.058f, 0);

            var ant = new MeshBuilder();
            ant.Tube(Curve(Vector3.zero, new Vector3(0, 0.01f, 0), new Vector3(0.002f, 0.017f, -0.001f), 6), 0.0016f, 8, 2, true, 0.0012f);
            ant.Sphere(new Vector3(0.002f, 0.0195f, -0.001f), Vector3.one * 0.0052f, 14, 10, 4);
            var antGO = EditorKit.MeshObject("Antenna", Save(ant, "M_RobotAntenna"), mats, headGO.transform);
            antGO.transform.localPosition = new Vector3(0, 0.029f, -0.004f);

            var wheel = new MeshBuilder();
            wheel.Push(Vector3.zero, Quaternion.Euler(0, 0, -90));
            wheel.Torus(Vector3.zero, 0.0065f, 0.0029f, 24, 10, 2);                                   // шина
            wheel.Lathe(new Vector3(0, -0.0035f, 0), new[] { new Vector2(0, 0), new Vector2(0.0062f, 0), new Vector2(0.0062f, 0.007f), new Vector2(0, 0.007f) }, 20, 1);
            wheel.Lathe(new Vector3(0, 0.0035f, 0), new[] { new Vector2(0.0035f, 0), new Vector2(0.0028f, 0.0012f), new Vector2(0, 0.0014f) }, 16, 4);
            wheel.Pop();
            var wheelMesh = Save(wheel, "M_RobotWheel");
            var wl = EditorKit.MeshObject("WheelL", wheelMesh, mats, bodyGO.transform);
            wl.transform.localPosition = new Vector3(-0.019f, 0.0095f, 0);
            wl.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var wr = EditorKit.MeshObject("WheelR", wheelMesh, mats, bodyGO.transform);
            wr.transform.localPosition = new Vector3(0.019f, 0.0095f, 0);

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.045f, 0); col.radius = 0.028f; col.height = 0.09f;
            var pc = root.AddComponent<PlayerController>();
            pc.body = bodyGO.transform; pc.head = headGO.transform; pc.antenna = antGO.transform;
            pc.wheelL = wl.transform; pc.wheelR = wr.transform;
            return root;
        }

        // ------------------------------------------------------------ предметы
        public static GameObject Coin(GameMats m)
        {
            var mb = new MeshBuilder { UvScale = 20f };
            mb.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
            // монета: приподнятый гурт, утопленное поле, рифлёное ребро
            mb.Lathe(Vector3.zero, new[]
            {
                new Vector2(0, -0.0016f), new Vector2(0.0122f, -0.0016f), new Vector2(0.0134f, -0.0027f), new Vector2(0.0158f, -0.0026f),
                new Vector2(0.0166f, -0.0014f), new Vector2(0.0166f, 0.0014f), new Vector2(0.0158f, 0.0026f), new Vector2(0.0134f, 0.0027f),
                new Vector2(0.0122f, 0.0016f), new Vector2(0, 0.0016f)
            }, 48, 0, false, false, 50f);
            for (int i = 0; i < 36; i++)
            {
                float a = i * 10f * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                mb.Tube(new List<Vector3> { d * 0.0166f - Vector3.up * 0.0012f, d * 0.0166f + Vector3.up * 0.0012f }, 0.00045f, 4, 1, false);
            }
            mb.Pop();
            mb.Star(new Vector3(0, 0, -0.0019f), 0.0085f, 0.0037f, 0.0014f, 1);
            mb.Star(new Vector3(0, 0, 0.0019f), 0.0085f, 0.0037f, 0.0014f, 1);
            return ItemObject("TH_Coin", Save(mb, "M_Coin"), new[] { m.gold, m.starGold }, 0.024f);
        }

        public static GameObject CrystalItem(GameMats m)
        {
            var mb = new MeshBuilder { UvScale = 20f };
            mb.Crystal(new Vector3(0, -0.017f, 0), 0.0085f, 0.019f, 0.012f, 0.006f, 6, 0);
            mb.Push(new Vector3(0.008f, -0.017f, 0.002f), Quaternion.Euler(0, 0, -28));
            mb.Crystal(Vector3.zero, 0.005f, 0.01f, 0.007f, 0.003f, 6, 1);
            mb.Pop();
            mb.Push(new Vector3(-0.007f, -0.017f, -0.003f), Quaternion.Euler(18, 0, 24));
            mb.Crystal(Vector3.zero, 0.0045f, 0.008f, 0.006f, 0.003f, 6, 1);
            mb.Pop();
            mb.Sphere(new Vector3(0, -0.017f, 0), new Vector3(0.013f, 0.0045f, 0.012f), 7, 4, 2, false);
            return ItemObject("TH_Crystal", Save(mb, "M_Crystal"), new[] { m.crystal, m.crystalDark, m.rock }, 0.026f);
        }

        public static GameObject StarItem(GameMats m)
        {
            var mb = new MeshBuilder { UvScale = 20f };
            mb.Star(Vector3.zero, 0.021f, 0.0088f, 0.0065f, 0);
            return ItemObject("TH_Star", Save(mb, "M_Star"), new[] { m.starGold }, 0.027f);
        }

        /// <summary>
        /// Корень предмета стоит на земле (точка появления), визуал парит над ним; коллайдер — вокруг визуала.
        /// Визуал вращается/покачивается через SimpleMotion (добавляет TreasureBuilder).
        /// </summary>
        public const float ItemHover = 0.042f;

        static GameObject ItemObject(string name, Mesh mesh, Material[] mats, float colliderRadius)
        {
            var root = new GameObject(name);
            var vis = new GameObject("Visual");
            vis.transform.SetParent(root.transform, false);
            vis.transform.localPosition = new Vector3(0, ItemHover, 0);
            EditorKit.MeshObject("Mesh", mesh, mats, vis.transform, false);
            var sc = root.AddComponent<SphereCollider>();
            sc.center = new Vector3(0, ItemHover, 0);
            sc.radius = colliderRadius;
            return root;
        }

        /// <summary>Низкополигональное облако для фона меню.</summary>
        public static GameObject Cloud(Material white, int seed)
        {
            var rnd = new System.Random(seed);
            var mb = new MeshBuilder();
            int n = 4 + seed % 2;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * 0.065f;
                float mid = 1f - Mathf.Abs(i - (n - 1) / 2f) / n;
                float r = 0.045f + 0.035f * mid + (float)rnd.NextDouble() * 0.012f;
                mb.Sphere(new Vector3(x, r * 0.35f + (float)rnd.NextDouble() * 0.01f, (float)rnd.NextDouble() * 0.02f), new Vector3(r, r * 0.85f, r * 0.9f), 20, 14, 0);
            }
            mb.Sphere(new Vector3(0, 0.01f, 0), new Vector3(0.05f * n * 0.6f, 0.03f, 0.045f), 24, 12, 0);   // плоское основание
            var go = new GameObject("Cloud" + seed);
            EditorKit.MeshObject("Mesh", Save(mb, "M_Cloud" + seed), new[] { white }, go.transform, false);
            return go;
        }

        public static GameObject Crate(GameMats m)
        {
            var mb = new MeshBuilder { UvScale = 30f };
            float s = 0.036f, h = s / 2f, t = 0.0045f;
            // доски корпуса (с зазорами-фасками) и скруглённая рамка по 12 рёбрам
            for (int k = 0; k < 3; k++)
                mb.Cushion(new Vector3(0, h - s * 0.33f + k * s * 0.33f, 0), new Vector3(s - 0.003f, s * 0.32f, s - 0.003f), 0.0012f, 0, 0f, 3);
            for (int a = 0; a < 3; a++)
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                    {
                        var size = Vector3.one * t; size[a] = s;
                        var p = Vector3.zero;
                        p[(a + 1) % 3] = i * (h - t / 2);
                        p[(a + 2) % 3] = j * (h - t / 2);
                        mb.Cushion(p + Vector3.up * h, size, 0.0011f, 1, 0f, 3);
                    }
            for (int k = -1; k <= 1; k += 2)
            {
                mb.Push(new Vector3(0, h, k * (h + 0.0004f)), Quaternion.Euler(0, 0, 45));
                mb.Cushion(Vector3.zero, new Vector3(s * 1.2f, t, 0.0026f), 0.001f, 1, 0f, 3);
                mb.Pop();
            }
            var go = new GameObject("TH_Crate");
            EditorKit.MeshObject("Mesh", Save(mb, "M_Crate"), new[] { m.crate, m.crateDark }, go.transform);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, h, 0); bc.size = Vector3.one * s;
            return go;
        }

        public static GameObject Chest(GameMats m, Sprite glowSprite, Material sparkleMat)
        {
            var mats = new[] { m.chestWood, m.gold, m.starGold, m.crystal };
            var root = new GameObject("TH_Chest");

            var b = new MeshBuilder { UvScale = 25f };
            b.Cushion(new Vector3(0, 0.017f, 0), new Vector3(0.07f, 0.034f, 0.044f), 0.0025f, 0, 0f, 4);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new Vector3(s * 0.024f, 0.017f, 0), new Vector3(0.006f, 0.0355f, 0.0455f), 1, 0.001f);
            b.Box(new Vector3(0, 0.0025f, 0), new Vector3(0.072f, 0.005f, 0.046f), 1, 0.001f);
            b.Box(new Vector3(0, 0.026f, 0.0228f), new Vector3(0.012f, 0.014f, 0.003f), 1, 0.001f);
            // сокровища внутри (видны при открытии)
            for (int i = 0; i < 7; i++)
                b.Sphere(new Vector3(-0.024f + i * 0.008f, 0.0345f, ((i % 3) - 1) * 0.008f), new Vector3(0.006f, 0.003f, 0.006f), 8, 4, 2);
            b.Crystal(new Vector3(0.012f, 0.033f, 0.004f), 0.004f, 0.008f, 0.005f, 0.002f, 6, 3);
            EditorKit.MeshObject("Base", Save(b, "M_ChestBase"), mats, root.transform);

            var lidMb = new MeshBuilder { UvScale = 25f };
            lidMb.Push(new Vector3(-0.035f, 0, 0.022f), Quaternion.Euler(0, 0, -90));
            lidMb.Cylinder(Vector3.zero, 0.022f, 0.022f, 0.07f, 28, 0, true, true, true, 90f, 180f);
            lidMb.Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                lidMb.Push(new Vector3(s * 0.024f - 0.003f, 0, 0.022f), Quaternion.Euler(0, 0, -90));
                lidMb.Cylinder(Vector3.zero, 0.0232f, 0.0232f, 0.006f, 28, 1, true, true, true, 90f, 180f);
                lidMb.Pop();
            }
            lidMb.Box(new Vector3(0, 0.004f, 0.0445f), new Vector3(0.01f, 0.01f, 0.003f), 1, 0.001f);
            var lid = EditorKit.MeshObject("Lid", Save(lidMb, "M_ChestLid"), mats, root.transform);
            lid.transform.localPosition = new Vector3(0, 0.034f, -0.022f);

            var glow = EditorKit.FlatSprite("Glow", glowSprite, new Color(1f, 0.85f, 0.35f, 0.85f), 5, root.transform);
            glow.transform.localPosition = new Vector3(0, 0.045f, 0);
            glow.transform.localScale = Vector3.one * 0.02f;

            var ps = CreateSparkles(root.transform, sparkleMat, true);
            ps.transform.localPosition = new Vector3(0, 0.035f, 0);

            var cc = root.AddComponent<ChestController>();
            cc.lid = lid.transform; cc.glow = glow.transform; cc.sparkles = ps;
            return root;
        }

        /// <summary>Частицы-искры (эффект сбора предмета и свечения сундука).</summary>
        public static ParticleSystem CreateSparkles(Transform parent, Material mat, bool chest)
        {
            var go = new GameObject(chest ? "Sparkles" : "TH_CollectFX");
            if (parent != null) go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = chest ? 1.2f : 0.5f;
            main.loop = false;
            main.playOnAwake = !chest;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, chest ? 1.1f : 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(chest ? 0.05f : 0.08f, chest ? 0.16f : 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.016f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.93f, 0.55f), Color.white);
            main.gravityModifier = chest ? -0.02f : 0.08f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 60;
            if (!chest) main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission;
            em.rateOverTime = chest ? 25f : 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(chest ? 18 : 24)) });
            var shape = ps.shape;
            shape.shapeType = chest ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            shape.angle = 25f;
            shape.radius = chest ? 0.015f : 0.006f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1f, 0.85f, 0.3f), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.5f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingOrder = 10;
            return ps;
        }
    }
}
