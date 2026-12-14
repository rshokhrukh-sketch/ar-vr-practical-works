using System.Collections;
using ARPractice.Common;
using UnityEngine;
using UnityEngine.UI;

namespace Roomify
{
    /// <summary>
    /// Интерфейс AR-камеры Roomify: верхняя панель (назад, статус AR, подсказки),
    /// подсказки по шагам, панель управления выбранным предметом, нижняя панель
    /// (каталог, фото, очистка), уведомления, сообщение о потере трекинга, экран ошибки AR.
    /// Иерархия UI создаётся Editor-генератором методом Build(); здесь — логика и связи.
    /// </summary>
    public class ARUIManager : MonoBehaviour
    {
        [Header("Системы")]
        public UITheme theme;
        public ARStartupController startup;
        public ARPlaneController planes;
        public ARReticle reticle;
        public ARPlacementManager placement;
        public ARObjectSelector selector;
        public ARObjectManipulator manipulator;
        public ARCatalogManager catalog;
        public ARScreenshotManager screenshots;
        public ScreenFader fader;
        public string menuScene = "RA_Menu";

        [Header("UI")]
        public Button backButton, hintsButton, catalogButton, shutterButton, clearButton;
        public Image statusDot; public Text statusText;
        public CanvasGroup trackingBanner; public Text trackingText;
        public CanvasGroup hintCard; public Text hintText; public Image hintIcon; public Button cancelPendingButton;
        public CanvasGroup selectionPanel; public Text selectionTitle; public Text selectionMeta;
        public Button rotLeftButton, rotRightButton, shrinkButton, expandButton, deleteButton, doneButton;
        public CanvasGroup toast; public RawImage toastPreview; public Text toastTitle, toastSub; public Button toastOpenButton;
        public CanvasGroup confirmDialog; public Button confirmYes, confirmNo;
        public CanvasGroup errorPanel; public Text errorTitle, errorText; public Button errorRetry, errorBack, errorSettings;
        public Image flash;

        bool _hintsOn = true;
        string _lastSaved;
        Coroutine _toastCo, _flashCo;
        string _hintKey;
        System.Action _toastAction;

        static readonly Color Amber = new Color(0.91f, 0.64f, 0.22f);
        static readonly Color Green = new Color(0.36f, 0.68f, 0.42f);
        static readonly Color Red = new Color(0.82f, 0.33f, 0.27f);

        void Awake()
        {
            backButton.onClick.AddListener(() => fader.LoadScene(menuScene));
            hintsButton.onClick.AddListener(ToggleHints);
            catalogButton.onClick.AddListener(() => { selector.Select(null); catalog.Toggle(); });
            shutterButton.onClick.AddListener(() => screenshots.Capture());
            clearButton.onClick.AddListener(AskClear);
            cancelPendingButton.onClick.AddListener(() => placement.CancelPending());

            rotLeftButton.onClick.AddListener(() => manipulator.RotateSelected(-15f));
            rotRightButton.onClick.AddListener(() => manipulator.RotateSelected(15f));
            shrinkButton.onClick.AddListener(() => manipulator.ScaleSelected(1f / 1.1f));
            expandButton.onClick.AddListener(() => manipulator.ScaleSelected(1.1f));
            deleteButton.onClick.AddListener(() => { selector.DeleteSelected(); ShowUndo(); });
            doneButton.onClick.AddListener(() => selector.Select(null));

            toastOpenButton.onClick.AddListener(() => _toastAction?.Invoke());
            confirmYes.onClick.AddListener(() => { selector.Select(null); placement.ClearAll(); Hide(confirmDialog); ShowMessage("Сцена очищена"); });
            confirmNo.onClick.AddListener(() => Hide(confirmDialog));

            errorRetry.onClick.AddListener(() => { Hide(errorPanel); startup.Begin(); });
            errorBack.onClick.AddListener(() => fader.LoadScene(menuScene));
            errorSettings.onClick.AddListener(() => startup.OpenAppSettings());

            foreach (var g in new[] { trackingBanner, selectionPanel, toast, confirmDialog, errorPanel })
            { g.alpha = 0; g.blocksRaycasts = false; g.gameObject.SetActive(false); }
            flash.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            startup.StatusChanged += OnStatus;
            selector.SelectionChanged += OnSelection;
            manipulator.TransformChanged += OnTransformChanged;
            screenshots.Captured += OnCaptured;
            placement.ObjectsChanged += RefreshButtons;
            catalog.OpenChanged += _ => RefreshHint();
        }

        void OnDisable()
        {
            startup.StatusChanged -= OnStatus;
            selector.SelectionChanged -= OnSelection;
            manipulator.TransformChanged -= OnTransformChanged;
            screenshots.Captured -= OnCaptured;
            placement.ObjectsChanged -= RefreshButtons;
        }

        void Start()
        {
            RefreshButtons();
            OnStatus(startup.Status, startup.Message);
        }

        void Update()
        {
            RefreshStatusPill();
            RefreshHint();
            // системная кнопка «Назад» Android (Escape): закрыть шторку → снять выбор → в меню
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (catalog.IsOpen) catalog.Close();
                else if (placement.PendingItem != null) placement.CancelPending();
                else if (selector.Selected != null) selector.Select(null);
                else fader.LoadScene(menuScene);
            }
        }

        // ---------------------------------------------------------------- статус AR
        void OnStatus(ARStatus s, string msg)
        {
            switch (s)
            {
                case ARStatus.Unsupported:
                    ShowError("AR недоступно", msg, retry: false, settings: false); break;
                case ARStatus.PermissionDenied:
                    ShowError("Нет доступа к камере", msg, retry: true, settings: true); break;
                case ARStatus.Error:
                    ShowError("Не удалось запустить AR", msg, retry: true, settings: false); break;
                case ARStatus.TrackingLost:
                    trackingText.text = msg;
                    if (!trackingBanner.gameObject.activeSelf) StartCoroutine(UIAnim.Show(trackingBanner, 0.25f, -20f));
                    break;
                default:
                    if (trackingBanner.gameObject.activeSelf && trackingBanner.interactable) StartCoroutine(UIAnim.Hide(trackingBanner));
                    else if (trackingBanner.gameObject.activeSelf) trackingBanner.gameObject.SetActive(false);
                    break;
            }
        }

        void RefreshStatusPill()
        {
            string text; Color dot;
            switch (startup.Status)
            {
                case ARStatus.Tracking:
                    if (planes.HasHorizontalPlane) { text = "Поверхность найдена"; dot = Green; }
                    else { text = "Поиск поверхности"; dot = Amber; }
                    break;
                case ARStatus.TrackingLost: text = "Нет отслеживания"; dot = Red; break;
                case ARStatus.Unsupported:
                case ARStatus.PermissionDenied:
                case ARStatus.Error: text = "AR недоступно"; dot = Red; break;
                default: text = "Запуск AR…"; dot = Amber; break;
            }
            statusText.text = text;
            float pulse = dot == Green ? 1f : 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
            statusDot.color = new Color(dot.r, dot.g, dot.b, pulse);
        }

        // ---------------------------------------------------------------- подсказки
        void RefreshHint()
        {
            string key, text; Sprite icon;
            bool cancel = false;
            if (!startup.IsTracking && startup.Status != ARStatus.TrackingLost) { key = "start"; text = "Подготовка AR-камеры…"; icon = theme.Icon("camera"); }
            else if (!planes.HasHorizontalPlane) { key = "scan"; text = "Наведите камеру на поверхность"; icon = theme.Icon("move"); }
            else if (placement.PendingItem != null) { key = "place" + placement.PendingItem.id; text = $"{placement.PendingItem.displayName}: коснитесь экрана, чтобы разместить объект"; icon = theme.Icon("plus"); cancel = true; }
            else if (selector.Selected != null) { key = "edit"; text = "Перетащите предмет · два пальца — масштаб и поворот"; icon = theme.Icon("move"); }
            else if (placement.Placed.Count > 0) { key = "select"; text = "Коснитесь предмета, чтобы изменить его"; icon = theme.Icon("check"); }
            else { key = "catalog"; text = "Откройте каталог и выберите предмет"; icon = theme.Icon("grid"); }

            bool visible = _hintsOn && !catalog.IsOpen && startup.Status != ARStatus.Unsupported && startup.Status != ARStatus.PermissionDenied;
            // подсказку о размещении показываем всегда — без неё непонятно, что делать с выбранным товаром
            if (cancel && !catalog.IsOpen) visible = true;
            if (key != _hintKey)
            {
                _hintKey = key;
                hintText.text = text;
                hintIcon.sprite = icon;
                cancelPendingButton.gameObject.SetActive(cancel);
                if (visible) StartCoroutine(UIAnim.Pop(hintCard.transform, 0.3f));
            }
            float target = visible ? 1f : 0f;
            hintCard.alpha = Mathf.MoveTowards(hintCard.alpha, target, Time.unscaledDeltaTime * 6f);
            hintCard.blocksRaycasts = visible;
            // при выбранном предмете подсказка поднимается над панелью управления
            var rt = (RectTransform)hintCard.transform;
            float y = selector.Selected != null ? 650f : 300f;   // над панелью управления с зазором
            rt.anchoredPosition = new Vector2(0, Mathf.Lerp(rt.anchoredPosition.y, y, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f)));
        }

        void ToggleHints()
        {
            _hintsOn = !_hintsOn;
            planes.SetVisible(_hintsOn);
            UIKit.SetIcon(hintsButton, theme.Icon(_hintsOn ? "bulb" : "eye_off"));
            hintsButton.GetComponent<Image>().color = _hintsOn ? new Color(1, 1, 1, 0.94f) : new Color(theme.primary.r, theme.primary.g, theme.primary.b, 0.9f);
            hintsButton.transform.Find("Icon").GetComponent<Image>().color = _hintsOn ? theme.text : theme.onPrimary;
            ShowMessage(_hintsOn ? "Подсказки включены" : "Подсказки скрыты");
        }

        // ---------------------------------------------------------------- выбор / управление
        void OnSelection(PlacedFurniture pf)
        {
            if (pf != null)
            {
                catalog.Close();
                UpdateSelectionTexts(pf);
                if (!selectionPanel.gameObject.activeSelf || !selectionPanel.interactable) StartCoroutine(UIAnim.Show(selectionPanel, 0.26f, 60f));
            }
            else if (selectionPanel.gameObject.activeSelf)
            {
                StartCoroutine(UIAnim.Hide(selectionPanel, 0.18f));
            }
        }

        void OnTransformChanged(PlacedFurniture pf)
        {
            if (pf == selector.Selected) UpdateSelectionTexts(pf);
        }

        void UpdateSelectionTexts(PlacedFurniture pf)
        {
            selectionTitle.text = pf.data.displayName;
            float yaw = Mathf.Repeat(pf.transform.eulerAngles.y, 360f);
            selectionMeta.text = $"Масштаб {pf.ScaleFactor * 100f:0}% · поворот {yaw:0}°";
        }

        void RefreshButtons()
        {
            bool any = placement.Placed.Count > 0;
            clearButton.interactable = any;
            clearButton.GetComponent<CanvasGroup>().alpha = any ? 1f : 0.5f;
        }

        void AskClear()
        {
            if (placement.Placed.Count == 0) return;
            StartCoroutine(UIAnim.Show(confirmDialog, 0.22f, 20f));
        }

        // ---------------------------------------------------------------- фото
        void OnCaptured(bool ok, Texture2D preview, string uriOrError)
        {
            if (_flashCo != null) StopCoroutine(_flashCo);
            _flashCo = StartCoroutine(Flash());
            if (ok)
            {
                _lastSaved = uriOrError;
                toastPreview.texture = preview;
                toastTitle.text = "Фото сохранено";
#if UNITY_ANDROID && !UNITY_EDITOR
                toastSub.text = "Галерея · Pictures/" + AndroidGallery.Album;
#else
                toastSub.text = "Файл " + System.IO.Path.GetFileName(uriOrError);   // в редакторе — без полного пути
#endif
                SetToastAction("Открыть", "open", () => AndroidGallery.Open(_lastSaved));
            }
            else
            {
                toastPreview.texture = preview;
                toastTitle.text = "Не удалось сохранить фото";
                toastSub.text = uriOrError;
                toastOpenButton.gameObject.SetActive(false);
            }
            ShowToast(5f);
        }

        IEnumerator Flash()
        {
            flash.gameObject.SetActive(true);
            yield return UIAnim.Tween(0.35f, k => flash.color = new Color(1, 1, 1, 0.85f * (1f - k)));
            flash.gameObject.SetActive(false);
        }

        void SetToastAction(string label, string icon, System.Action action)
        {
            _toastAction = action;
            UIKit.SetLabel(toastOpenButton, label);
            UIKit.SetIcon(toastOpenButton, theme.Icon(icon));
            toastOpenButton.gameObject.SetActive(true);
        }

        /// <summary>Удаление без подтверждения, но с отменой: «Вернуть» в течение 5 секунд.</summary>
        void ShowUndo()
        {
            toastPreview.texture = null;
            toastTitle.text = "Объект удалён";
            toastSub.text = "";
            SetToastAction("Вернуть", "rotate_left", () =>
            {
                var pf = placement.UndoRemove();
                if (pf != null) selector.Select(pf);
                if (_toastCo != null) StopCoroutine(_toastCo);
                StartCoroutine(UIAnim.Hide(toast, 0.2f));
            });
            ShowToast(5f, compact: true);
        }

        void ShowMessage(string text)
        {
            toastPreview.texture = null;
            toastPreview.gameObject.SetActive(false);
            toastTitle.text = text;
            toastSub.text = "";
            toastOpenButton.gameObject.SetActive(false);
            ShowToast(1.8f, compact: true);
        }

        void ShowToast(float seconds, bool compact = false)
        {
            toastPreview.gameObject.SetActive(!compact);
            var tt = toastTitle.rectTransform;
            tt.offsetMin = new Vector2(compact ? 40 : 190, tt.offsetMin.y);
            ((RectTransform)toast.transform).sizeDelta = new Vector2(((RectTransform)toast.transform).sizeDelta.x, compact ? 110 : 170);
            if (_toastCo != null) StopCoroutine(_toastCo);
            _toastCo = StartCoroutine(ToastRoutine(seconds));
        }

        IEnumerator ToastRoutine(float seconds)
        {
            toast.gameObject.SetActive(true);
            yield return UIAnim.Show(toast, 0.22f, 30f);
            yield return new WaitForSecondsRealtime(seconds);
            yield return UIAnim.Hide(toast, 0.2f);
        }

        // ---------------------------------------------------------------- ошибки
        void ShowError(string title, string text, bool retry, bool settings)
        {
            errorTitle.text = title;
            errorText.text = text;
            errorRetry.gameObject.SetActive(retry);
            errorSettings.gameObject.SetActive(settings);
            StartCoroutine(UIAnim.Show(errorPanel, 0.3f, 0f));
        }

        void Hide(CanvasGroup g) => StartCoroutine(UIAnim.Hide(g, 0.18f));

        // ================================================================ построение UI (Editor)
        /// <summary>Создаёт иерархию интерфейса под заданным Canvas. Вызывается генератором сцены.</summary>
        public void Build(RectTransform safe, RectTransform fullscreen)
        {
            var T = theme;
            Color glass = new Color(1, 1, 1, 0.94f);

            // --- верхняя панель
            var top = UIKit.HBand(UIKit.Rect("TopBar", safe), true, -24, 120, 32);
            backButton = UIKit.Button(top, "BackButton", T.circle, glass, T.Icon("back"), T.text, iconSize: 52);
            UIKit.Place((RectTransform)backButton.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(112, 112));
            hintsButton = UIKit.Button(top, "HintsButton", T.circle, glass, T.Icon("bulb"), T.text, iconSize: 52);
            UIKit.Place((RectTransform)hintsButton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(112, 112));
            var pill = UIKit.Image(top, "StatusPill", T.rr40, glass);
            UIKit.Place(pill.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 96));
            statusDot = UIKit.Image(pill.transform, "Dot", T.circle, Amber);
            UIKit.Place(statusDot.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(22, 22));
            statusText = UIKit.Text(pill.transform, "Text", "Запуск AR…", T.semibold, 34, T.text, TextAnchor.MiddleLeft);
            UIKit.Stretch(statusText.rectTransform, 80, 0, 24, 0);

            // --- баннер потери трекинга
            var banner = UIKit.Image(safe, "TrackingBanner", T.rr40, new Color(0.18f, 0.16f, 0.14f, 0.9f));
            UIKit.Place(banner.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(920, 104));
            trackingBanner = UIKit.Group(banner.gameObject);
            var warn = UIKit.Image(banner.transform, "Icon", T.Icon("info"), Amber);
            UIKit.Place(warn.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(48, 48));
            trackingText = UIKit.Text(banner.transform, "Text", "", T.semibold, 30, Color.white, TextAnchor.MiddleLeft);
            UIKit.Stretch(trackingText.rectTransform, 100, 0, 30, 0);

            // --- подсказка
            var hint = UIKit.Image(safe, "HintCard", T.rr40, new Color(0.17f, 0.17f, 0.18f, 0.86f));
            UIKit.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 300), new Vector2(940, 124));
            hintCard = UIKit.Group(hint.gameObject);
            hintIcon = UIKit.Image(hint.transform, "Icon", T.Icon("move"), Color.white);
            UIKit.Place(hintIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(52, 52));
            hintText = UIKit.Text(hint.transform, "Text", "Наведите камеру на поверхность", T.semibold, 32, Color.white, TextAnchor.MiddleLeft);
            UIKit.Stretch(hintText.rectTransform, 110, 0, 120, 0);
            cancelPendingButton = UIKit.Button(hint.transform, "CancelPending", T.circle, new Color(1, 1, 1, 0.16f), T.Icon("close"), Color.white, iconSize: 40);
            UIKit.Place((RectTransform)cancelPendingButton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(104, 104));

            // --- панель выбранного объекта
            var sel = UIKit.Image(safe, "SelectionPanel", T.rr40, T.surface, true);
            UIKit.Place(sel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 268), new Vector2(1000, 260));
            selectionPanel = UIKit.Group(sel.gameObject);
            selectionTitle = UIKit.Text(sel.transform, "Title", "Диван", T.bold, 40, T.text, TextAnchor.UpperLeft);
            UIKit.Place(selectionTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -26), new Vector2(700, 52));
            selectionMeta = UIKit.Text(sel.transform, "Meta", "Масштаб 100%", T.regular, 30, T.textMuted, TextAnchor.UpperLeft);
            UIKit.Place(selectionMeta.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -78), new Vector2(700, 40));
            doneButton = UIKit.Button(sel.transform, "Done", T.rr40, T.surfaceAlt, T.Icon("check"), T.text, "Готово", T.semibold, 28, 36);
            UIKit.Place((RectTransform)doneButton.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -24), new Vector2(200, 76));
            var row = UIKit.Rect("Row", sel.transform);
            UIKit.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(944, 108));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 16; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true; hl.childControlWidth = true; hl.childControlHeight = true;
            Button Tool(string n, string icon, string label, Color bg, Color fg)
            {
                var b = UIKit.Button(row, n, T.rr24, bg, T.Icon(icon), fg, label, T.semibold, 27, 42, iconLeft: false);
                return b;
            }
            rotLeftButton = Tool("RotateLeft", "rotate_left", "−15°", T.surfaceAlt, T.text);
            rotRightButton = Tool("RotateRight", "rotate_right", "+15°", T.surfaceAlt, T.text);
            shrinkButton = Tool("Shrink", "shrink", "Меньше", T.surfaceAlt, T.text);
            expandButton = Tool("Expand", "expand", "Больше", T.surfaceAlt, T.text);
            deleteButton = Tool("Delete", "trash", "Удалить", new Color(T.danger.r, T.danger.g, T.danger.b, 0.12f), T.danger);

            // --- нижняя панель
            var bottom = UIKit.HBand(UIKit.Rect("BottomBar", safe), false, 40, 190, 40);
            catalogButton = UIKit.Button(bottom, "CatalogButton", T.rr40, glass, T.Icon("grid"), T.text, "Каталог", T.semibold, 32, 48);
            UIKit.Place((RectTransform)catalogButton.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(290, 124));
            clearButton = UIKit.Button(bottom, "ClearButton", T.rr40, glass, T.Icon("eraser"), T.text, "Очистить", T.semibold, 32, 48);
            UIKit.Place((RectTransform)clearButton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(290, 124));
            clearButton.gameObject.AddComponent<CanvasGroup>();
            var shutterRing = UIKit.Image(bottom, "ShutterRing", T.circle, new Color(1, 1, 1, 0.55f));
            UIKit.Place(shutterRing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(184, 184));
            shutterButton = UIKit.Button(bottom, "ShutterButton", T.circle, Color.white, T.Icon("camera"), T.text, iconSize: 64);
            UIKit.Place((RectTransform)shutterButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));

            // --- уведомление (тост)
            var tst = UIKit.Image(safe, "Toast", T.rr40, T.surface, true);
            UIKit.Place(tst.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(960, 170));
            toast = UIKit.Group(tst.gameObject);
            var prevRt = UIKit.Rect("Preview", tst.transform);
            toastPreview = prevRt.gameObject.AddComponent<RawImage>();
            toastPreview.raycastTarget = false;
            UIKit.Place(prevRt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(140, 140));
            toastPreview.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            toastTitle = UIKit.Text(tst.transform, "Title", "Фото сохранено", T.bold, 34, T.text, TextAnchor.MiddleLeft);
            UIKit.Stretch(toastTitle.rectTransform, 190, 22, 250, 80);
            toastTitle.rectTransform.anchorMin = new Vector2(0, 0.5f);
            toastTitle.rectTransform.offsetMin = new Vector2(190, 0);
            toastSub = UIKit.Text(tst.transform, "Sub", "", T.regular, 27, T.textMuted, TextAnchor.UpperLeft);
            toastSub.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.Stretch(toastSub.rectTransform, 190, 0, 250, 14);
            toastSub.rectTransform.anchorMax = new Vector2(1, 0.5f);
            toastOpenButton = UIKit.Button(tst.transform, "OpenButton", T.rr40, T.primary, T.Icon("open"), T.onPrimary, "Открыть", T.semibold, 28, 34);
            UIKit.Place((RectTransform)toastOpenButton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(210, 84));

            // --- вспышка снимка
            flash = UIKit.Image(fullscreen, "Flash", null, new Color(1, 1, 1, 0));
            UIKit.Stretch(flash.rectTransform);

            // --- диалог очистки
            var dlgDim = UIKit.Image(fullscreen, "ConfirmClear", null, T.overlay, true);
            UIKit.Stretch(dlgDim.rectTransform);
            confirmDialog = UIKit.Group(dlgDim.gameObject);
            var dlg = UIKit.Image(dlgDim.transform, "Dialog", T.rr40, T.surface, true);
            UIKit.Place(dlg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 420));
            var dt = UIKit.Text(dlg.transform, "Title", "Очистить сцену?", T.bold, 46, T.text);
            UIKit.Place(dt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(780, 60));
            var dd = UIKit.Text(dlg.transform, "Text", "Все размещённые предметы будут удалены.", T.regular, 32, T.textMuted);
            UIKit.Place(dd.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(760, 90));
            confirmNo = UIKit.Button(dlg.transform, "No", T.rr40, T.surfaceAlt, null, T.text, "Отмена", T.semibold, 34);
            UIKit.Place((RectTransform)confirmNo.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 40), new Vector2(370, 110));
            confirmYes = UIKit.Button(dlg.transform, "Yes", T.rr40, T.danger, null, Color.white, "Очистить", T.semibold, 34);
            UIKit.Place((RectTransform)confirmYes.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(370, 110));

            // --- экран ошибки AR
            var err = UIKit.Image(fullscreen, "ErrorPanel", null, T.background, true);
            UIKit.Stretch(err.rectTransform);
            errorPanel = UIKit.Group(err.gameObject);
            var errIcon = UIKit.Image(err.transform, "Icon", T.Icon("info"), T.accent);
            UIKit.Place(errIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 360), new Vector2(150, 150));
            errorTitle = UIKit.Text(err.transform, "Title", "AR недоступно", T.bold, 60, T.text);
            UIKit.Place(errorTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(900, 80));
            errorText = UIKit.Text(err.transform, "Text", "", T.regular, 36, T.textMuted);
            UIKit.Place(errorText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(880, 200));
            errorRetry = UIKit.Button(err.transform, "Retry", T.rr40, T.primary, null, T.onPrimary, "Повторить", T.semibold, 36);
            UIKit.Place((RectTransform)errorRetry.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(640, 124));
            errorSettings = UIKit.Button(err.transform, "Settings", T.rr40, T.surfaceAlt, null, T.text, "Открыть настройки", T.semibold, 36);
            UIKit.Place((RectTransform)errorSettings.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -274), new Vector2(640, 124));
            errorBack = UIKit.Button(err.transform, "Back", T.rr40, T.surfaceAlt, null, T.text, "В главное меню", T.semibold, 36);
            UIKit.Place((RectTransform)errorBack.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -418), new Vector2(640, 124));
        }
    }
}
