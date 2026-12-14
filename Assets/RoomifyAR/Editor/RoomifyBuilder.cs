using System.Collections.Generic;
using System.IO;
using ARPractice.Common;
using ARPractice.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Roomify.EditorTools
{
    /// <summary>
    /// Генератор практической работы №1 «Roomify AR»: материалы, 10 моделей, префабы,
    /// миниатюры каталога, данные каталога, тема UI, сцены RA_Menu и RA_AR, сборка APK.
    /// </summary>
    public static class RoomifyBuilder
    {
        const string Root = "Assets/RoomifyAR";
        public const string MenuScene = Root + "/Scenes/RA_Menu.unity";
        public const string ARScene = Root + "/Scenes/RA_AR.unity";
        public static readonly string[] Scenes = { MenuScene, ARScene };

        // палитра
        static readonly Color WarmWhite = Hex("F4EFE6"), Surface = Hex("FFFDF9"), Beige = Hex("EAE2D5"),
            Graphite = Hex("2B2B2E"), Muted = Hex("6B665F"), Wood = Hex("A8794F"), Danger = Hex("B84A35");

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        [MenuItem("AR Practice/2. Сгенерировать Roomify AR")]
        public static void Generate()
        {
            EditorKit.ImportCommonUI();
            var mats = CreateMaterials();
            var items = CreateModelsAndCatalog(mats);
            var catalog = AssetDatabase.LoadAssetAtPath<ARCatalogData>($"{Root}/Data/Catalog.asset");
            var theme = CreateTheme();
            BuildMenuScene(theme, catalog, mats);
            BuildARScene(theme, catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("[Roomify] generated: " + items.Count + " catalog items");
        }

        [MenuItem("AR Practice/4. Собрать APK Roomify AR")]
        public static bool BuildAPK()
        {
            return ProjectSetup.BuildApp("Roomify AR", "com.arpractice.roomifyar", Scenes, $"{Root}/roomify_icon.png", "ROOMIFY_AR.apk");
        }

        // ------------------------------------------------------------ материалы
        static RoomMats CreateMaterials()
        {
            string f = $"{Root}/Materials";
            var wood = EditorKit.ImportTexture("Assets/Common/Textures/tex_wood.png");
            var fabric = EditorKit.ImportTexture("Assets/Common/Textures/tex_fabric.png");
            var woodN = EditorKit.ImportNormal("Assets/Common/Textures/tex_wood_n.png");
            var fabricN = EditorKit.ImportNormal("Assets/Common/Textures/tex_fabric_n.png");
            var mats = new RoomMats
            {
                oat = EditorKit.Mat(f, "Fabric_Oat", Hex("D8CEBF"), 0.08f, 0, fabric),
                graphite = EditorKit.Mat(f, "Fabric_Graphite", Hex("4A4A4F"), 0.08f, 0, fabric),
                sage = EditorKit.Mat(f, "Fabric_Sage", Hex("98A38C"), 0.08f, 0, fabric),
                terracottaFabric = EditorKit.Mat(f, "Fabric_Rust", Hex("C07A57"), 0.08f, 0, fabric),
                linen = EditorKit.Mat(f, "Linen_White", Hex("F1ECE3"), 0.1f, 0, fabric),
                oak = EditorKit.Mat(f, "Wood_Oak", Hex("C9A06F"), 0.32f, 0, wood),
                walnut = EditorKit.Mat(f, "Wood_Walnut", Hex("7A573F"), 0.35f, 0, wood),
                black = EditorKit.Mat(f, "Metal_Black", Hex("2A2A2C"), 0.55f, 0.3f),
                white = EditorKit.Mat(f, "Lacquer_White", Hex("F2EEE8"), 0.45f),
                ceramic = EditorKit.Mat(f, "Ceramic", Hex("E9E3D8"), 0.6f),
                terracotta = EditorKit.Mat(f, "Terracotta", Hex("B86A45"), 0.2f),
                leaf = EditorKit.Mat(f, "Leaf_Dark", Hex("4E6E45"), 0.35f),
                leafLight = EditorKit.Mat(f, "Leaf_Light", Hex("78985F"), 0.35f),
                soil = EditorKit.Mat(f, "Soil", Hex("4A3A2E"), 0.05f),
                shade = EditorKit.Mat(f, "Lamp_Shade", Hex("F2E7CF"), 0.15f, 0, fabric, Hex("5E4A26")),
                bulb = EditorKit.Mat(f, "Lamp_Bulb", Hex("FFF3D6"), 0.2f, 0, null, Hex("FFE2A8") * 1.3f),
                brass = EditorKit.Mat(f, "Brass", Hex("B8955A"), 0.55f, 0.25f),
                book1 = EditorKit.Mat(f, "Book_Rust", Hex("8C5E4A"), 0.25f),
                book2 = EditorKit.Mat(f, "Book_Slate", Hex("5C6B73"), 0.25f),
                book3 = EditorKit.Mat(f, "Book_Sand", Hex("CDBB9F"), 0.25f),
                book4 = EditorKit.Mat(f, "Book_Forest", Hex("3F5045"), 0.25f),
            };
            // рельеф: переплетение ткани и волокна дерева видны при боковом свете
            foreach (var fm in new[] { mats.oat, mats.graphite, mats.sage, mats.terracottaFabric, mats.linen })
            {
                fm.mainTextureScale = Vector2.one * 2.2f;
                EditorKit.WithNormal(fm, fabricN, 0.9f);
            }
            EditorKit.WithNormal(mats.shade, fabricN, 0.5f);
            EditorKit.WithNormal(mats.oak, woodN, 0.55f);
            EditorKit.WithNormal(mats.walnut, woodN, 0.6f);
            return mats;
        }

        // ------------------------------------------------------------ модели + каталог
        struct Spec
        {
            public string id, ru, en; public FurnitureCategory cat; public Vector3 dims; public System.Func<RoomMats, GameObject> build;
        }

        static List<ARObjectData> CreateModelsAndCatalog(RoomMats m)
        {
            var specs = new[]
            {
                new Spec { id = "sofa", ru = "Диван", en = "Sofa", cat = FurnitureCategory.Furniture, dims = new Vector3(192, 90, 80), build = RoomifyModels.Sofa },
                new Spec { id = "armchair", ru = "Кресло", en = "Armchair", cat = FurnitureCategory.Furniture, dims = new Vector3(76, 78, 82), build = RoomifyModels.Armchair },
                new Spec { id = "coffee_table", ru = "Журнальный столик", en = "Coffee Table", cat = FurnitureCategory.Furniture, dims = new Vector3(90, 90, 42), build = RoomifyModels.CoffeeTable },
                new Spec { id = "dining_table", ru = "Обеденный стол", en = "Dining Table", cat = FurnitureCategory.Furniture, dims = new Vector3(160, 90, 75), build = RoomifyModels.DiningTable },
                new Spec { id = "chair", ru = "Стул", en = "Chair", cat = FurnitureCategory.Furniture, dims = new Vector3(46, 46, 90), build = RoomifyModels.Chair },
                new Spec { id = "bed", ru = "Кровать", en = "Bed", cat = FurnitureCategory.Furniture, dims = new Vector3(166, 212, 112), build = RoomifyModels.Bed },
                new Spec { id = "wardrobe", ru = "Шкаф", en = "Wardrobe", cat = FurnitureCategory.Furniture, dims = new Vector3(102, 60, 203), build = RoomifyModels.Wardrobe },
                new Spec { id = "bookshelf", ru = "Книжный шкаф", en = "Bookshelf", cat = FurnitureCategory.Furniture, dims = new Vector3(90, 32, 180), build = RoomifyModels.Bookshelf },
                new Spec { id = "floor_lamp", ru = "Торшер", en = "Floor Lamp", cat = FurnitureCategory.Decor, dims = new Vector3(46, 46, 161), build = RoomifyModels.FloorLamp },
                new Spec { id = "plant", ru = "Комнатное растение", en = "Indoor Plant", cat = FurnitureCategory.Decor, dims = new Vector3(70, 70, 85), build = RoomifyModels.IndoorPlant },
            };

            EditorKit.EnsureFolder($"{Root}/Data");
            EditorKit.EnsureFolder($"{Root}/Thumbnails");
            var catalog = AssetDatabase.LoadAssetAtPath<ARCatalogData>($"{Root}/Data/Catalog.asset");
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<ARCatalogData>(); AssetDatabase.CreateAsset(catalog, $"{Root}/Data/Catalog.asset"); }
            catalog.items.Clear();

            foreach (var s in specs)
            {
                var go = s.build(m);
                go.name = "RA_" + s.en.Replace(" ", "");
                var prefab = EditorKit.SavePrefab(go, $"{Root}/Prefabs");

                string thumbPath = $"{Root}/Thumbnails/thumb_{s.id}.png";
                if (!File.Exists(thumbPath)) { File.WriteAllBytes(thumbPath, new Texture2D(4, 4).EncodeToPNG()); AssetDatabase.ImportAsset(thumbPath); }
                var sprite = EditorKit.ImportSprite(thumbPath, default, 100, true);

                string dataPath = $"{Root}/Data/{s.id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<ARObjectData>(dataPath);
                if (data == null) { data = ScriptableObject.CreateInstance<ARObjectData>(); AssetDatabase.CreateAsset(data, dataPath); }
                data.id = s.id; data.displayName = s.ru; data.englishName = s.en; data.category = s.cat;
                data.prefab = prefab; data.thumbnail = sprite; data.dimensionsCm = s.dims;
                data.minScale = 0.5f; data.maxScale = 2f;
                EditorUtility.SetDirty(data);
                catalog.items.Add(data);
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            RenderThumbnails(catalog);
            return catalog.items;
        }

        /// <summary>
        /// Миниатюры рендерятся отдельным проходом: префабы берутся заново с диска,
        /// иначе в только что сохранённом префабе меш может быть ещё не связан и кадр выходит пустым.
        /// </summary>
        static void RenderThumbnails(ARCatalogData catalog)
        {
            AssetDatabase.Refresh();
            EditorUtility.UnloadUnusedAssetsImmediate();
            foreach (var data in catalog.items)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(data.prefab));
                string thumbPath = $"{Root}/Thumbnails/thumb_{data.id}.png";
                EditorKit.RenderThumbnail(prefab, thumbPath, 512, new Vector3(0.75f, 0.55f, 1.25f));
                AssetDatabase.ImportAsset(thumbPath, ImportAssetOptions.ForceUpdate);
            }
        }

        static UITheme CreateTheme()
        {
            var t = EditorKit.CreateTheme($"{Root}/Data/RoomifyTheme.asset");
            t.regular = EditorKit.LoadFont("Assets/Common/Fonts/Manrope-Regular.ttf");
            t.semibold = EditorKit.LoadFont("Assets/Common/Fonts/Manrope-SemiBold.ttf");
            t.bold = EditorKit.LoadFont("Assets/Common/Fonts/Manrope-Bold.ttf");
            t.background = WarmWhite; t.surface = Surface; t.surfaceAlt = Beige;
            t.text = Graphite; t.textMuted = Muted; t.primary = Graphite; t.onPrimary = Color.white;
            t.accent = Wood; t.danger = Danger; t.overlay = new Color(0.1f, 0.09f, 0.08f, 0.45f);
            var logo = EditorKit.ImportSprite($"{Root}/roomify_icon.png", default, 100, true);
            if (logo != null && !t.icons.Contains(logo)) t.icons.Add(logo);
            EditorUtility.SetDirty(t);
            return t;
        }

        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{name}.wav");

        // ------------------------------------------------------------ сцена меню
        static void BuildMenuScene(UITheme theme, ARCatalogData catalog, RoomMats m)
        {
            EditorKit.EnsureFolder($"{Root}/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene выгружает неиспользуемые ассеты — берём тему и каталог заново по путям
            theme = AssetDatabase.LoadAssetAtPath<UITheme>($"{Root}/Data/RoomifyTheme.asset");
            catalog = AssetDatabase.LoadAssetAtPath<ARCatalogData>($"{Root}/Data/Catalog.asset");
            EditorKit.Ambient(Hex("F6F1EA"), Hex("D9D1C4"), Hex("9C9285"));

            // 3D-превью интерьера (живая сцена за интерфейсом главного экрана)
            var camGO = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WarmWhite;
            cam.fieldOfView = 30f;
            camGO.AddComponent<AudioListener>();
            var orbit = camGO.AddComponent<PreviewOrbit>();
            orbit.target = new Vector3(0, 0.25f, 0);
            orbit.distance = 6.2f; orbit.height = 2.4f; orbit.speed = 4f; orbit.yaw = 25f; orbit.lookOffset = new Vector3(0, -0.95f, 0);

            var sun = EditorKit.CreateSun(new Vector3(48, -35, 0), 1.05f, true, Hex("FFF6EA"));
            sun.shadowStrength = 0.45f;
            var room = new GameObject("InteriorPreview");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "Rug"; floor.transform.SetParent(room.transform);
            floor.transform.localScale = new Vector3(4.2f, 0.005f, 4.2f);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.GetComponent<MeshRenderer>().sharedMaterial = EditorKit.Mat($"{Root}/Materials", "Rug", Hex("E6DED1"), 0.05f, 0, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Common/Textures/tex_fabric.png"));
            void Put(string id, Vector3 pos, float yaw)
            {
                var item = catalog.Find(id);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(item.prefab);
                go.transform.SetParent(room.transform);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            }
            Put("sofa", new Vector3(0, 0, -0.9f), 0);
            Put("coffee_table", new Vector3(0.05f, 0, 0.25f), 0);
            Put("armchair", new Vector3(1.45f, 0, 0.35f), -70);
            Put("floor_lamp", new Vector3(-1.35f, 0, -1.0f), 0);
            Put("plant", new Vector3(1.35f, 0, -1.05f), 0);

            // UI
            var canvas = EditorKit.CreateCanvas("UI");
            var full = UIKit.Rect("Fullscreen", canvas.transform); UIKit.Stretch(full);
            var menuGO = new GameObject("RoomifyMenu");
            var menu = menuGO.AddComponent<RoomifyMenuController>();
            menu.theme = theme; menu.catalog = catalog;
            menu.Build(full);
            menu.fader = EditorKit.CreateFader(WarmWhite);
            EditorKit.CreateEventSystem();

            EditorSceneManager.SaveScene(scene, MenuScene);
        }

        // ------------------------------------------------------------ AR-сцена
        static void BuildARScene(UITheme theme, ARCatalogData catalog)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene выгружает неиспользуемые ассеты — берём тему и каталог заново по путям
            theme = AssetDatabase.LoadAssetAtPath<UITheme>($"{Root}/Data/RoomifyTheme.asset");
            catalog = AssetDatabase.LoadAssetAtPath<ARCatalogData>($"{Root}/Data/Catalog.asset");
            EditorKit.Ambient(Hex("EEF0F2"), Hex("D6D0C6"), Hex("8F877C"));
            string f = $"{Root}/Prefabs";

            var dots = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Common/UI/plane_dots_light.png");
            var planePrefab = EditorKit.CreatePlanePrefab(f, "RA_ARPlane", dots, new Color(1, 1, 1, 0.75f), 12f);
            var rig = EditorKit.CreateARRig(planePrefab);
            var planeCtl = rig.origin.gameObject.AddComponent<ARPlaneController>();
            planeCtl.planeManager = rig.planes;
            EditorKit.CreateSun(new Vector3(55, -30, 0), 1.0f, false, Hex("FFF8EE"));

            // вспомогательные префабы: кольцо выбора, тень, прицел
            var ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Common/UI/select_ring.png");
            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Common/UI/blob_shadow.png");
            var reticleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Common/UI/reticle.png");
            var ringPrefab = EditorKit.SavePrefab(EditorKit.FlatSprite("RA_SelectionRing", ringSprite, new Color(1f, 1f, 1f, 0.95f), 3), f);
            var shadowPrefab = EditorKit.SavePrefab(EditorKit.FlatSprite("RA_BlobShadow", shadowSprite, new Color(0, 0, 0, 0.55f), 2), f);
            var ghostMat = EditorKit.FadeMat($"{Root}/Materials", "Ghost", new Color(0.96f, 0.95f, 0.93f, 0.42f), 0.4f);

            var systems = new GameObject("Systems");
            var startup = systems.AddComponent<ARStartupController>(); startup.session = rig.session;
            var gestures = systems.AddComponent<GestureInput>();
            var audio = systems.AddComponent<AudioSource>(); audio.playOnAwake = false; audio.spatialBlend = 0;

            var reticleGO = new GameObject("Reticle");
            var reticle = reticleGO.AddComponent<ARReticle>();
            reticle.raycastManager = rig.raycasts; reticle.arCamera = rig.camera;
            var rv = EditorKit.FlatSprite("Visual", reticleSprite, new Color(1, 1, 1, 0.9f), 4, reticleGO.transform);
            rv.transform.localScale = Vector3.one * 0.22f;
            rv.AddComponent<SimpleMotion>().pulseAmplitude = 0.06f;
            reticle.visual = rv.transform;

            var placement = systems.AddComponent<ARPlacementManager>();
            placement.raycastManager = rig.raycasts; placement.reticle = reticle; placement.arCamera = rig.camera;
            placement.catalog = catalog; placement.ghostMaterial = ghostMat;
            placement.selectionRingPrefab = ringPrefab; placement.shadowPrefab = shadowPrefab;
            placement.sfx = audio; placement.placeClip = Clip("sfx_place"); placement.removeClip = Clip("sfx_remove");

            var selector = systems.AddComponent<ARObjectSelector>();
            selector.gestures = gestures; selector.placement = placement; selector.arCamera = rig.camera;
            selector.sfx = audio; selector.selectClip = Clip("sfx_select");

            var manip = systems.AddComponent<ARObjectManipulator>();
            manip.gestures = gestures; manip.selector = selector; manip.raycastManager = rig.raycasts;

            // UI
            var canvas = EditorKit.CreateCanvas("HUD");
            var full = UIKit.Rect("Fullscreen", canvas.transform); UIKit.Stretch(full);
            var safe = UIKit.Rect("Safe", full); UIKit.Stretch(safe); safe.gameObject.AddComponent<SafeAreaFitter>();

            var catalogMgr = systems.AddComponent<ARCatalogManager>();
            catalogMgr.catalog = catalog; catalogMgr.theme = theme; catalogMgr.placement = placement;
            catalogMgr.BuildSheet(full);

            var shots = systems.AddComponent<ARScreenshotManager>();
            shots.hudCanvas = canvas; shots.placement = placement; shots.planes = planeCtl; shots.reticle = reticle;
            shots.sfx = audio; shots.shutterClip = Clip("sfx_shutter");

            var ui = systems.AddComponent<ARUIManager>();
            ui.theme = theme; ui.startup = startup; ui.planes = planeCtl; ui.reticle = reticle; ui.placement = placement;
            ui.selector = selector; ui.manipulator = manip; ui.catalog = catalogMgr; ui.screenshots = shots;
            ui.Build(safe, full);
            ui.fader = EditorKit.CreateFader(Color.black);
            EditorKit.CreateEventSystem();

            EditorSceneManager.SaveScene(scene, ARScene);
        }
    }
}
