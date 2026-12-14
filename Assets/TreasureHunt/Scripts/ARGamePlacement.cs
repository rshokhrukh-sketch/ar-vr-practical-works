using System;
using System.Collections;
using ARPractice.Common;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace TreasureHunt
{
    /// <summary>
    /// Размещение игрового мира: касание найденной горизонтальной плоскости → AR Raycast →
    /// остров появляется в точке попадания и закрепляется ARAnchor, поэтому устойчиво держится
    /// относительно реального помещения. До старта игры мир можно масштабировать и вращать
    /// двумя пальцами.
    /// </summary>
    public class ARGamePlacement : MonoBehaviour
    {
        public ARRaycastManager raycastManager;
        public ARReticle reticle;
        public ARPlaneController planes;
        public Camera arCamera;
        public GestureInput gestures;
        public IslandWorld worldPrefab;
        public float minScale = 0.5f, maxScale = 2.5f;

        public IslandWorld World { get; private set; }
        public bool AllowAdjust { get; set; }
        public event Action<IslandWorld> Placed;

        ARAnchor _anchor;
        float _scale = 1f;

        void OnEnable() => gestures.Pinched += OnPinch;
        void OnDisable() => gestures.Pinched -= OnPinch;

        public bool TryPlace(Vector2 screenPos)
        {
            if (World != null) return false;
            Pose pose;
            if (ARReticle.Raycast(raycastManager, screenPos, out var hit)) pose = hit.pose;
            else if (reticle.HasHit) pose = reticle.HitPose;
            else return false;

            var toCam = arCamera.transform.position - pose.position; toCam.y = 0;
            var rot = toCam.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(toCam.normalized) : Quaternion.identity;

            var anchorGO = new GameObject("WorldAnchor");
            anchorGO.transform.SetPositionAndRotation(pose.position, rot);
            _anchor = anchorGO.AddComponent<ARAnchor>();

            World = Instantiate(worldPrefab, anchorGO.transform);
            World.transform.localPosition = Vector3.zero;
            World.transform.localRotation = Quaternion.identity;
            // масштаб по умолчанию зависит от расстояния до поверхности: на столе — компактнее
            float dist = Vector3.Distance(arCamera.transform.position, pose.position);
            _scale = Mathf.Clamp(dist * 0.9f, 0.8f, 1.6f);
            StartCoroutine(Appear(World.transform, _scale));

            planes.SetVisible(false);
            reticle.SetHidden(true);
            Placed?.Invoke(World);
            return true;
        }

        IEnumerator Appear(Transform t, float target)
        {
            float k = 0;
            while (k < 1f)
            {
                k += Time.unscaledDeltaTime / 0.6f;
                float e = UIAnim.EaseOutBack(Mathf.Clamp01(k));
                t.localScale = Vector3.one * target * e;
                t.localPosition = Vector3.up * (1f - Mathf.Clamp01(k)) * -0.05f;
                yield return null;
            }
            t.localScale = Vector3.one * target;
            t.localPosition = Vector3.zero;
        }

        void OnPinch(float scale, float twist, Vector2 center)
        {
            if (World == null || !AllowAdjust) return;
            _scale = Mathf.Clamp(_scale * scale, minScale, maxScale);
            World.transform.localScale = Vector3.one * _scale;
            World.transform.Rotate(Vector3.up, -twist, Space.World);
        }

        public void Remove()
        {
            if (World != null) Destroy(World.gameObject);
            if (_anchor != null) Destroy(_anchor.gameObject);
            World = null;
            _anchor = null;
            planes.SetVisible(true);
            reticle.SetHidden(false);
        }

    }
}
