using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ARPractice.Common
{
    /// <summary>
    /// Распознавание жестов поверх AR-сцены (Input System, EnhancedTouch):
    /// касание (tap), перетаскивание одним пальцем, щипок + поворот двумя пальцами.
    /// Касания, начатые на элементах UI, игнорируются — нажатия кнопок не попадают в сцену.
    /// В редакторе мышь эмулирует касание, колесо — масштаб, Shift+колесо — поворот.
    /// </summary>
    public class GestureInput : MonoBehaviour
    {
        public event Action<Vector2> Tap;
        public event Action<Vector2> DragBegan;
        public event Action<Vector2> Dragged;
        public event Action DragEnded;
        public event Action PinchBegan;
        /// <summary>Множитель масштаба за кадр, приращение угла поворота (градусы), центр жеста.</summary>
        public event Action<float, float, Vector2> Pinched;
        public event Action PinchEnded;

        public float maxTapTime = 0.45f;

        int _primaryId = -1;
        Vector2 _start;
        float _startTime;
        bool _overUI, _dragging, _pinching, _blockedUntilRelease;
        float _prevDist, _prevAngle;

        float DragThreshold => Mathf.Max(18f, (Screen.dpi > 0 ? Screen.dpi : 320f) * 0.07f);

        void OnEnable()
        {
            EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
            TouchSimulation.Enable();
#endif
        }

        void OnDisable()
        {
#if UNITY_EDITOR
            TouchSimulation.Disable();
#endif
        }

        void Update()
        {
            var touches = Touch.activeTouches;

#if UNITY_EDITOR
            var mouse = Mouse.current;
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f && !UIHitTest.IsOverUI(mouse.position.ReadValue()))
                {
                    bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
                    float step = Mathf.Sign(wheel);
                    if (shift) Pinched?.Invoke(1f, step * 10f, mouse.position.ReadValue());
                    else Pinched?.Invoke(1f + step * 0.06f, 0f, mouse.position.ReadValue());
                }
            }
#endif

            if (touches.Count == 0)
            {
                if (_dragging) { _dragging = false; DragEnded?.Invoke(); }
                if (_pinching) { _pinching = false; PinchEnded?.Invoke(); }
                _primaryId = -1;
                _blockedUntilRelease = false;
                return;
            }

            // ---- два пальца: масштаб и поворот
            if (touches.Count >= 2)
            {
                var a = touches[0]; var b = touches[1];
                Vector2 pa = a.screenPosition, pb = b.screenPosition;
                float dist = Vector2.Distance(pa, pb);
                float ang = Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg;
                if (!_pinching)
                {
                    if (_dragging) { _dragging = false; DragEnded?.Invoke(); }
                    if (UIHitTest.IsOverUI(pa) || UIHitTest.IsOverUI(pb)) { _blockedUntilRelease = true; return; }
                    _pinching = true;
                    _blockedUntilRelease = true; // после щипка одиночный палец не должен давать tap
                    _prevDist = Mathf.Max(dist, 1f);
                    _prevAngle = ang;
                    PinchBegan?.Invoke();
                    return;
                }
                float scale = dist / _prevDist;
                float twist = Mathf.DeltaAngle(_prevAngle, ang);
                _prevDist = Mathf.Max(dist, 1f);
                _prevAngle = ang;
                Pinched?.Invoke(scale, twist, (pa + pb) * 0.5f);
                return;
            }

            if (_pinching) { _pinching = false; PinchEnded?.Invoke(); }
            if (_blockedUntilRelease) return;

            // ---- один палец: касание или перетаскивание
            var t = touches[0];
            if (t.touchId != _primaryId)
            {
                _primaryId = t.touchId;
                _start = t.screenPosition;
                _startTime = Time.unscaledTime;
                _overUI = UIHitTest.IsOverUI(_start);
                _dragging = false;
            }
            if (_overUI) return;

            switch (t.phase)
            {
                case TouchPhase.Began:
                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (!_dragging && (t.screenPosition - _start).magnitude > DragThreshold)
                    {
                        _dragging = true;
                        DragBegan?.Invoke(_start);
                    }
                    if (_dragging) Dragged?.Invoke(t.screenPosition);
                    break;
                case TouchPhase.Ended:
                    if (_dragging) { _dragging = false; DragEnded?.Invoke(); }
                    else if (Time.unscaledTime - _startTime <= maxTapTime) Tap?.Invoke(t.screenPosition);
                    _primaryId = -2; // этот палец обработан
                    _overUI = true;
                    break;
                case TouchPhase.Canceled:
                    if (_dragging) { _dragging = false; DragEnded?.Invoke(); }
                    _primaryId = -2;
                    _overUI = true;
                    break;
            }
        }
    }
}
