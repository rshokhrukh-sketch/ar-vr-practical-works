using System.Collections;
using ARPractice.Common;
using UnityEngine;
using UnityEngine.UI;

namespace TreasureHunt
{
    /// <summary>
    /// Игровой интерфейс AR Treasure Hunt: HUD (счёт, таймер, прогресс, пауза, звук, цель),
    /// подсказки сканирования и размещения, панели паузы, победы, проигрыша и ошибки AR,
    /// всплывающие очки над собранными предметами. Иерархия создаётся методом Build() в редакторе.
    /// </summary>
    public class GameUIManager : MonoBehaviour
    {
        public UITheme theme;
        public GameManager game;
        public ARStartupController startup;
        public ARPlaneController planes;
        public ScoreManager score;
        public GameTimer timer;
        public Camera arCamera;

        [Header("HUD")]
        public CanvasGroup hud;
        public Button pauseButton, soundButton;
        public Text scoreText, timerText, progressText;
        public RectTransform progressFill;
        public Image timerPill;
        public CanvasGroup goalChip;
        public RectTransform popupLayer;
        public Text countdownText;

        [Header("Подсказки и размещение")]
        public CanvasGroup hintCard; public Text hintText; public Image hintIcon;
        public CanvasGroup trackingBanner; public Text trackingText;
        public CanvasGroup placementPanel; public Button startButton, replaceButton;

        [Header("Модальные окна")]
        public CanvasGroup pausePanel; public Button resumeButton, pauseRestartButton, pauseExitButton;
        public CanvasGroup winPanel; public Text winScore, winDetails; public Button winRestartButton, winExitButton;
        public CanvasGroup losePanel; public Text loseScore, loseDetails; public Button loseRestartButton, loseExitButton;
        public CanvasGroup errorPanel; public Text errorTitle, errorText; public Button errorRetry, errorBack;

        GameState _state;
        Coroutine _goalCo;

        // палитра игры
        public static readonly Color Gold = new Color(1f, 0.77f, 0.15f);
        public static readonly Color GoldDark = new Color(0.23f, 0.16f, 0f);
        public static readonly Color Teal = new Color(0.04f, 0.48f, 0.43f);
        public static readonly Color Ink = new Color(0.055f, 0.165f, 0.2f);
        public static readonly Color Crystal = new Color(0.2f, 0.85f, 0.5f);

        void Awake()
        {
            pauseButton.onClick.AddListener(game.Pause);
            soundButton.onClick.AddListener(() => AudioManager.Instance?.Toggle());
            startButton.onClick.AddListener(game.StartGame);
            replaceButton.onClick.AddListener(game.Replace);
            resumeButton.onClick.AddListener(game.Resume);
            pauseRestartButton.onClick.AddListener(game.Restart);
            pauseExitButton.onClick.AddListener(game.ExitToMenu);
            winRestartButton.onClick.AddListener(game.Restart);
            winExitButton.onClick.AddListener(game.ExitToMenu);
            loseRestartButton.onClick.AddListener(game.Restart);
            loseExitButton.onClick.AddListener(game.ExitToMenu);
            errorRetry.onClick.AddListener(() => { HideNow(errorPanel); startup.Begin(); });
            errorBack.onClick.AddListener(game.ExitToMenu);

            foreach (var g in new[] { hud, placementPanel, pausePanel, winPanel, losePanel, errorPanel, trackingBanner, goalChip })
                HideNow(g);
            countdownText.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            score.Changed += OnScore;
            timer.Tick += OnTick;
            startup.StatusChanged += OnARStatus;
            AudioManager.SoundChanged += OnSound;
        }

        void OnDisable()
        {
            score.Changed -= OnScore;
            timer.Tick -= OnTick;
            startup.StatusChanged -= OnARStatus;
            AudioManager.SoundChanged -= OnSound;
        }

        void Start() => OnSound(AudioManager.SoundOn);

        static void HideNow(CanvasGroup g) { g.alpha = 0; g.blocksRaycasts = false; g.interactable = false; g.gameObject.SetActive(false); }
        void Show(CanvasGroup g, float slide = 30f) { if (!g.gameObject.activeSelf || !g.interactable) StartCoroutine(UIAnim.Show(g, 0.28f, slide)); }
        void Hide(CanvasGroup g) { if (g.gameObject.activeSelf) StartCoroutine(UIAnim.Hide(g, 0.18f)); }

        // ---------------------------------------------------------------- состояние
        public void OnStateChanged(GameState prev, GameState next)
        {
            _state = next;
            switch (next)
            {
                case GameState.Placement:
                    Show(placementPanel, 60f); Hide(hud); break;
                case GameState.Playing:
                    Hide(placementPanel); Hide(pausePanel); Hide(winPanel); Hide(losePanel); Show(hud, 0f);
                    if (prev != GameState.Paused)
                    {
                        if (_goalCo != null) StopCoroutine(_goalCo);
                        _goalCo = StartCoroutine(GoalChipRoutine());
                        StartCoroutine(Countdown());
                    }
                    break;
                case GameState.Paused:
                    Show(pausePanel, 20f); break;
                case GameState.Scanning:
                    Hide(placementPanel); Hide(hud); break;
            }
        }

        IEnumerator GoalChipRoutine()
        {
            Show(goalChip, 10f);
            yield return new WaitForSecondsRealtime(4.5f);
            Hide(goalChip);
        }

        IEnumerator Countdown()
        {
            countdownText.gameObject.SetActive(true);
            countdownText.text = "Старт!";
            var rt = countdownText.rectTransform;
            yield return UIAnim.Tween(0.9f, k =>
            {
                float s = k < 0.4f ? UIAnim.EaseOutBack(k / 0.4f) : 1f;
                rt.localScale = Vector3.one * Mathf.Max(0.01f, s);
                var c = countdownText.color; c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f; countdownText.color = c;
            }, t => t);
            countdownText.gameObject.SetActive(false);
        }

        void Update()
        {
            RefreshHint();
        }

        void RefreshHint()
        {
            string text = null; Sprite icon = null;
            if (_state == GameState.Ready) { text = "Подготовка AR-камеры…"; icon = theme.Icon("camera"); }
            else if (_state == GameState.Scanning)
            {
                if (!planes.HasHorizontalPlane) { text = "Наведите камеру на поверхность"; icon = theme.Icon("move"); }
                else { text = "Коснитесь экрана, чтобы разместить игровой мир"; icon = theme.Icon("plus"); }
            }
            bool visible = text != null && startup.Status != ARStatus.Unsupported && startup.Status != ARStatus.PermissionDenied && startup.Status != ARStatus.Error;
            if (visible && hintText.text != text) { hintText.text = text; hintIcon.sprite = icon; StartCoroutine(UIAnim.Pop(hintCard.transform, 0.3f)); }
            hintCard.alpha = Mathf.MoveTowards(hintCard.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            hintCard.blocksRaycasts = false;
        }

        // ---------------------------------------------------------------- AR-статус
        void OnARStatus(ARStatus s, string msg)
        {
            switch (s)
            {
                case ARStatus.Unsupported: ShowError("AR недоступно", msg, false); break;
                case ARStatus.PermissionDenied: ShowError("Нет доступа к камере", msg, true); break;
                case ARStatus.Error: ShowError("Не удалось запустить AR", msg, true); break;
                case ARStatus.TrackingLost: trackingText.text = msg; Show(trackingBanner, -20f); break;
                default: Hide(trackingBanner); break;
            }
        }

        void ShowError(string title, string text, bool retry)
        {
            errorTitle.text = title; errorText.text = text;
            errorRetry.gameObject.SetActive(retry);
            Show(errorPanel, 0f);
        }

        // ---------------------------------------------------------------- HUD
        void OnScore(int total, int collected, int delta)
        {
            scoreText.text = total.ToString();
            int goal = score.goal;
            progressText.text = $"Сокровища  {Mathf.Min(collected, goal)} / {goal}";
            float k = Mathf.Clamp01((float)collected / goal);
            progressFill.anchorMax = new Vector2(k, 1);
            progressFill.gameObject.SetActive(k > 0);
            if (delta > 0) StartCoroutine(UIAnim.Pop(scoreText.transform.parent, 0.25f));
        }

        void OnTick(float remaining)
        {
            timerText.text = GameTimer.Format(remaining);
            bool urgent = remaining <= 15f && _state == GameState.Playing;
            timerPill.color = urgent ? new Color(0.86f, 0.24f, 0.2f) : Color.white;
            timerText.color = urgent ? Color.white : Ink;
            timerPill.transform.Find("Icon").GetComponent<Image>().color = urgent ? Color.white : Teal;
            if (urgent) StartCoroutine(UIAnim.Pop(timerPill.transform, 0.2f));
        }

        void OnSound(bool on) => UIKit.SetIcon(soundButton, theme.Icon(on ? "sound_on" : "sound_off"));

        /// <summary>Всплывающие очки над собранным предметом.</summary>
        public void Popup(Vector3 worldPos, string text, CollectibleType type)
        {
            var sp = arCamera.WorldToScreenPoint(worldPos);
            if (sp.z < 0) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(popupLayer, sp, null, out var local);
            var t = UIKit.Text(popupLayer, "Popup", text, theme.bold, 72, type == CollectibleType.Crystal ? Crystal : Gold);
            t.rectTransform.sizeDelta = new Vector2(300, 100);
            t.rectTransform.anchoredPosition = local;
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.55f); o.effectDistance = new Vector2(3, -3);
            StartCoroutine(PopupRoutine(t, local));
        }

        IEnumerator PopupRoutine(Text t, Vector2 start)
        {
            yield return UIAnim.Tween(0.9f, k =>
            {
                t.rectTransform.anchoredPosition = start + Vector2.up * 160f * k;
                t.rectTransform.localScale = Vector3.one * (k < 0.25f ? UIAnim.EaseOutBack(k / 0.25f) : 1f);
                var c = t.color; c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f; t.color = c;
            }, x => x);
            Destroy(t.gameObject);
        }

        public void ShowWin(ScoreManager s, float timeLeft)
        {
            winScore.text = s.Score.ToString();
            winDetails.text = $"Сокровища: {s.Collected} / {s.goal}\nМонеты {s.Coins} · Кристаллы {s.Crystals} · Звёзды {s.Stars}\nБонус за завершение: +{s.completionBonus}\nОсталось времени: {GameTimer.Format(timeLeft)}";
            Hide(hud);
            Show(winPanel, 0f);
            StartCoroutine(UIAnim.Pop(winPanel.transform.GetChild(0), 0.45f));
        }

        public void ShowGameOver(ScoreManager s)
        {
            loseScore.text = s.Score.ToString();
            loseDetails.text = $"Собрано сокровищ: {s.Collected} из {s.goal}\nНе хватило: {Mathf.Max(0, s.goal - s.Collected)}";
            Hide(hud);
            Show(losePanel, 0f);
            StartCoroutine(UIAnim.Pop(losePanel.transform.GetChild(0), 0.45f));
        }

        // ================================================================ построение UI (Editor)
        public void Build(RectTransform safe, RectTransform full)
        {
            var T = theme;
            Color glass = new Color(1, 1, 1, 0.95f);

            // ---------- HUD
            var hudRt = UIKit.Rect("HUD", safe); UIKit.Stretch(hudRt);
            hud = UIKit.Group(hudRt.gameObject);
            var top = UIKit.HBand(UIKit.Rect("TopBar", hudRt), true, -24, 120, 28);
            pauseButton = UIKit.Button(top, "PauseButton", T.circle, glass, T.Icon("pause"), Ink, iconSize: 48);
            UIKit.Place((RectTransform)pauseButton.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(116, 116));
            soundButton = UIKit.Button(top, "SoundButton", T.circle, glass, T.Icon("sound_on"), Ink, iconSize: 52);
            UIKit.Place((RectTransform)soundButton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(116, 116));

            var scorePill = UIKit.Image(top, "ScorePill", T.rr40, glass);
            UIKit.Place(scorePill.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(300, 104));
            var star = UIKit.Image(scorePill.transform, "Icon", T.Icon("star"), Gold);
            UIKit.Place(star.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(60, 60));
            scoreText = UIKit.Text(scorePill.transform, "Score", "0", T.bold, 54, Ink, TextAnchor.MiddleLeft);
            UIKit.Stretch(scoreText.rectTransform, 100, 0, 16, 0);

            timerPill = UIKit.Image(top, "TimerPill", T.rr40, Color.white);
            UIKit.Place(timerPill.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(270, 104));
            var clock = UIKit.Image(timerPill.transform, "Icon", T.Icon("clock"), Teal);
            UIKit.Place(clock.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(56, 56));
            timerText = UIKit.Text(timerPill.transform, "Time", "01:30", T.bold, 50, Ink, TextAnchor.MiddleLeft);
            UIKit.Stretch(timerText.rectTransform, 94, 0, 12, 0);

            var bar = UIKit.Image(hudRt, "Progress", T.rr40, new Color(1, 1, 1, 0.92f));
            UIKit.Place(bar.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -166), new Vector2(700, 70));
            var fillHolder = UIKit.Rect("FillArea", bar.transform); UIKit.Stretch(fillHolder, 8, 8, 8, 8);
            var fill = UIKit.Image(fillHolder, "Fill", T.rr40, new Color(0.22f, 0.78f, 0.55f));
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0.06f, 1);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            progressFill = fill.rectTransform;
            fill.gameObject.SetActive(false);
            progressText = UIKit.Text(bar.transform, "Text", "Сокровища  0 / 10", T.bold, 32, Ink);
            UIKit.Stretch(progressText.rectTransform);

            var goal = UIKit.Image(hudRt, "GoalChip", T.rr40, new Color(0.05f, 0.16f, 0.2f, 0.85f));
            UIKit.Place(goal.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -256), new Vector2(860, 86));
            goalChip = UIKit.Group(goal.gameObject);
            var gt = UIKit.Text(goal.transform, "Text", "Соберите 10 сокровищ за 90 секунд", T.bold, 34, Color.white);
            UIKit.Stretch(gt.rectTransform);

            var pl = UIKit.Rect("Popups", full); UIKit.Stretch(pl); popupLayer = pl;
            countdownText = UIKit.Text(full, "Countdown", "Старт!", T.bold, 150, Gold);
            UIKit.Place(countdownText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(900, 220));
            var co = countdownText.gameObject.AddComponent<Outline>(); co.effectColor = new Color(0.25f, 0.15f, 0f, 0.8f); co.effectDistance = new Vector2(5, -5);

            // ---------- подсказка и баннер
            var hint = UIKit.Image(safe, "HintCard", T.rr40, new Color(0.05f, 0.16f, 0.2f, 0.88f));
            UIKit.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(960, 130));
            hintCard = UIKit.Group(hint.gameObject);
            hintIcon = UIKit.Image(hint.transform, "Icon", T.Icon("move"), Gold);
            UIKit.Place(hintIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(56, 56));
            hintText = UIKit.Text(hint.transform, "Text", "", T.bold, 34, Color.white, TextAnchor.MiddleLeft);
            UIKit.Stretch(hintText.rectTransform, 116, 0, 30, 0);

            var banner = UIKit.Image(safe, "TrackingBanner", T.rr40, new Color(0.55f, 0.18f, 0.12f, 0.92f));
            UIKit.Place(banner.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -350), new Vector2(940, 104));
            trackingBanner = UIKit.Group(banner.gameObject);
            trackingText = UIKit.Text(banner.transform, "Text", "", T.bold, 30, Color.white);
            UIKit.Stretch(trackingText.rectTransform, 30, 0, 30, 0);

            // ---------- панель размещения
            var pp = UIKit.Image(safe, "PlacementPanel", T.rr40, glass, true);
            UIKit.Place(pp.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1000, 360));
            placementPanel = UIKit.Group(pp.gameObject);
            var ppt = UIKit.Text(pp.transform, "Title", "Игровой мир размещён!", T.bold, 50, Ink);
            UIKit.Place(ppt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(940, 64));
            var pps = UIKit.Text(pp.transform, "Sub", "Двумя пальцами — масштаб и поворот острова", T.regular, 30, new Color(0.25f, 0.33f, 0.36f));
            UIKit.Place(pps.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -102), new Vector2(940, 44));
            replaceButton = UIKit.Button(pp.transform, "Replace", T.rr40, new Color(0.9f, 0.95f, 0.95f), T.Icon("restart"), Ink, "Переставить", T.bold, 34, 44);
            UIKit.Place((RectTransform)replaceButton.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(36, 36), new Vector2(380, 132));
            startButton = UIKit.Button(pp.transform, "StartGame", T.rr40, Gold, T.Icon("play"), GoldDark, "Начать игру", T.bold, 42, 48);
            UIKit.Place((RectTransform)startButton.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 36), new Vector2(530, 132));

            // ---------- модальные окна
            CanvasGroup Modal(string name, out RectTransform card, float h, Color? cardColor = null)
            {
                var dim = UIKit.Image(full, name, null, new Color(0.02f, 0.08f, 0.1f, 0.6f), true);
                UIKit.Stretch(dim.rectTransform);
                var c = UIKit.Image(dim.transform, "Card", T.rr40, cardColor ?? Color.white, true);
                UIKit.Place(c.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, h));
                card = c.rectTransform;
                return UIKit.Group(dim.gameObject);
            }
            Button Big(Transform parent, string n, string label, string icon, Color bg, Color fg, float y)
            {
                var b = UIKit.Button(parent, n, T.rr40, bg, T.Icon(icon), fg, label, T.bold, 40, 48);
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, y), new Vector2(760, 128));
                return b;
            }

            pausePanel = Modal("PausePanel", out var pc, 760);
            var ptl = UIKit.Text(pc, "Title", "Пауза", T.bold, 80, Ink);
            UIKit.Place(ptl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(800, 110));
            resumeButton = Big(pc, "Resume", "Продолжить", "play", Gold, GoldDark, 360);
            pauseRestartButton = Big(pc, "Restart", "Начать заново", "restart", new Color(0.9f, 0.95f, 0.95f), Ink, 210);
            pauseExitButton = Big(pc, "Exit", "Выйти в меню", "home", new Color(0.9f, 0.95f, 0.95f), Ink, 60);

            winPanel = Modal("WinPanel", out var wc, 1180);
            var wIcon = UIKit.Image(wc, "Chest", T.Icon("chest"), Gold);
            UIKit.Place(wIcon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(150, 150));
            var wt = UIKit.Text(wc, "Title", "Победа!", T.bold, 96, Teal);
            UIKit.Place(wt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -210), new Vector2(800, 120));
            var wl = UIKit.Text(wc, "Label", "Итоговый счёт", T.bold, 34, new Color(0.3f, 0.38f, 0.42f));
            UIKit.Place(wl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -340), new Vector2(800, 50));
            winScore = UIKit.Text(wc, "Score", "0", T.bold, 130, GoldDark);
            UIKit.Place(winScore.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -390), new Vector2(800, 150));
            winDetails = UIKit.Text(wc, "Details", "", T.regular, 32, Ink);
            UIKit.Place(winDetails.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -560), new Vector2(820, 220));
            winRestartButton = Big(wc, "Again", "Играть снова", "restart", Gold, GoldDark, 200);
            winExitButton = Big(wc, "Menu", "В меню", "home", new Color(0.9f, 0.95f, 0.95f), Ink, 50);

            losePanel = Modal("GameOverPanel", out var lc, 1000);
            var lIcon = UIKit.Image(lc, "Clock", T.Icon("clock"), new Color(0.86f, 0.24f, 0.2f));
            UIKit.Place(lIcon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(140, 140));
            var lt = UIKit.Text(lc, "Title", "Время вышло", T.bold, 84, Ink);
            UIKit.Place(lt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(820, 110));
            var lsub = UIKit.Text(lc, "GameOver", "Попробуйте ещё раз — у вас получится!", T.bold, 32, new Color(0.78f, 0.22f, 0.18f));
            UIKit.Place(lsub.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(800, 50));
            loseScore = UIKit.Text(lc, "Score", "0", T.bold, 110, Ink);
            UIKit.Place(loseScore.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -350), new Vector2(800, 130));
            loseDetails = UIKit.Text(lc, "Details", "", T.regular, 32, Ink);
            UIKit.Place(loseDetails.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -490), new Vector2(820, 120));
            loseRestartButton = Big(lc, "Retry", "Повторить", "restart", Gold, GoldDark, 200);
            loseExitButton = Big(lc, "Menu", "В меню", "home", new Color(0.9f, 0.95f, 0.95f), Ink, 50);

            errorPanel = Modal("ErrorPanel", out var ec, 820);
            var eIcon = UIKit.Image(ec, "Icon", T.Icon("info"), Teal);
            UIKit.Place(eIcon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(130, 130));
            errorTitle = UIKit.Text(ec, "Title", "AR недоступно", T.bold, 60, Ink);
            UIKit.Place(errorTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(820, 80));
            errorText = UIKit.Text(ec, "Text", "", T.regular, 34, Ink);
            UIKit.Place(errorText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -290), new Vector2(800, 200));
            errorRetry = Big(ec, "Retry", "Повторить", "restart", Gold, GoldDark, 200);
            errorBack = Big(ec, "Back", "В меню", "home", new Color(0.9f, 0.95f, 0.95f), Ink, 50);
        }
    }
}
