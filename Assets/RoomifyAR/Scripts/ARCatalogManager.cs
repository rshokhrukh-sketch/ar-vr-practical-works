using System;
using System.Collections;
using System.Collections.Generic;
using ARPractice.Common;
using UnityEngine;
using UnityEngine.UI;

namespace Roomify
{
    /// <summary>
    /// Каталог моделей: строит карточки товаров (миниатюра, название, категория, габариты,
    /// кнопка «Разместить»), фильтрует по категориям и передаёт выбор в ARPlacementManager.
    /// В AR-сцене каталог открывается нижней шторкой (bottom sheet), не закрывая AR полностью.
    /// </summary>
    public class ARCatalogManager : MonoBehaviour
    {
        public ARCatalogData catalog;
        public UITheme theme;
        public ARPlacementManager placement;

        [Header("UI шторки")]
        public RectTransform sheet;
        public CanvasGroup dim;
        public RectTransform content;
        public Button closeButton;
        public Button[] chips;   // 0 — все, 1 — мебель, 2 — декор

        public bool IsOpen { get; private set; }
        public event Action<bool> OpenChanged;

        readonly List<(ARObjectData item, GameObject card)> _cards = new List<(ARObjectData, GameObject)>();
        float _sheetHeight;
        int _filter;

        void Awake()
        {
            _sheetHeight = sheet.rect.height > 1 ? sheet.rect.height : sheet.sizeDelta.y;
            closeButton.onClick.AddListener(Close);
            var dimBtn = dim.GetComponent<Button>();
            if (dimBtn != null) dimBtn.onClick.AddListener(Close);
            for (int i = 0; i < chips.Length; i++)
            {
                int idx = i;
                chips[i].onClick.AddListener(() => SetFilter(idx));
            }
            foreach (var item in catalog.items)
            {
                var card = BuildCard(content, item, theme, new Vector2(320, 560), () => Choose(item));
                _cards.Add((item, card));
            }
            SetFilter(0);
            sheet.anchoredPosition = new Vector2(0, -_sheetHeight - 40);
            sheet.gameObject.SetActive(false);
            dim.alpha = 0; dim.blocksRaycasts = false; dim.gameObject.SetActive(false);
        }

        void SetFilter(int f)
        {
            _filter = f;
            foreach (var (item, card) in _cards)
            {
                bool show = f == 0 || (f == 1 && item.category == FurnitureCategory.Furniture) || (f == 2 && item.category == FurnitureCategory.Decor);
                card.SetActive(show);
            }
            for (int i = 0; i < chips.Length; i++) StyleChip(chips[i], i == f, theme);
            var sr = content.GetComponentInParent<ScrollRect>();
            if (sr != null) sr.horizontalNormalizedPosition = 0f;
        }

        public static void StyleChip(Button chip, bool active, UITheme theme)
        {
            chip.GetComponent<Image>().color = active ? theme.primary : theme.surfaceAlt;
            var label = chip.GetComponentInChildren<Text>();
            if (label != null) label.color = active ? theme.onPrimary : theme.text;
        }

        void Choose(ARObjectData item)
        {
            placement.SetPendingItem(item);
            Close();
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            StopAllCoroutines();
            StartCoroutine(Animate(true));
            OpenChanged?.Invoke(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            StopAllCoroutines();
            StartCoroutine(Animate(false));
            OpenChanged?.Invoke(false);
        }

        IEnumerator Animate(bool open)
        {
            sheet.gameObject.SetActive(true);
            dim.gameObject.SetActive(true);
            dim.blocksRaycasts = open;
            float from = sheet.anchoredPosition.y, to = open ? 0f : -_sheetHeight - 40f;
            float a0 = dim.alpha, a1 = open ? 1f : 0f;
            yield return UIAnim.Tween(open ? 0.34f : 0.24f, k =>
            {
                sheet.anchoredPosition = new Vector2(0, Mathf.Lerp(from, to, k));
                dim.alpha = Mathf.Lerp(a0, a1, k);
            }, open ? (Func<float, float>)UIAnim.EaseOutCubic : UIAnim.EaseInOut);
            if (!open) { sheet.gameObject.SetActive(false); dim.gameObject.SetActive(false); }
        }

        /// <summary>Строит нижнюю шторку каталога (вызывается Editor-генератором сцены).</summary>
        public void BuildSheet(RectTransform fullscreen)
        {
            var T = theme;
            var dimImg = UIKit.Image(fullscreen, "CatalogDim", null, new Color(0, 0, 0, 0.25f), true);
            UIKit.Stretch(dimImg.rectTransform);
            dimImg.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            dim = UIKit.Group(dimImg.gameObject);

            sheet = UIKit.Rect("CatalogSheet", fullscreen);
            sheet.anchorMin = new Vector2(0, 0); sheet.anchorMax = new Vector2(1, 0); sheet.pivot = new Vector2(0.5f, 0);
            sheet.sizeDelta = new Vector2(0, 980); sheet.anchoredPosition = Vector2.zero;
            var bg = UIKit.Image(sheet, "Bg", T.rr40, T.background, true);
            UIKit.Stretch(bg.rectTransform, 0, 0, 0, -60);
            var handle = UIKit.Image(sheet, "Handle", T.rr12, new Color(0, 0, 0, 0.15f));
            UIKit.Place(handle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(110, 12));
            var title = UIKit.Text(sheet, "Title", "Каталог", T.bold, 52, T.text, TextAnchor.MiddleLeft);
            UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -56), new Vector2(600, 70));
            var count = UIKit.Text(sheet, "Count", $"{catalog.items.Count} моделей · выберите предмет", T.regular, 28, T.textMuted, TextAnchor.MiddleLeft);
            UIKit.Place(count.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -124), new Vector2(800, 40));
            closeButton = UIKit.Button(sheet, "Close", T.circle, T.surfaceAlt, T.Icon("close"), T.text, iconSize: 40);
            UIKit.Place((RectTransform)closeButton.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -48), new Vector2(96, 96));

            var chipRow = UIKit.Rect("Chips", sheet);
            UIKit.Place(chipRow, new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -190), new Vector2(900, 80));
            var chl = chipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            chl.spacing = 16; chl.childForceExpandWidth = false; chl.childControlWidth = true; chl.childControlHeight = true;
            string[] names = { "Все", "Мебель", "Декор" };
            chips = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                chips[i] = UIKit.Button(chipRow, "Chip_" + i, T.rr40, T.surfaceAlt, null, T.text, names[i], T.semibold, 30);
                var le = chips[i].gameObject.AddComponent<LayoutElement>(); le.preferredWidth = i == 0 ? 150 : 210;
            }

            var scrollRt = UIKit.Rect("Scroll", sheet);
            scrollRt.anchorMin = new Vector2(0, 0); scrollRt.anchorMax = new Vector2(1, 1);
            scrollRt.offsetMin = new Vector2(0, 70); scrollRt.offsetMax = new Vector2(0, -300);
            var viewport = UIKit.Rect("Viewport", scrollRt);
            UIKit.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>(); vpImg.color = new Color(1, 1, 1, 0.001f);
            content = UIKit.Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 0); content.anchorMax = new Vector2(0, 1); content.pivot = new Vector2(0, 0.5f);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var hl = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(48, 48, 0, 0); hl.spacing = 24;
            hl.childAlignment = TextAnchor.MiddleLeft; hl.childControlWidth = true; hl.childControlHeight = false; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = true; sr.vertical = false; sr.viewport = viewport; sr.content = content;
            sr.movementType = ScrollRect.MovementType.Elastic; sr.decelerationRate = 0.12f;
        }

        /// <summary>Карточка товара. Используется и в AR-шторке, и на экране каталога главного меню.</summary>
        public static GameObject BuildCard(Transform parent, ARObjectData item, UITheme theme, Vector2 size, Action onPlace)
        {
            var card = UIKit.Image(parent, "Card_" + item.id, theme.rr40, theme.surface, true);
            card.rectTransform.sizeDelta = size;
            var le = card.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size.x; le.preferredHeight = size.y;

            float pad = 18f;
            float thumbH = size.x - pad * 2;
            var thumbBg = UIKit.Image(card.transform, "ThumbBg", theme.rr24, theme.surfaceAlt);
            UIKit.Place(thumbBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -pad), new Vector2(size.x - pad * 2, thumbH));
            var thumb = UIKit.Image(thumbBg.transform, "Thumb", item.thumbnail, Color.white);
            thumb.preserveAspect = true;
            UIKit.Stretch(thumb.rectTransform, 10, 10, 10, 10);

            float y = -pad - thumbH - 14f;
            var name = UIKit.Text(card.transform, "Name", item.displayName, theme.semibold, 36, theme.text, TextAnchor.UpperLeft);
            // длинные названия («Журнальный столик») уменьшаются, а не переносятся на строку с размерами
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 24; name.resizeTextMaxSize = 36;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(pad + 4, y), new Vector2(size.x - pad * 2, 48));
            var meta = UIKit.Text(card.transform, "Meta", $"{item.CategoryName} · {item.DimensionsText}", theme.regular, 26, theme.textMuted, TextAnchor.UpperLeft);
            UIKit.Place(meta.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(pad + 4, y - 50), new Vector2(size.x - pad * 2, 64));

            var btn = UIKit.Button(card.transform, "PlaceButton", theme.rr40, theme.primary, null, theme.onPrimary, "Разместить", theme.semibold, 30);
            UIKit.Place((RectTransform)btn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, pad), new Vector2(size.x - pad * 2, 84));
            btn.onClick.AddListener(() => onPlace());
            return card.gameObject;
        }
    }
}
