using System.Collections;
using ARPractice.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Roomify
{
    /// <summary>
    /// Стартовые экраны Roomify AR: Splash → Главный экран (с 3D-превью интерьера) → Каталог.
    /// «Начать» открывает AR-камеру; «Разместить» в каталоге открывает AR-камеру сразу
    /// в режиме размещения выбранного товара.
    /// </summary>
    public class RoomifyMenuController : MonoBehaviour
    {
        public UITheme theme;
        public ARCatalogData catalog;
        public ScreenFader fader;
        public string arScene = "RA_AR";
        public float splashSeconds = 1.9f;

        [Header("UI")]
        public CanvasGroup splash, home, catalogScreen;
        public RectTransform splashLogo, splashTitle, splashSub;
        public Button startButton, catalogButton, catalogBackButton;
        public RectTransform catalogGrid;
        public Button[] chips;

        static bool _splashShown;
        int _filter;

        void Awake()
        {
            startButton.onClick.AddListener(() => { RoomifySession.PendingItemId = null; fader.LoadScene(arScene); });
            catalogButton.onClick.AddListener(() => Switch(home, catalogScreen));
            catalogBackButton.onClick.AddListener(() => Switch(catalogScreen, home));
            for (int i = 0; i < chips.Length; i++) { int k = i; chips[i].onClick.AddListener(() => SetFilter(k)); }

            foreach (var item in catalog.items)
            {
                var it = item;
                var card = ARCatalogManager.BuildCard(catalogGrid, it, theme, new Vector2(488, 740), () =>
                {
                    RoomifySession.PendingItemId = it.id;
                    fader.LoadScene(arScene);
                });
                card.name = "Card_" + it.id;
            }
            SetFilter(0);

            foreach (var g in new[] { splash, home, catalogScreen }) { g.alpha = 0; g.gameObject.SetActive(false); g.blocksRaycasts = false; }
        }

        IEnumerator Start()
        {
            if (!_splashShown)
            {
                _splashShown = true;
                yield return SplashRoutine();
            }
            yield return UIAnim.Show(home, 0.4f, 30f);
        }

        IEnumerator SplashRoutine()
        {
            splash.gameObject.SetActive(true);
            splash.alpha = 1; splash.blocksRaycasts = true;
            var logoG = UIKit.Group(splashLogo.gameObject);
            var titleG = UIKit.Group(splashTitle.gameObject);
            var subG = UIKit.Group(splashSub.gameObject);
            logoG.alpha = titleG.alpha = subG.alpha = 0;
            Vector2 tp = splashTitle.anchoredPosition, sp = splashSub.anchoredPosition;

            // минималистичное появление: логотип «вырастает», затем поднимаются надписи
            StartCoroutine(UIAnim.Tween(0.7f, k => { logoG.alpha = k; splashLogo.localScale = Vector3.one * Mathf.Lerp(0.82f, 1f, k); }));
            yield return new WaitForSecondsRealtime(0.35f);
            StartCoroutine(UIAnim.Tween(0.6f, k => { titleG.alpha = k; splashTitle.anchoredPosition = tp + Vector2.down * 30 * (1 - k); }));
            yield return new WaitForSecondsRealtime(0.2f);
            yield return UIAnim.Tween(0.6f, k => { subG.alpha = k; splashSub.anchoredPosition = sp + Vector2.down * 30 * (1 - k); });
            yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, splashSeconds - 1.15f));
            yield return UIAnim.Hide(splash, 0.35f);
        }

        void Switch(CanvasGroup from, CanvasGroup to)
        {
            StartCoroutine(SwitchRoutine(from, to));
        }

        IEnumerator SwitchRoutine(CanvasGroup from, CanvasGroup to)
        {
            yield return UIAnim.Hide(from, 0.16f);
            yield return UIAnim.Show(to, 0.28f, 40f);
        }

        void SetFilter(int f)
        {
            _filter = f;
            for (int i = 0; i < catalogGrid.childCount; i++)
            {
                var child = catalogGrid.GetChild(i);
                string id = child.name.Replace("Card_", "");
                var item = catalog.Find(id);
                if (item == null) continue;
                bool show = f == 0 || (f == 1 && item.category == FurnitureCategory.Furniture) || (f == 2 && item.category == FurnitureCategory.Decor);
                child.gameObject.SetActive(show);
            }
            for (int i = 0; i < chips.Length; i++) ARCatalogManager.StyleChip(chips[i], i == f, theme);
        }

        void Update()
        {
            // системная кнопка «Назад» Android приходит как Escape
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (catalogScreen.gameObject.activeSelf && catalogScreen.interactable) Switch(catalogScreen, home);
                else if (home.gameObject.activeSelf) Application.Quit();
            }
        }

        // ================================================================ построение UI (Editor)
        public void Build(RectTransform fullscreen)
        {
            var T = theme;

            // ---------- HOME
            var homeRt = UIKit.Rect("Home", fullscreen); UIKit.Stretch(homeRt);
            home = UIKit.Group(homeRt.gameObject);
            var homeSafe = UIKit.Rect("Safe", homeRt); UIKit.Stretch(homeSafe); homeSafe.gameObject.AddComponent<SafeAreaFitter>();
            var brand = UIKit.Text(homeSafe, "Brand", "ROOMIFY AR", T.bold, 40, T.text, TextAnchor.MiddleLeft);
            UIKit.Place(brand.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -40), new Vector2(600, 70));
            var tag = UIKit.Text(homeSafe, "Tag", "AR-примерка мебели", T.regular, 28, T.textMuted, TextAnchor.MiddleRight);
            UIKit.Place(tag.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-56, -40), new Vector2(500, 70));

            var card = UIKit.Image(homeRt, "Card", T.rr40, T.surface, true);
            card.rectTransform.anchorMin = new Vector2(0, 0); card.rectTransform.anchorMax = new Vector2(1, 0);
            card.rectTransform.pivot = new Vector2(0.5f, 0); card.rectTransform.sizeDelta = new Vector2(0, 820);
            card.rectTransform.anchoredPosition = new Vector2(0, -60);
            var chip = UIKit.Image(card.transform, "Chip", T.rr40, T.surfaceAlt);
            UIKit.Place(chip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -60), new Vector2(330, 64));
            var chipT = UIKit.Text(chip.transform, "Text", "AR Foundation · ARCore", T.semibold, 24, T.accent);
            UIKit.Stretch(chipT.rectTransform);
            var h1 = UIKit.Text(card.transform, "Heading", "Примерьте мебель\nв своей комнате", T.bold, 66, T.text, TextAnchor.UpperLeft);
            UIKit.Place(h1.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -150), new Vector2(968, 170));
            h1.lineSpacing = 1.0f;
            var p = UIKit.Text(card.transform, "Body", "Выберите модель из каталога, наведите камеру на пол или стол и разместите предмет в реальном масштабе.", T.regular, 32, T.textMuted, TextAnchor.UpperLeft);
            UIKit.Place(p.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -334), new Vector2(940, 140));
            startButton = UIKit.Button(card.transform, "StartButton", T.rr40, T.primary, T.Icon("camera"), T.onPrimary, "Начать", T.semibold, 40, 56);
            UIKit.Place((RectTransform)startButton.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 260), new Vector2(968, 132));
            SetCenteredIconLabel(startButton);
            catalogButton = UIKit.Button(card.transform, "CatalogButton", T.rr40, T.surfaceAlt, T.Icon("grid"), T.text, "Каталог", T.semibold, 40, 52);
            UIKit.Place((RectTransform)catalogButton.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 112), new Vector2(968, 132));
            SetCenteredIconLabel(catalogButton);

            // ---------- CATALOG
            var catRt = UIKit.Rect("Catalog", fullscreen); UIKit.Stretch(catRt);
            catalogScreen = UIKit.Group(catRt.gameObject);
            var catBg = UIKit.Image(catRt, "Bg", null, T.background, true); UIKit.Stretch(catBg.rectTransform);
            var catSafe = UIKit.Rect("Safe", catRt); UIKit.Stretch(catSafe); catSafe.gameObject.AddComponent<SafeAreaFitter>();
            catalogBackButton = UIKit.Button(catSafe, "Back", T.circle, T.surface, T.Icon("back"), T.text, iconSize: 50);
            UIKit.Place((RectTransform)catalogBackButton.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(108, 108));
            var ct = UIKit.Text(catSafe, "Title", "Каталог", T.bold, 64, T.text, TextAnchor.MiddleLeft);
            UIKit.Place(ct.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -160), new Vector2(700, 84));
            var cs = UIKit.Text(catSafe, "Sub", $"{catalog.items.Count} моделей · мебель и декор", T.regular, 30, T.textMuted, TextAnchor.MiddleLeft);
            UIKit.Place(cs.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -240), new Vector2(900, 44));
            var chipRow = UIKit.Rect("Chips", catSafe);
            UIKit.Place(chipRow, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -300), new Vector2(900, 80));
            var chl = chipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            chl.spacing = 16; chl.childForceExpandWidth = false; chl.childControlWidth = true; chl.childControlHeight = true;
            string[] names = { "Все", "Мебель", "Декор" };
            chips = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                chips[i] = UIKit.Button(chipRow, "Chip_" + i, T.rr40, T.surfaceAlt, null, T.text, names[i], T.semibold, 30);
                chips[i].gameObject.AddComponent<LayoutElement>().preferredWidth = i == 0 ? 150 : 210;
            }
            var scrollRt = UIKit.Rect("Scroll", catSafe);
            scrollRt.anchorMin = Vector2.zero; scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(0, 0); scrollRt.offsetMax = new Vector2(0, -410);
            var vp = UIKit.Rect("Viewport", scrollRt); UIKit.Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            vp.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
            catalogGrid = UIKit.Rect("Grid", vp);
            catalogGrid.anchorMin = new Vector2(0, 1); catalogGrid.anchorMax = new Vector2(1, 1); catalogGrid.pivot = new Vector2(0.5f, 1);
            catalogGrid.offsetMin = catalogGrid.offsetMax = Vector2.zero;
            var grid = catalogGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(488, 740); grid.spacing = new Vector2(24, 24);
            grid.padding = new RectOffset(40, 40, 10, 80);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;
            catalogGrid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true; sr.viewport = vp; sr.content = catalogGrid; sr.decelerationRate = 0.1f;

            // ---------- SPLASH (последним — поверх всего)
            var spRt = UIKit.Rect("Splash", fullscreen); UIKit.Stretch(spRt);
            splash = UIKit.Group(spRt.gameObject);
            var spBg = UIKit.Image(spRt, "Bg", null, T.background, true); UIKit.Stretch(spBg.rectTransform);
            var maskImg = UIKit.Image(spRt, "Logo", T.rr40, Color.white);
            UIKit.Place(maskImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(300, 300));
            maskImg.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            splashLogo = maskImg.rectTransform;
            var logoArt = UIKit.Image(maskImg.transform, "Art", T.icons.Find(s => s != null && s.name == "roomify_icon"), Color.white);
            UIKit.Stretch(logoArt.rectTransform);
            var title = UIKit.Text(spRt, "Title", "ROOMIFY AR", T.bold, 78, T.text);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(900, 100));
            splashTitle = title.rectTransform;
            var sub = UIKit.Text(spRt, "Sub", "Интерьер в дополненной реальности", T.regular, 34, T.textMuted);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -140), new Vector2(900, 60));
            splashSub = sub.rectTransform;
        }

        /// <summary>Иконка + подпись по центру кнопки (а не прижаты к левому краю).</summary>
        static void SetCenteredIconLabel(Button b)
        {
            var icon = (RectTransform)b.transform.Find("Icon");
            var label = b.transform.Find("Label").GetComponent<Text>();
            label.rectTransform.offsetMin = Vector2.zero;
            label.alignment = TextAnchor.MiddleCenter;
            float textW = label.preferredWidth > 0 ? label.preferredWidth : label.text.Length * label.fontSize * 0.55f;
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
            icon.pivot = new Vector2(1, 0.5f);
            icon.anchoredPosition = new Vector2(-textW * 0.5f - 18f, 0);
        }
    }
}
