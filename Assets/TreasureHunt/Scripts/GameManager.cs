using System.Collections;
using ARPractice.Common;
using UnityEngine;

namespace TreasureHunt
{
    /// <summary>
    /// Главный координатор игры: связывает AR-запуск, размещение мира, сбор предметов,
    /// очки, таймер, звук и интерфейс; управляет переходами состояний
    /// READY → SCANNING → PLACEMENT → PLAYING ⇄ PAUSED → WIN / GAME OVER → (повтор).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public GameStateController state;
        public ARStartupController startup;
        public ARPlaneController planes;
        public ARGamePlacement placement;
        public ARGameController gameController;
        public ScoreManager score;
        public GameTimer timer;
        public CollectibleManager collectibles;
        public GameUIManager ui;
        public ScreenFader fader;
        public string menuScene = "TH_Menu";

        IslandWorld _world;
        Coroutine _winRoutine;
        int _attempt;

        void OnEnable()
        {
            startup.StatusChanged += OnARStatus;
            placement.Placed += OnWorldPlaced;
            gameController.TapEmpty += OnTapEmpty;
            collectibles.ItemCollected += OnItemCollected;
            timer.Expired += OnTimeUp;
            state.Changed += OnStateChanged;
        }

        void OnDisable()
        {
            startup.StatusChanged -= OnARStatus;
            placement.Placed -= OnWorldPlaced;
            gameController.TapEmpty -= OnTapEmpty;
            collectibles.ItemCollected -= OnItemCollected;
            timer.Expired -= OnTimeUp;
            state.Changed -= OnStateChanged;
            Time.timeScale = 1f;
        }

        void Start()
        {
            Time.timeScale = 1f;
            score.ResetScore();
            timer.ResetTimer();
            ui.OnStateChanged(GameState.Ready, GameState.Ready);
        }

        void OnStateChanged(GameState prev, GameState next) => ui.OnStateChanged(prev, next);

        // ---------------------------------------------------------------- AR
        void OnARStatus(ARStatus s, string msg)
        {
            if ((s == ARStatus.Starting || s == ARStatus.Tracking) && state.Is(GameState.Ready))
                state.TrySet(GameState.Scanning);
        }

        // в режиме SCANNING касание поверхности размещает мир
        void OnTapEmpty(Vector2 screenPos)
        {
            if (state.Is(GameState.Scanning) && planes.HasHorizontalPlane)
                placement.TryPlace(screenPos);
        }

        void OnWorldPlaced(IslandWorld world)
        {
            _world = world;
            collectibles.Bind(world.spawnPoints, world.itemsParent);
            gameController.Bind(world.player);
            world.player.Arrived += OnPlayerArrived;
            placement.AllowAdjust = true;
            // предпросмотр предметов сразу после размещения, ещё до старта
            collectibles.SpawnAll(_attempt);
            collectibles.SetCollidersEnabled(false);
            state.TrySet(GameState.Placement);
        }

        public void Replace()
        {
            if (!state.Is(GameState.Placement)) return;
            if (_world != null) _world.player.Arrived -= OnPlayerArrived;
            collectibles.Clear();
            placement.Remove();
            _world = null;
            state.TrySet(GameState.Scanning);
        }

        // ---------------------------------------------------------------- игра
        public void StartGame()
        {
            if (_world == null) return;
            Time.timeScale = 1f;
            if (_winRoutine != null) { StopCoroutine(_winRoutine); _winRoutine = null; }
            placement.AllowAdjust = false;
            _attempt++;
            _world.chest.HideInstant();
            _world.player.ResetToHome();
            collectibles.SpawnAll(_attempt);
            collectibles.SetCollidersEnabled(true);
            score.ResetScore();
            timer.ResetTimer();
            if (state.TrySet(GameState.Playing))
            {
                timer.StartTimer();
                AudioManager.Instance?.PlayMusic();
                AudioManager.Instance?.PauseMusic(false);
            }
        }

        void OnPlayerArrived(CollectibleItem item)
        {
            if (!state.Is(GameState.Playing) || item == null || item.IsCollected) return;
            item.Collect();
        }

        void OnItemCollected(CollectibleItem item)
        {
            if (!state.Is(GameState.Playing)) return;
            int pts = score.Add(item.type);
            AudioManager.Instance?.Play(item.type == CollectibleType.Coin ? Sfx.Coin : item.type == CollectibleType.Crystal ? Sfx.Crystal : Sfx.Bonus);
            ui.Popup(item.transform.position, $"+{pts}", item.type);
            if (score.GoalReached) Win();
        }

        void OnTimeUp()
        {
            if (!state.Is(GameState.Playing)) return;
            state.TrySet(GameState.GameOver);
            collectibles.SetCollidersEnabled(false);
            AudioManager.Instance?.StopMusic();
            AudioManager.Instance?.Play(Sfx.Lose);
            ui.ShowGameOver(score);
        }

        void Win()
        {
            timer.StopTimer();
            state.TrySet(GameState.Win);
            collectibles.SetCollidersEnabled(false);
            AudioManager.Instance?.StopMusic();
            _world.player.Celebrate();
            _winRoutine = StartCoroutine(WinRoutine());
        }

        IEnumerator WinRoutine()
        {
            // сундук появляется и открывается, начисляется бонус, затем экран победы
            _world.chest.transform.localPosition = _world.chestPoint.localPosition;
            yield return _world.chest.AppearAndOpen();
            score.AwardBonus();
            AudioManager.Instance?.Play(Sfx.Bonus);
            ui.Popup(_world.chest.transform.position + Vector3.up * 0.05f * _world.transform.lossyScale.x, $"+{score.completionBonus}", CollectibleType.Star);
            yield return new WaitForSeconds(0.9f);
            AudioManager.Instance?.Play(Sfx.Win);
            ui.ShowWin(score, timer.Remaining);
            _winRoutine = null;
        }

        public void Pause()
        {
            if (!state.Is(GameState.Playing)) return;
            state.TrySet(GameState.Paused);
            Time.timeScale = 0f;
            AudioManager.Instance?.PauseMusic(true);
        }

        public void Resume()
        {
            if (!state.Is(GameState.Paused)) return;
            Time.timeScale = 1f;
            state.TrySet(GameState.Playing);
            AudioManager.Instance?.PauseMusic(false);
        }

        public void Restart() => StartGame();

        public void ExitToMenu()
        {
            Time.timeScale = 1f;
            fader.LoadScene(menuScene);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (state.Is(GameState.Playing)) Pause();
            else if (state.Is(GameState.Paused)) Resume();
            else ExitToMenu();
        }
    }
}
