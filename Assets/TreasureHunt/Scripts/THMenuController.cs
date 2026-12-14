using System.Collections;
using ARPractice.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TreasureHunt
{
    /// <summary>
    /// Стартовые экраны AR Treasure Hunt: Splash (логотип + анимация) → Главное меню
    /// («Играть», «Правила», звук) на фоне живой 3D-сцены с островом и роботом.
    /// </summary>
    public class THMenuController : MonoBehaviour
    {
        public UITheme theme;
        public ScreenFader fader;
        public string gameScene = "TH_Game";

        public CanvasGroup splash, menu, rules;
        public RectTransform splashLogo, splashTitle;
        public Button playButton, rulesButton, soundButton, rulesClose, rulesPlay;
        public RectTransform titleBlock;

        static bool _splashShown;

        void Awake()
        {
            playButton.onClick.AddListener(Play);
            rulesPlay.onClick.AddListener(Play);
            rulesButton.onClick.AddListener(() => { AudioManager.Instance?.Play(Sfx.Tap); StartCoroutine(UIAnim.Show(rules, 0.26f, 40f)); });
            rulesClose.onClick.AddListener(() => StartCoroutine(UIAnim.Hide(rules, 0.18f)));
            soundButton.onClick.AddListener(() => AudioManager.Instance?.Toggle());
            foreach (var g in new[] { splash, menu, rules }) { g.alpha = 0; g.blocksRaycasts = false; g.gameObject.SetActive(false); }
        }

        void OnEnable() => AudioManager.SoundChanged += OnSound;
        void OnDisable() => AudioManager.SoundChanged -= OnSound;
        void OnSound(bool on) => UIKit.SetIcon(soundButton, theme.Icon(on ? "sound_on" : "sound_off"));

        IEnumerator Start()
        {
            OnSound(AudioManager.SoundOn);
            AudioManager.Instance?.PlayMusic();
            if (!_splashShown)
            {
                _splashShown = true;
                yield return Splash();
            }
            yield return UIAnim.Show(menu, 0.4f, 40f);
        }

        IEnumerator Splash()
        {
            splash.gameObject.SetActive(true);
            splash.alpha = 1; splash.blocksRaycasts = true;
            var tg = UIKit.Group(splashTitle.gameObject); tg.alpha = 0;
            splashLogo.localScale = Vector3.zero;
            // логотип «выпрыгивает» с отскоком и покачивается, затем появляется название
            yield return UIAnim.Tween(0.6f, k => splashLogo.localScale = Vector3.one * UIAnim.EaseOutBack(k), t => t);
            StartCoroutine(UIAnim.Tween(1.2f, k => splashLogo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 3f) * 6f * (1 - k)), t => t));
            var p = splashTitle.anchoredPosition;
            yield return UIAnim.Tween(0.5f, k => { tg.alpha = k; splashTitle.anchoredPosition = p + Vector2.down * 40 * (1 - k); });
            yield return new WaitForSecondsRealtime(0.9f);
            yield return UIAnim.Hide(splash, 0.35f);
        }

        void Play()
        {
            AudioManager.Instance?.Play(Sfx.Tap);
            fader.LoadScene(gameScene);
        }

        void Update()
        {
            if (titleBlock != null)
                titleBlock.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 1.4f) * 1.5f);
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (rules.gameObject.activeSelf && rules.interactable) StartCoroutine(UIAnim.Hide(rules, 0.18f));
                else Application.Quit();
            }
        }

        // ================================================================ построение UI (Editor)
        public void Build(RectTransform full)
        {
            var T = theme;
            var Ink = GameUIManager.Ink; var Gold = GameUIManager.Gold; var GoldDark = GameUIManager.GoldDark; var Teal = GameUIManager.Teal;

            // ---------- MENU
            var mRt = UIKit.Rect("Menu", full); UIKit.Stretch(mRt);
            menu = UIKit.Group(mRt.gameObject);
            var safe = UIKit.Rect("Safe", mRt); UIKit.Stretch(safe); safe.gameObject.AddComponent<SafeAreaFitter>();

            soundButton = UIKit.Button(safe, "Sound", T.circle, new Color(1, 1, 1, 0.92f), T.Icon("sound_on"), Ink, iconSize: 52);
            UIKit.Place((RectTransform)soundButton.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -36), new Vector2(116, 116));

            titleBlock = UIKit.Rect("TitleBlock", safe);
            UIKit.Place(titleBlock, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(1000, 330));
            var chip = UIKit.Image(titleBlock, "ARChip", T.rr40, Teal);
            UIKit.Place(chip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(150, 70));
            var chipT = UIKit.Text(chip.transform, "Text", "AR", T.bold, 44, Color.white); UIKit.Stretch(chipT.rectTransform);
            var t1 = UIKit.Text(titleBlock, "Treasure", "TREASURE", T.bold, 150, Gold);
            UIKit.Place(t1.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(1000, 160));
            var o1 = t1.gameObject.AddComponent<Outline>(); o1.effectColor = new Color(0.35f, 0.2f, 0f, 1f); o1.effectDistance = new Vector2(6, -7);
            var t2 = UIKit.Text(titleBlock, "Hunt", "HUNT", T.bold, 150, Color.white);
            UIKit.Place(t2.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -205), new Vector2(1000, 160));
            var o2 = t2.gameObject.AddComponent<Outline>(); o2.effectColor = new Color(0.02f, 0.3f, 0.3f, 1f); o2.effectDistance = new Vector2(6, -7);
            var sub = UIKit.Text(safe, "Subtitle", "Найди сокровища прямо на своём столе", T.bold, 36, Ink);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -560), new Vector2(940, 60));

            playButton = UIKit.Button(safe, "Play", T.rr40, Gold, T.Icon("play"), GoldDark, "Играть", T.bold, 60, 64);
            UIKit.Place((RectTransform)playButton.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(760, 170));
            var pulse = playButton.gameObject.AddComponent<SimpleMotion>(); pulse.pulseAmplitude = 0.025f; pulse.pulseFrequency = 0.9f; pulse.unscaledTime = true; pulse.randomPhase = false;
            rulesButton = UIKit.Button(safe, "Rules", T.rr40, new Color(1, 1, 1, 0.94f), T.Icon("info"), Ink, "Правила", T.bold, 46, 54);
            UIKit.Place((RectTransform)rulesButton.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(760, 130));

            // ---------- RULES
            var dim = UIKit.Image(full, "Rules", null, new Color(0.02f, 0.08f, 0.1f, 0.6f), true);
            UIKit.Stretch(dim.rectTransform);
            rules = UIKit.Group(dim.gameObject);
            var card = UIKit.Image(dim.transform, "Card", T.rr40, Color.white, true);
            UIKit.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940, 1420));
            var rt = UIKit.Text(card.transform, "Title", "Правила", T.bold, 76, Ink);
            UIKit.Place(rt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(800, 100));
            rulesClose = UIKit.Button(card.transform, "Close", T.circle, new Color(0.92f, 0.96f, 0.96f), T.Icon("close"), Ink, iconSize: 40);
            UIKit.Place((RectTransform)rulesClose.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(100, 100));
            var goal = UIKit.Text(card.transform, "Goal", "Цель: соберите 10 сокровищ за 90 секунд", T.bold, 38, Teal);
            UIKit.Place(goal.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(840, 110));
            string[,] rows =
            {
                { "move", "Наведите камеру на стол или пол и коснитесь экрана — появится остров" },
                { "coin", "Золотая монета  +10" },
                { "gem", "Зелёный кристалл  +25" },
                { "star", "Золотая звезда  +50" },
                { "chest", "Сундук за победу  +100" },
                { "pause", "Пауза — кнопка в левом верхнем углу" },
            };
            Color[] tints = { Teal, Gold, GameUIManager.Crystal, Gold, Gold, Teal };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                var row = UIKit.Image(card.transform, "Row" + i, T.rr24, new Color(0.94f, 0.97f, 0.97f));
                UIKit.Place(row.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -280 - i * 128), new Vector2(840, 112));
                var ic = UIKit.Image(row.transform, "Icon", T.Icon(rows[i, 0]), tints[i]);
                UIKit.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(64, 64));
                var tx = UIKit.Text(row.transform, "Text", rows[i, 1], T.bold, 32, Ink, TextAnchor.MiddleLeft);
                UIKit.Stretch(tx.rectTransform, 116, 0, 20, 0);
            }
            var hint = UIKit.Text(card.transform, "Tap", "Касайтесь предметов — робот подъедет и соберёт их", T.regular, 30, new Color(0.25f, 0.33f, 0.36f));
            UIKit.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 196), new Vector2(840, 80));
            rulesPlay = UIKit.Button(card.transform, "Play", T.rr40, Gold, T.Icon("play"), GoldDark, "Играть", T.bold, 46, 52);
            UIKit.Place((RectTransform)rulesPlay.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(760, 130));

            // ---------- SPLASH
            var sRt = UIKit.Rect("Splash", full); UIKit.Stretch(sRt);
            splash = UIKit.Group(sRt.gameObject);
            var bg = UIKit.Image(sRt, "Bg", null, new Color(0.07f, 0.55f, 0.55f), true); UIKit.Stretch(bg.rectTransform);
            var glow = UIKit.Image(sRt, "Glow", T.glow, new Color(1f, 0.9f, 0.5f, 0.5f));
            UIKit.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(900, 900));
            var mask = UIKit.Image(sRt, "Logo", T.rr40, Color.white);
            UIKit.Place(mask.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(360, 360));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var art = UIKit.Image(mask.transform, "Art", T.icons.Find(s => s != null && s.name == "treasure_icon"), Color.white);
            UIKit.Stretch(art.rectTransform);
            splashLogo = mask.rectTransform;
            var st = UIKit.Text(sRt, "Title", "AR TREASURE HUNT", T.bold, 84, Color.white);
            UIKit.Place(st.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(1000, 110));
            var so = st.gameObject.AddComponent<Outline>(); so.effectColor = new Color(0.02f, 0.25f, 0.25f, 1f); so.effectDistance = new Vector2(4, -5);
            splashTitle = st.rectTransform;
        }
    }
}
