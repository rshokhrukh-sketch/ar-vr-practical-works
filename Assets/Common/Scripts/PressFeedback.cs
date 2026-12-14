using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ARPractice.Common
{
    /// <summary>Тактильная обратная связь кнопок: лёгкое сжатие при нажатии.</summary>
    public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float pressedScale = 0.94f;
        Vector3 _base = Vector3.one;
        float _target = 1f;

        void Awake() => _base = transform.localScale;
        public void OnPointerDown(PointerEventData e) => _target = pressedScale;
        public void OnPointerUp(PointerEventData e) => _target = 1f;
        public void OnPointerExit(PointerEventData e) => _target = 1f;
        void OnDisable() { _target = 1f; transform.localScale = _base; }

        void Update()
        {
            var goal = _base * _target;
            transform.localScale = Vector3.Lerp(transform.localScale, goal, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 28f));
        }
    }
}
