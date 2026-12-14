using System;
using System.Collections;
using System.Collections.Generic;
using ARPractice.Common;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace Roomify
{
    /// <summary>
    /// Размещение предметов: «призрачное» превью выбранной модели в точке прицела,
    /// установка по касанию в точку AR Raycast, закрепление через ARAnchor,
    /// учёт всех размещённых объектов (несколько одновременно), удаление и очистка сцены.
    /// </summary>
    public class ARPlacementManager : MonoBehaviour
    {
        public ARRaycastManager raycastManager;
        public ARReticle reticle;
        public Camera arCamera;
        public ARCatalogData catalog;
        public Material ghostMaterial;
        public GameObject selectionRingPrefab;
        public GameObject shadowPrefab;
        public AudioSource sfx;
        public AudioClip placeClip, removeClip;

        public ARObjectData PendingItem { get; private set; }
        public IReadOnlyList<PlacedFurniture> Placed => _placed;

        public event Action<ARObjectData> PendingChanged;
        public event Action<PlacedFurniture> ObjectPlaced;
        public event Action ObjectsChanged;

        readonly List<PlacedFurniture> _placed = new List<PlacedFurniture>();
        GameObject _ghost;

        void Start()
        {
            // товар, выбранный в каталоге главного меню, переходит в режим размещения сразу
            if (!string.IsNullOrEmpty(RoomifySession.PendingItemId))
            {
                var item = catalog != null ? catalog.Find(RoomifySession.PendingItemId) : null;
                RoomifySession.PendingItemId = null;
                if (item != null) SetPendingItem(item);
            }
        }

        public void SetPendingItem(ARObjectData item)
        {
            PendingItem = item;
            if (_ghost != null) Destroy(_ghost);
            _ghost = null;
            if (item != null && item.prefab != null)
            {
                _ghost = Instantiate(item.prefab);
                _ghost.name = "Ghost_" + item.id;
                foreach (var c in _ghost.GetComponentsInChildren<Collider>()) c.enabled = false;
                foreach (var r in _ghost.GetComponentsInChildren<Renderer>())
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = ghostMaterial;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                _ghost.SetActive(false);
            }
            PendingChanged?.Invoke(item);
        }

        public void CancelPending() => SetPendingItem(null);

        void Update()
        {
            if (_ghost == null) return;
            bool show = reticle != null && reticle.HasHit;
            if (_ghost.activeSelf != show) _ghost.SetActive(show);
            if (show)
            {
                _ghost.transform.SetPositionAndRotation(reticle.HitPose.position, FacingCamera());
                // мягкая «пульсация» прозрачности превью
                float a = 0.38f + Mathf.Sin(Time.time * 4f) * 0.08f;
                var c = ghostMaterial.color; c.a = a; ghostMaterial.color = c;
            }
        }

        /// <summary>Поворот вокруг вертикали «лицом» к пользователю.</summary>
        Quaternion FacingCamera()
        {
            var toCam = arCamera.transform.position - (reticle != null ? reticle.HitPose.position : Vector3.zero);
            toCam.y = 0;
            return toCam.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(toCam.normalized, Vector3.up);
        }

        /// <summary>
        /// Установить выбранный предмет в точку касания (AR Raycast в горизонтальную плоскость).
        /// Если касание не попало в плоскость, используется точка прицела.
        /// </summary>
        public PlacedFurniture TryPlace(Vector2 screenPos)
        {
            if (PendingItem == null) return null;
            Pose pose;
            if (ARReticle.Raycast(raycastManager, screenPos, out var hit)) pose = hit.pose;
            else if (reticle != null && reticle.HasHit) pose = reticle.HitPose;
            else return null;

            var toCam = arCamera.transform.position - pose.position; toCam.y = 0;
            var rot = toCam.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(toCam.normalized, Vector3.up);
            var placed = Spawn(PendingItem, pose.position, rot);
            SetPendingItem(null);
            return placed;
        }

        PlacedFurniture Spawn(ARObjectData item, Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("Placed_" + item.id);
            root.transform.SetPositionAndRotation(pos, rot);
            var model = Instantiate(item.prefab, root.transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            var shadow = Instantiate(shadowPrefab, root.transform).transform;
            shadow.localPosition = Vector3.up * 0.002f;
            var ring = Instantiate(selectionRingPrefab, root.transform).transform;
            ring.localPosition = Vector3.up * 0.004f;

            var pf = root.AddComponent<PlacedFurniture>();
            pf.Init(item, model.transform, ring, shadow);
            pf.AttachToNewAnchor();
            _placed.Add(pf);
            StartCoroutine(UIAnim.Tween(0.35f, k => root.transform.localScale = Vector3.one * pf.ScaleFactor * Mathf.LerpUnclamped(0.7f, 1f, k), UIAnim.EaseOutBack));
            if (sfx != null && placeClip != null) sfx.PlayOneShot(placeClip);
            ObjectPlaced?.Invoke(pf);
            ObjectsChanged?.Invoke();
            return pf;
        }

        public void Remove(PlacedFurniture pf)
        {
            if (pf == null) return;
            _placed.Remove(pf);
            var anchor = pf.Anchor;
            Destroy(pf.gameObject);
            if (anchor != null) Destroy(anchor.gameObject);
            if (sfx != null && removeClip != null) sfx.PlayOneShot(removeClip);
            ObjectsChanged?.Invoke();
        }

        // ---- удаление с возможностью отмены: объект скрыт несколько секунд, затем уничтожается
        PlacedFurniture _removed;
        Coroutine _commitCo;
        public bool CanUndoRemove => _removed != null;

        public void RemoveWithUndo(PlacedFurniture pf, float undoSeconds = 5f)
        {
            if (pf == null) return;
            CommitRemoval();
            _placed.Remove(pf);
            _removed = pf;
            RootOf(pf).SetActive(false);
            if (sfx != null && removeClip != null) sfx.PlayOneShot(removeClip);
            _commitCo = StartCoroutine(CommitLater(undoSeconds));
            ObjectsChanged?.Invoke();
        }

        public PlacedFurniture UndoRemove()
        {
            if (_removed == null) return null;
            if (_commitCo != null) StopCoroutine(_commitCo);
            var pf = _removed; _removed = null;
            RootOf(pf).SetActive(true);
            _placed.Add(pf);
            if (sfx != null && placeClip != null) sfx.PlayOneShot(placeClip);
            ObjectsChanged?.Invoke();
            return pf;
        }

        IEnumerator CommitLater(float s) { yield return new WaitForSecondsRealtime(s); _commitCo = null; CommitRemoval(); }

        void CommitRemoval()
        {
            if (_commitCo != null) { StopCoroutine(_commitCo); _commitCo = null; }
            if (_removed == null) return;
            var pf = _removed; _removed = null;
            var anchor = pf.Anchor;
            Destroy(pf.gameObject);
            if (anchor != null) Destroy(anchor.gameObject);
        }

        static GameObject RootOf(PlacedFurniture pf) => pf.Anchor != null ? pf.Anchor.gameObject : pf.gameObject;

        public void ClearAll()
        {
            CommitRemoval();
            foreach (var pf in _placed.ToArray())
            {
                if (pf == null) continue;
                var anchor = pf.Anchor;
                Destroy(pf.gameObject);
                if (anchor != null) Destroy(anchor.gameObject);
            }
            _placed.Clear();
            if (sfx != null && removeClip != null) sfx.PlayOneShot(removeClip);
            ObjectsChanged?.Invoke();
        }

        /// <summary>Скрыть служебные элементы (превью, кольца) — например, на время снимка.</summary>
        public void SetHelpersVisible(bool visible)
        {
            if (_ghost != null && !visible) _ghost.SetActive(false);
            foreach (var p in _placed)
                if (p != null && p.selectionRing != null) p.selectionRing.gameObject.SetActive(visible && p.IsSelected);
        }
    }
}
