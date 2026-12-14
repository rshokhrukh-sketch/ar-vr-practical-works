using System;
using UnityEngine;

namespace TreasureHunt
{
    /// <summary>Таймер обратного отсчёта (90 секунд). Идёт только в состоянии PLAYING.</summary>
    public class GameTimer : MonoBehaviour
    {
        public float duration = 90f;
        public float Remaining { get; private set; }
        public bool Running { get; private set; }
        public event Action<float> Tick;
        public event Action Expired;

        int _lastWhole = -1;

        public void ResetTimer()
        {
            Remaining = duration;
            Running = false;
            _lastWhole = -1;
            Tick?.Invoke(Remaining);
        }

        public void StartTimer() => Running = true;
        public void StopTimer() => Running = false;

        void Update()
        {
            if (!Running) return;
            Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);   // на паузе timeScale = 0
            int whole = Mathf.CeilToInt(Remaining);
            if (whole != _lastWhole) { _lastWhole = whole; Tick?.Invoke(Remaining); }
            if (Remaining <= 0f)
            {
                Running = false;
                Expired?.Invoke();
            }
        }

        public static string Format(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}
