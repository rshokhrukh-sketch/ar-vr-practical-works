using System;
using ARPractice.Common;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace Roomify
{
    /// <summary>
    /// Управление выбранным предметом:
    /// • перемещение одним пальцем по найденной плоскости (AR Raycast в точку пальца);
    /// • масштабирование щипком двумя пальцами (с ограничениями min/max из данных каталога);
    /// • поворот вращением двух пальцев или кнопками интерфейса.
    /// На время перетаскивания предмет отцепляется от якоря, а после — закрепляется новым ARAnchor.
    /// </summary>
    public class ARObjectManipulator : MonoBehaviour
    {
        public GestureInput gestures;
        public ARObjectSelector selector;
        public ARRaycastManager raycastManager;
        public float moveSmoothing = 22f;

        public event Action<PlacedFurniture> TransformChanged;

        PlacedFurniture _dragTarget;
        Vector3 _dragOffset;
        Vector3 _dragGoal;
        bool _hasGoal;

        void OnEnable()
        {
            gestures.DragBegan += OnDragBegan;
            gestures.Dragged += OnDragged;
            gestures.DragEnded += OnDragEnded;
            gestures.Pinched += OnPinched;
        }

        void OnDisable()
        {
            gestures.DragBegan -= OnDragBegan;
            gestures.Dragged -= OnDragged;
            gestures.DragEnded -= OnDragEnded;
            gestures.Pinched -= OnPinched;
        }

        void OnDragBegan(Vector2 startPos)
        {
            // перетаскивать можно предмет под пальцем; он же становится выбранным
            var picked = selector.PickAt(startPos);
            if (picked == null) return;
            selector.Select(picked);
            _dragTarget = picked;
            if (ARReticle.Raycast(raycastManager, startPos, out var hit))
            {
                _dragOffset = picked.transform.position - hit.pose.position;
                _dragOffset.y = 0f;
            }
            else _dragOffset = Vector3.zero;
            _dragTarget.DetachFromAnchor();
            _hasGoal = false;
        }

        void OnDragged(Vector2 pos)
        {
            if (_dragTarget == null) return;
            if (ARReticle.Raycast(raycastManager, pos, out var hit))
            {
                _dragGoal = hit.pose.position + _dragOffset;
                _hasGoal = true;
            }
        }

        void OnDragEnded()
        {
            if (_dragTarget == null) return;
            if (_hasGoal) _dragTarget.transform.position = _dragGoal;
            _dragTarget.AttachToNewAnchor();
            TransformChanged?.Invoke(_dragTarget);
            _dragTarget = null;
        }

        void Update()
        {
            if (_dragTarget != null && _hasGoal)
            {
                float k = 1f - Mathf.Exp(-moveSmoothing * Time.deltaTime);
                _dragTarget.transform.position = Vector3.Lerp(_dragTarget.transform.position, _dragGoal, k);
            }
        }

        void OnPinched(float scale, float twistDeg, Vector2 center)
        {
            var pf = selector.Selected;
            if (pf == null) return;
            if (Mathf.Abs(scale - 1f) > 0.0001f) pf.SetScale(pf.ScaleFactor * scale);
            // вращение пальцев против часовой стрелки на экране = поворот предмета против часовой (вид сверху)
            if (Mathf.Abs(twistDeg) > 0.01f) pf.transform.Rotate(Vector3.up, -twistDeg, Space.World);
            TransformChanged?.Invoke(pf);
        }

        // ---------------- кнопки панели управления
        public void RotateSelected(float degrees)
        {
            var pf = selector.Selected;
            if (pf == null) return;
            StartCoroutine(UIAnim.Tween(0.18f, PrevStep(pf, degrees)));
        }

        Action<float> PrevStep(PlacedFurniture pf, float degrees)
        {
            float applied = 0f;
            return k =>
            {
                if (pf == null) return;
                float target = degrees * k;
                pf.transform.Rotate(Vector3.up, target - applied, Space.World);
                applied = target;
                TransformChanged?.Invoke(pf);
            };
        }

        public void ScaleSelected(float factor)
        {
            var pf = selector.Selected;
            if (pf == null) return;
            float from = pf.ScaleFactor, to = Mathf.Clamp(from * factor, pf.data.minScale, pf.data.maxScale);
            StartCoroutine(UIAnim.Tween(0.16f, k =>
            {
                if (pf == null) return;
                pf.SetScale(Mathf.Lerp(from, to, k));
                TransformChanged?.Invoke(pf);
            }));
        }
    }
}
