using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARPractice.Common
{
    /// <summary>
    /// Прицел (reticle): каждый кадр выполняет AR Raycast из центра экрана в найденные
    /// плоскости и ставит индикатор в точку пересечения. Используется как подсказка,
    /// куда будет размещён объект, и как позиция «призрачного» превью.
    /// </summary>
    public class ARReticle : MonoBehaviour
    {
        public ARRaycastManager raycastManager;
        public Camera arCamera;
        public Transform visual;
        public float smoothing = 18f;

        public bool HasHit { get; private set; }
        public Pose HitPose { get; private set; }
        public ARPlane HitPlane { get; private set; }

        static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();
        bool _hidden;

        public void SetHidden(bool hidden)
        {
            _hidden = hidden;
            if (visual != null) visual.gameObject.SetActive(!hidden && HasHit);
        }

        void Update()
        {
            if (raycastManager == null || arCamera == null) return;
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            HasHit = Raycast(raycastManager, center, out var hit);
            if (HasHit)
            {
                var pose = hit.pose;
                HitPlane = hit.trackable as ARPlane;
                // поворот индикатора — «лицом» к пользователю, по нормали плоскости
                var fwd = Vector3.ProjectOnPlane(arCamera.transform.forward, Vector3.up);
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                pose.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                if (visual != null && visual.gameObject.activeSelf)
                {
                    float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
                    pose.position = Vector3.Lerp(visual.position, pose.position, k);
                }
                HitPose = pose;
                if (visual != null)
                {
                    visual.SetPositionAndRotation(pose.position, pose.rotation);
                    if (!_hidden && !visual.gameObject.activeSelf) visual.gameObject.SetActive(true);
                }
            }
            else
            {
                HitPlane = null;
                if (visual != null && visual.gameObject.activeSelf) visual.gameObject.SetActive(false);
            }
        }

        /// <summary>AR Raycast в горизонтальные плоскости (внутри их полигона).</summary>
        public static bool Raycast(ARRaycastManager mgr, Vector2 screenPoint, out ARRaycastHit result)
        {
            result = default;
            if (mgr == null || !mgr.Raycast(screenPoint, Hits, TrackableType.PlaneWithinPolygon)) return false;
            foreach (var h in Hits)
            {
                if (h.trackable is ARPlane p && p.alignment != PlaneAlignment.HorizontalUp) continue;
                result = h;
                return true;
            }
            return false;
        }
    }
}
