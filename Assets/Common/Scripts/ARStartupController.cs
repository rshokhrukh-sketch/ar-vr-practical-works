using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace ARPractice.Common
{
    /// <summary>Сводное состояние AR для интерфейса.</summary>
    public enum ARStatus
    {
        RequestingPermission,
        PermissionDenied,
        CheckingSupport,
        Installing,
        Unsupported,
        Starting,
        Tracking,
        TrackingLost,
        Error
    }

    /// <summary>
    /// Общий для обоих приложений запуск AR:
    /// 1) запрос разрешения камеры; 2) проверка поддержки ARCore (ARSession.CheckAvailability);
    /// 3) установка/обновление сервисов Google Play для AR при необходимости (ARSession.Install);
    /// 4) включение ARSession; 5) мониторинг отслеживания (tracking) и сообщения о его потере.
    /// Компонент ARSession в сцене изначально выключен — включается только после всех проверок.
    /// </summary>
    public class ARStartupController : MonoBehaviour
    {
        public ARSession session;
        public bool autoStart = true;

        public ARStatus Status { get; private set; } = ARStatus.CheckingSupport;
        public string Message { get; private set; } = "";
        public bool IsTracking => Status == ARStatus.Tracking;
        public event Action<ARStatus, string> StatusChanged;

        bool _started;
        bool _wasTracking;
        float _lostSince = -1f;

        void Awake()
        {
            if (session == null) session = FindFirstObjectByType<ARSession>(FindObjectsInactive.Include);
            if (session != null) session.enabled = false;
        }

        void OnEnable() => ARSession.stateChanged += OnSessionStateChanged;
        void OnDisable() => ARSession.stateChanged -= OnSessionStateChanged;

        void Start()
        {
            if (autoStart) Begin();
        }

        /// <summary>Запустить (или перезапустить после ошибки) процедуру инициализации AR.</summary>
        public void Begin()
        {
            StopAllCoroutines();
            StartCoroutine(StartupRoutine());
        }

        IEnumerator StartupRoutine()
        {
            // 1. Разрешение камеры
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                SetStatus(ARStatus.RequestingPermission, "Разрешите доступ к камере, чтобы запустить AR");
                bool? granted = null;
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => granted = true;
                callbacks.PermissionDenied += _ => granted = false;
#pragma warning disable CS0618
                callbacks.PermissionDeniedAndDontAskAgain += _ => granted = false;
#pragma warning restore CS0618
                Permission.RequestUserPermission(Permission.Camera, callbacks);
                while (granted == null) yield return null;
                if (granted == false)
                {
                    SetStatus(ARStatus.PermissionDenied, "Без доступа к камере AR не работает. Разрешите его в настройках телефона.");
                    yield break;
                }
            }
#endif
            // 2. Проверка поддержки AR на устройстве
            SetStatus(ARStatus.CheckingSupport, "Проверяем поддержку AR…");
            if (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
                yield return ARSession.CheckAvailability();

            if (ARSession.state == ARSessionState.Unsupported)
            {
                SetStatus(ARStatus.Unsupported, "Это устройство не поддерживает ARCore (Google Play Services for AR).");
                yield break;
            }

            // 3. Установка / обновление Google Play Services for AR
            if (ARSession.state == ARSessionState.NeedsInstall)
            {
                SetStatus(ARStatus.Installing, "Требуется установить сервисы Google Play для AR…");
                yield return ARSession.Install();
                if (ARSession.state == ARSessionState.NeedsInstall || ARSession.state == ARSessionState.Unsupported)
                {
                    SetStatus(ARStatus.Error, "Сервисы Google Play для AR не установлены. Установите их и повторите.");
                    yield break;
                }
            }

            // 4. Запуск AR-сессии
            SetStatus(ARStatus.Starting, "Запуск камеры…");
            if (session != null) session.enabled = true;
            _started = true;
        }

        void OnSessionStateChanged(ARSessionStateChangedEventArgs args)
        {
            if (!_started) return;
            if (args.state == ARSessionState.Unsupported)
                SetStatus(ARStatus.Unsupported, "Это устройство не поддерживает ARCore.");
        }

        void Update()
        {
            if (!_started || Status == ARStatus.Unsupported || Status == ARStatus.Error) return;

            bool tracking = ARSession.state == ARSessionState.SessionTracking &&
                            ARSession.notTrackingReason == NotTrackingReason.None;
            if (tracking)
            {
                _lostSince = -1f;
                _wasTracking = true;
                if (Status != ARStatus.Tracking) SetStatus(ARStatus.Tracking, "");
                return;
            }

            // Небольшая задержка, чтобы не мигать сообщением при кратких сбоях
            if (_lostSince < 0f) _lostSince = Time.unscaledTime;
            if (Time.unscaledTime - _lostSince < 0.6f) return;

            if (_wasTracking)
            {
                string msg = ReasonText(ARSession.notTrackingReason);
                if (Status != ARStatus.TrackingLost || Message != msg) SetStatus(ARStatus.TrackingLost, msg);
            }
            else if (Status != ARStatus.Starting)
            {
                SetStatus(ARStatus.Starting, "Запуск камеры…");
            }
        }

        static string ReasonText(NotTrackingReason r)
        {
            switch (r)
            {
                case NotTrackingReason.InsufficientLight: return "Недостаточно света — включите освещение";
                case NotTrackingReason.InsufficientFeatures: return "Мало деталей в кадре — наведите на текстурную поверхность";
                case NotTrackingReason.ExcessiveMotion: return "Слишком быстрое движение — ведите телефон плавнее";
                case NotTrackingReason.Relocalizing: return "Восстанавливаем отслеживание…";
                case NotTrackingReason.Initializing: return "Инициализация отслеживания…";
                case NotTrackingReason.CameraUnavailable: return "Камера недоступна";
                default: return "Отслеживание потеряно — медленно поводите телефоном";
            }
        }

        void SetStatus(ARStatus s, string msg)
        {
            Status = s;
            Message = msg;
            Debug.Log($"[AR] {s}: {msg}");
            StatusChanged?.Invoke(s, msg);
        }

        /// <summary>Открыть системные настройки приложения (если доступ к камере запрещён навсегда).</summary>
        public void OpenAppSettings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                string pkg = activity.Call<string>("getPackageName");
                using var uriClass = new AndroidJavaClass("android.net.Uri");
                using var uri = uriClass.CallStatic<AndroidJavaObject>("fromParts", "package", pkg, null);
                using var intent = new AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS", uri);
                intent.Call<AndroidJavaObject>("addFlags", 0x10000000);
                activity.Call("startActivity", intent);
            }
            catch (Exception e) { Debug.LogWarning(e); }
#endif
        }
    }
}
