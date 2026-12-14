using System.Collections.Generic;
using ARPractice.Common;
using ARPractice.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TreasureHunt.EditorTools
{
    /// <summary>
    /// Генератор практической работы №2 «AR Treasure Hunt»: материалы, low-poly модели
    /// (робот, монета, кристалл, звезда, остров, ящик, сундук), префабы, тема UI,
    /// сцены TH_Menu и TH_Game, сборка APK.
    /// </summary>
    public static class TreasureBuilder
    {
        const string Root = "Assets/TreasureHunt";
        public const string MenuScene = Root + "/Scenes/TH_Menu.unity";
        public const string GameScene = Root + "/Scenes/TH_Game.unity";
        public static readonly string[] Scenes = { MenuScene, GameScene };

        static readonly Color Sky = Hex("7FD3EE"), Teal = Hex("0B7A6E");

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        struct Prefabs
        {
            public GameObject world, coin, crystal, star, fx;
        }

        [MenuItem("AR Practice/3. Сгенерировать AR Treasure Hunt")]
        public static void Generate()
        {
            EditorKit.ImportCommonUI();
            var mats = CreateMaterials();
            var p = CreatePrefabs(mats);
            var theme = CreateTheme();
            BuildMenuScene(theme, p, mats);
            BuildGameScene(theme, p);
            AssetDatabase.SaveAssets();
            Debug.Log("[TreasureHunt] generated");
        }

        [MenuItem("AR Practice/5. Собрать APK AR Treasure Hunt")]
        public static bool BuildAPK()
        {
            return ProjectSetup.BuildApp("AR Treasure Hunt", "com.arpractice.artreasurehunt", Scenes, $"{Root}/treasure_icon.png", "AR_TREASURE_HUNT.apk");
        }

        // ------------------------------------------------------------ материалы
        static GameMats CreateMaterials()
        {
            string f = $"{Root}/Materials";
            var grassTex = EditorKit.ImportTexture("Assets/Common/Textures/tex_grass.png");
            var rockTex = EditorKit.ImportTexture("Assets/Common/Textures/tex_rock.png");
            var woodTex = EditorKit.ImportTexture("Assets/Common/Textures/tex_wood.png");
            var grassN = EditorKit.ImportNormal("Assets/Common/Textures/tex_grass_n.png");
            var rockN = EditorKit.ImportNormal("Assets/Common/Textures/tex_rock_n.png");
            var woodN = EditorKit.ImportNormal("Assets/Common/Textures/tex_wood_n.png");
            var gm = new GameMats
            {
                grass = EditorKit.Mat(f, "Grass", Hex("7CCB4E"), 0.12f, 0, grassTex),
                grassDark = EditorKit.Mat(f, "Grass_Dark", Hex("4FA03C"), 0.12f, 0, grassTex),
                dirt = EditorKit.Mat(f, "Dirt", Hex("B0723F"), 0.08f, 0, rockTex),
                rock = EditorKit.Mat(f, "Rock", Hex("8E93A3"), 0.15f, 0, rockTex),
                foliage = EditorKit.Mat(f, "Foliage", Hex("2FA660"), 0.2f),
                foliageLight = EditorKit.Mat(f, "Foliage_Light", Hex("8AD86A"), 0.2f),
                trunk = EditorKit.Mat(f, "Trunk", Hex("7A4E2D"), 0.1f, 0, woodTex),
                water = EditorKit.Mat(f, "Water", Hex("35C7E6"), 0.9f, 0, null, Hex("0A3F4F")),
                flowerPink = EditorKit.Mat(f, "Flower_Pink", Hex("FF7AA8"), 0.3f),
                flowerYellow = EditorKit.Mat(f, "Flower_Yellow", Hex("FFD54A"), 0.3f),
                gold = EditorKit.Mat(f, "Gold", Hex("F6B62E"), 0.72f, 0.65f, null, Hex("4A3206")),
                starGold = EditorKit.Mat(f, "Star_Gold", Hex("FFD84D"), 0.6f, 0.3f, null, Hex("8A6A10")),
                crystal = EditorKit.Mat(f, "Crystal", Hex("3FE3D2"), 0.9f, 0.1f, null, Hex("0E6F6A")),
                crystalDark = EditorKit.Mat(f, "Crystal_Dark", Hex("1E9FC0"), 0.9f, 0.1f, null, Hex("0A4A60")),
                robotWhite = EditorKit.Mat(f, "Robot_White", Hex("F3F6F8"), 0.55f),
                robotTeal = EditorKit.Mat(f, "Robot_Teal", Hex("14B8A6"), 0.5f),
                robotDark = EditorKit.Mat(f, "Robot_Dark", Hex("24313A"), 0.7f),
                robotEye = EditorKit.Mat(f, "Robot_Eye", Hex("8DF8FF"), 0.5f, 0, null, Hex("57E8FF")),
                crate = EditorKit.Mat(f, "Crate", Hex("D0924F"), 0.15f, 0, woodTex),
                crateDark = EditorKit.Mat(f, "Crate_Dark", Hex("8E5B2E"), 0.15f, 0, woodTex),
                chestWood = EditorKit.Mat(f, "Chest_Wood", Hex("A0582A"), 0.25f, 0, woodTex),
                metal = EditorKit.Mat(f, "Metal", Hex("C7CED6"), 0.6f, 0.5f),
            };
            EditorKit.WithNormal(gm.grass, grassN, 0.5f);
            EditorKit.WithNormal(gm.grassDark, grassN, 0.5f);
            EditorKit.WithNormal(gm.dirt, rockN, 0.7f);
            EditorKit.WithNormal(gm.rock, rockN, 0.9f);
            foreach (var w in new[] { gm.trunk, gm.crate, gm.crateDark, gm.chestWood }) EditorKit.WithNormal(w, woodN, 0.8f);
            return gm;
        }

        // ------------------------------------------------------------ префабы
        static Prefabs CreatePrefabs(GameMats m)
        {
            string f = $"{Root}/Prefabs";
            var glow = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Common/UI/glow.png");
            var ring = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Common/UI/select_ring.png");
            var shadow = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Common/UI/blob_shadow.png");
            var sparkleTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Common/UI/sparkle.png");
            var sparkleMat = EditorKit.ShaderMat($"{Root}/Materials", "Sparkle", "Legacy Shaders/Particles/Additive", sparkleTex);

            var p = new Prefabs();
            var fx = TreasureModels.CreateSparkles(null, sparkleMat, false);
            p.fx = EditorKit.SavePrefab(fx.gameObject, f);

            p.coin = SaveItem(TreasureModels.Coin(m), CollectibleType.Coin, p.fx, ring, shadow, f, spin: 160f, bob: 0.004f);
            p.crystal = SaveItem(TreasureModels.CrystalItem(m), CollectibleType.Crystal, p.fx, ring, shadow, f, spin: 45f, bob: 0.005f, pulse: 0.05f);
            p.star = SaveItem(TreasureModels.StarItem(m), CollectibleType.Star, p.fx, ring, shadow, f, spin: 90f, bob: 0.008f, tilt: 10f);

            p.world = BuildWorld(m, glow, shadow, sparkleMat, f);
            return p;
        }

        static Prefabs LoadPrefabs()
        {
            string f = $"{Root}/Prefabs";
            GameObject L(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{f}/{n}.prefab");
            return new Prefabs { world = L("TH_World"), coin = L("TH_Coin"), crystal = L("TH_Crystal"), star = L("TH_Star"), fx = L("TH_CollectFX") };
        }

        static GameObject SaveItem(GameObject go, CollectibleType type, GameObject fx, Sprite ring, Sprite shadow, string folder,
            float spin, float bob, float pulse = 0f, float tilt = 0f)
        {
            var vis = go.transform.Find("Visual");
            var motion = vis.gameObject.AddComponent<SimpleMotion>();
            motion.spinSpeed = spin; motion.bobAmplitude = bob; motion.bobFrequency = 0.9f;
            motion.pulseAmplitude = pulse; motion.pulseFrequency = 1.4f; motion.tiltAmplitude = tilt;

            var sh = EditorKit.FlatSprite("Shadow", shadow, new Color(0, 0, 0, 0.35f), 1, go.transform);
            sh.transform.localPosition = new Vector3(0, 0.0015f, 0);
            sh.transform.localScale = Vector3.one * 0.035f;

            var marker = EditorKit.FlatSprite("TargetMarker", ring, new Color(1f, 0.92f, 0.45f, 1f), 3, go.transform);
            marker.transform.localPosition = new Vector3(0, 0.002f, 0);
            marker.transform.localScale = Vector3.one * 0.06f;

            var item = go.AddComponent<CollectibleItem>();
            item.type = type; item.visual = vis; item.collectFxPrefab = fx;
            item.targetMarker = marker.GetComponent<SpriteRenderer>();
            return EditorKit.SavePrefab(go, folder);
        }

        /// <summary>Префаб игрового мира: парящий остров, робот, ящики-препятствия, точки появления, сундук.</summary>
        static GameObject BuildWorld(GameMats m, Sprite glow, Sprite shadow, Material sparkleMat, string folder)
        {
            float top = TreasureModels.Top;
            var root = new GameObject("TH_World");
            var world = root.AddComponent<IslandWorld>();

            var groundShadow = EditorKit.FlatSprite("GroundShadow", shadow, new Color(0, 0, 0, 0.4f), 0, root.transform);
            groundShadow.transform.localPosition = new Vector3(0, 0.002f, 0);
            groundShadow.transform.localScale = Vector3.one * 0.55f;

            var island = new GameObject("Island").transform;
            island.SetParent(root.transform, false);
            island.localPosition = new Vector3(0, TreasureModels.IslandLift, 0);
            var bob = island.gameObject.AddComponent<SimpleMotion>();
            bob.bobAmplitude = 0.006f; bob.bobFrequency = 0.3f; bob.randomPhase = false;

            var meshGO = TreasureModels.Island(m);
            meshGO.transform.SetParent(island, false);
            var col = meshGO.AddComponent<MeshCollider>();
            col.sharedMesh = meshGO.GetComponentInChildren<MeshFilter>().sharedMesh;

            // ящики-препятствия
            var obstacles = new List<Vector3>();
            var crates = new GameObject("Crates").transform;
            crates.SetParent(island, false);
            for (int i = 0; i < TreasureModels.Crates.Length; i++)
            {
                var c = TreasureModels.Crate(m);
                var pos = TreasureModels.Crates[i];
                c.transform.SetParent(crates, false);
                c.transform.localPosition = new Vector3(pos.x, top, pos.y);
                c.transform.localRotation = Quaternion.Euler(0, 20 + i * 37, 0);
                obstacles.Add(new Vector3(pos.x, 0.034f, pos.y));
            }
            foreach (var t in TreasureModels.Trees) obstacles.Add(new Vector3(t.x, 0.036f, t.y));
            obstacles.Add(new Vector3(TreasureModels.Pond.x, 0.058f, TreasureModels.Pond.y));

            // точки появления сокровищ: спираль по поверхности, вне препятствий и центра
            var spawns = new GameObject("SpawnPoints").transform;
            spawns.SetParent(island, false);
            var accepted = new List<Vector2>();
            for (int k = 0; k < 200 && accepted.Count < 13; k++)
            {
                float r = 0.235f * Mathf.Sqrt((k + 0.5f) / 200f);
                float a = k * 137.508f * Mathf.Deg2Rad;
                var p = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                if (r < 0.07f) continue;
                if (Near(p, TreasureModels.Trees, 0.065f) || Near(p, TreasureModels.Crates, 0.055f)) continue;
                if (Vector2.Distance(p, TreasureModels.Pond) < 0.075f || Vector2.Distance(p, TreasureModels.ChestPoint) < 0.06f) continue;
                if (Near(p, accepted, 0.07f)) continue;
                accepted.Add(p);
                var sp = new GameObject("Spawn" + accepted.Count).transform;
                sp.SetParent(spawns, false);
                sp.localPosition = new Vector3(p.x, top, p.y);
            }
            if (accepted.Count < 13) Debug.LogWarning($"[TreasureHunt] only {accepted.Count} spawn points");

            var items = new GameObject("Items").transform;
            items.SetParent(island, false);

            // робот
            var robot = TreasureModels.Robot(m);
            robot.transform.SetParent(island, false);
            robot.transform.localPosition = new Vector3(0, top, 0.01f);
            robot.transform.localRotation = Quaternion.identity;   // ARGamePlacement поворачивает мир осью +Z к камере
            var player = robot.GetComponent<PlayerController>();
            player.islandRadius = 0.235f;
            player.obstacles = obstacles;
            var rsh = EditorKit.FlatSprite("Shadow", shadow, new Color(0, 0, 0, 0.35f), 1, robot.transform);
            rsh.transform.localPosition = new Vector3(0, 0.0015f, 0);
            rsh.transform.localScale = Vector3.one * 0.06f;

            // сундук (скрыт до победы)
            var chestPoint = new GameObject("ChestPoint").transform;
            chestPoint.SetParent(island, false);
            chestPoint.localPosition = new Vector3(TreasureModels.ChestPoint.x, top, TreasureModels.ChestPoint.y);
            var chest = TreasureModels.Chest(m, glow, sparkleMat);
            chest.transform.SetParent(island, false);
            chest.transform.localPosition = chestPoint.localPosition;

            world.island = island; world.spawnPoints = spawns; world.itemsParent = items;
            world.player = player; world.chest = chest.GetComponent<ChestController>(); world.chestPoint = chestPoint;
            world.islandRadius = 0.235f; world.topHeight = top;
            return EditorKit.SavePrefab(root, folder);
        }

        static bool Near(Vector2 p, IList<Vector2> list, float d)
        {
            foreach (var q in list) if (Vector2.Distance(p, q) < d) return true;
            return false;
        }

        static UITheme CreateTheme()
        {
            var t = EditorKit.CreateTheme($"{Root}/Data/TreasureTheme.asset");
            t.regular = EditorKit.LoadFont("Assets/Common/Fonts/Nunito-Bold.ttf");
            t.semibold = EditorKit.LoadFont("Assets/Common/Fonts/Nunito-ExtraBold.ttf");
            t.bold = EditorKit.LoadFont("Assets/Common/Fonts/Nunito-Black.ttf");
            t.background = Teal; t.surface = Color.white; t.surfaceAlt = Hex("E8F7F4");
            t.text = Hex("17323A"); t.textMuted = Hex("4F6870"); t.primary = Hex("F6B62E"); t.onPrimary = Hex("5A3A00");
            t.accent = Hex("14B8A6"); t.danger = Hex("E2513B"); t.overlay = new Color(0.02f, 0.12f, 0.14f, 0.55f);
            var logo = EditorKit.ImportSprite($"{Root}/treasure_icon.png", default, 100, true);
            if (logo != null && !t.icons.Contains(logo)) t.icons.Add(logo);
            EditorUtility.SetDirty(t);
            return t;
        }

        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{name}.wav");

        static AudioManager CreateAudio()
        {
            var go = new GameObject("Audio");
            var am = go.AddComponent<AudioManager>();
            am.sfxSource = go.AddComponent<AudioSource>();
            am.sfxSource.playOnAwake = false; am.sfxSource.spatialBlend = 0;
            am.musicSource = go.AddComponent<AudioSource>();
            am.musicSource.playOnAwake = false; am.musicSource.loop = true; am.musicSource.spatialBlend = 0;
            am.coin = Clip("sfx_coin"); am.crystal = Clip("sfx_crystal"); am.bonus = Clip("sfx_bonus");
            am.chest = Clip("sfx_chest"); am.win = Clip("sfx_win"); am.lose = Clip("sfx_lose");
            am.tap = Clip("sfx_tap"); am.step = Clip("sfx_step"); am.music = Clip("music_loop");
            return am;
        }

        // ------------------------------------------------------------ сцена меню
        static void BuildMenuScene(UITheme theme, Prefabs p, GameMats m)
        {
            EditorKit.EnsureFolder($"{Root}/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene выгружает неиспользуемые ассеты — берём тему и префабы заново по путям
            theme = AssetDatabase.LoadAssetAtPath<UITheme>($"{Root}/Data/TreasureTheme.asset");
            p = LoadPrefabs();
            EditorKit.Ambient(Hex("CFEFFF"), Hex("9ED7C8"), Hex("5C7C58"));
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Sky;
            RenderSettings.fogStartDistance = 2.5f; RenderSettings.fogEndDistance = 7f;

            var camGO = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Sky;
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.02f;
            camGO.AddComponent<AudioListener>();
            var orbit = camGO.AddComponent<PreviewOrbit>();
            orbit.target = new Vector3(0, 0.16f, 0);
            orbit.distance = 1.55f; orbit.height = 0.55f; orbit.speed = 7f; orbit.yaw = 0f; orbit.sway = 0f;
            orbit.lookOffset = new Vector3(0, -0.05f, 0);

            var sun = EditorKit.CreateSun(new Vector3(50, -40, 0), 1.15f, true, Hex("FFF4DE"));
            sun.shadowStrength = 0.55f;

            // живой остров с роботом и сокровищами за интерфейсом
            var world = (GameObject)PrefabUtility.InstantiatePrefab(p.world);
            var iw = world.GetComponent<IslandWorld>();
            var demo = new[] { p.star, p.crystal, p.coin, p.coin, p.crystal, p.star, p.coin };
            int n = 0;
            foreach (Transform sp in iw.spawnPoints)
            {
                if (n >= demo.Length) break;
                var it = (GameObject)PrefabUtility.InstantiatePrefab(demo[n++]);
                it.transform.SetParent(iw.itemsParent, false);
                it.transform.localPosition = sp.localPosition;
                it.GetComponent<Collider>().enabled = false;
            }

            var cloudMat = EditorKit.Mat($"{Root}/Materials", "Cloud", Color.white, 0.05f, 0, null, Hex("6E8C96"));
            for (int i = 0; i < 5; i++)
            {
                var cloud = TreasureModels.Cloud(cloudMat, i);
                float a = i * 72f * Mathf.Deg2Rad;
                cloud.transform.position = new Vector3(Mathf.Cos(a) * 1.6f, 0.45f + (i % 3) * 0.18f, Mathf.Sin(a) * 1.6f);
                cloud.transform.localScale = Vector3.one * (1.2f + (i % 2) * 0.5f);
                var cm = cloud.AddComponent<SimpleMotion>();
                cm.bobAmplitude = 0.02f; cm.bobFrequency = 0.15f;
            }

            CreateAudio();

            var canvas = EditorKit.CreateCanvas("UI");
            var full = UIKit.Rect("Fullscreen", canvas.transform); UIKit.Stretch(full);
            var menuGO = new GameObject("THMenu");
            var menu = menuGO.AddComponent<THMenuController>();
            menu.theme = theme;
            menu.Build(full);
            menu.fader = EditorKit.CreateFader(Teal);
            EditorKit.CreateEventSystem();

            EditorSceneManager.SaveScene(scene, MenuScene);
        }

        // ------------------------------------------------------------ AR-сцена игры
        static void BuildGameScene(UITheme theme, Prefabs p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene выгружает неиспользуемые ассеты — берём тему и префабы заново по путям
            theme = AssetDatabase.LoadAssetAtPath<UITheme>($"{Root}/Data/TreasureTheme.asset");
            p = LoadPrefabs();
            EditorKit.Ambient(Hex("E6F4FA"), Hex("BFD8CF"), Hex("6E7F66"));
            string f = $"{Root}/Prefabs";

            var dots = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Common/UI/plane_dots_teal.png");
            var planePrefab = EditorKit.CreatePlanePrefab(f, "TH_ARPlane", dots, new Color(0.2f, 0.95f, 0.85f, 0.85f), 10f);
            var rig = EditorKit.CreateARRig(planePrefab);
            var planeCtl = rig.origin.gameObject.AddComponent<ARPlaneController>();
            planeCtl.planeManager = rig.planes;
            var sun = EditorKit.CreateSun(new Vector3(55, -35, 0), 1.1f, true, Hex("FFF6E6"));
            sun.shadowStrength = 0.5f;

            var systems = new GameObject("Systems");
            var startup = systems.AddComponent<ARStartupController>(); startup.session = rig.session;
            var gestures = systems.AddComponent<GestureInput>();
            var state = systems.AddComponent<GameStateController>();
            var score = systems.AddComponent<ScoreManager>();
            var timer = systems.AddComponent<GameTimer>();

            var reticleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Common/UI/reticle.png");
            var reticleGO = new GameObject("Reticle");
            var reticle = reticleGO.AddComponent<ARReticle>();
            reticle.raycastManager = rig.raycasts; reticle.arCamera = rig.camera;
            var rv = EditorKit.FlatSprite("Visual", reticleSprite, new Color(1f, 0.93f, 0.55f, 0.95f), 4, reticleGO.transform);
            rv.transform.localScale = Vector3.one * 0.3f;
            rv.AddComponent<SimpleMotion>().pulseAmplitude = 0.07f;
            reticle.visual = rv.transform;

            var collectibles = systems.AddComponent<CollectibleManager>();
            collectibles.coinPrefab = p.coin.GetComponent<CollectibleItem>();
            collectibles.crystalPrefab = p.crystal.GetComponent<CollectibleItem>();
            collectibles.starPrefab = p.star.GetComponent<CollectibleItem>();

            var placement = systems.AddComponent<ARGamePlacement>();
            placement.raycastManager = rig.raycasts; placement.reticle = reticle; placement.planes = planeCtl;
            placement.arCamera = rig.camera; placement.gestures = gestures;
            placement.worldPrefab = p.world.GetComponent<IslandWorld>();

            var controller = systems.AddComponent<ARGameController>();
            controller.gestures = gestures; controller.arCamera = rig.camera; controller.state = state;

            CreateAudio();

            var gm = systems.AddComponent<GameManager>();
            gm.state = state; gm.startup = startup; gm.planes = planeCtl; gm.placement = placement;
            gm.gameController = controller; gm.score = score; gm.timer = timer; gm.collectibles = collectibles;

            var canvas = EditorKit.CreateCanvas("HUD");
            var full = UIKit.Rect("Fullscreen", canvas.transform); UIKit.Stretch(full);
            var safe = UIKit.Rect("Safe", full); UIKit.Stretch(safe); safe.gameObject.AddComponent<SafeAreaFitter>();
            var ui = systems.AddComponent<GameUIManager>();
            ui.theme = theme; ui.game = gm; ui.startup = startup; ui.planes = planeCtl;
            ui.score = score; ui.timer = timer; ui.arCamera = rig.camera;
            ui.Build(safe, full);
            gm.ui = ui;
            gm.fader = EditorKit.CreateFader(Teal);
            EditorKit.CreateEventSystem();

            EditorSceneManager.SaveScene(scene, GameScene);
        }
    }
}
