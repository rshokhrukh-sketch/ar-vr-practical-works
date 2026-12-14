using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARPractice.Common
{
    /// <summary>
    /// Управление обнаружением горизонтальных плоскостей (ARPlaneManager):
    /// режим Horizontal, счётчик найденных плоскостей, событие первой плоскости,
    /// показ/скрытие визуализации плоскостей.
    /// </summary>
    [RequireComponent(typeof(ARPlaneManager))]
    public class ARPlaneController : MonoBehaviour
    {
        public ARPlaneManager planeManager;
        public bool planesVisible = true;

        public int HorizontalPlaneCount { get; private set; }
        public bool HasHorizontalPlane => HorizontalPlaneCount > 0;
        public event Action FirstPlaneDetected;
        bool _notified;

        void Awake()
        {
            if (planeManager == null) planeManager = GetComponent<ARPlaneManager>();
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        }

        void OnEnable() => planeManager.trackablesChanged.AddListener(OnPlanesChanged);
        void OnDisable() => planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);

        void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
        {
            foreach (var p in args.added) ApplyVisibility(p);
            Recount();
        }

        void Recount()
        {
            int n = 0;
            foreach (var p in planeManager.trackables)
                if (p.alignment == PlaneAlignment.HorizontalUp && p.trackingState == TrackingState.Tracking && p.subsumedBy == null)
                    n++;
            HorizontalPlaneCount = n;
            if (n > 0 && !_notified)
            {
                _notified = true;
                FirstPlaneDetected?.Invoke();
            }
        }

        void Update()
        {
            // trackingState плоскостей меняется без событий — пересчитываем раз в несколько кадров
            if (Time.frameCount % 15 == 0) Recount();
        }

        public void SetVisible(bool visible)
        {
            planesVisible = visible;
            foreach (var p in planeManager.trackables) ApplyVisibility(p);
        }

        /// <summary>Остановить/возобновить поиск новых плоскостей (уже найденные сохраняются).</summary>
        public void SetDetection(bool enabled)
        {
            planeManager.requestedDetectionMode = enabled ? PlaneDetectionMode.Horizontal : PlaneDetectionMode.None;
        }

        void ApplyVisibility(ARPlane p)
        {
            foreach (var r in p.GetComponentsInChildren<Renderer>()) r.enabled = planesVisible;
        }

        public void ResetNotification() => _notified = HasHorizontalPlane;
    }
}
