using UnityEngine;

namespace ARPractice.Common
{
    /// <summary>
    /// Лёгкая процедурная анимация без Animator: вращение, покачивание, «дыхание» масштаба.
    /// Дешевле Animator на мобильных устройствах и не требует клипов.
    /// </summary>
    public class SimpleMotion : MonoBehaviour
    {
        public Vector3 spinAxis = Vector3.up;
        public float spinSpeed = 0f;          // градусов в секунду
        public float bobAmplitude = 0f;       // метры (в локальных координатах)
        public float bobFrequency = 1f;       // Гц
        public float pulseAmplitude = 0f;     // доля масштаба
        public float pulseFrequency = 1f;
        public float tiltAmplitude = 0f;      // градусы покачивания
        public bool randomPhase = true;
        public bool unscaledTime = false;

        Vector3 _basePos, _baseScale;
        Quaternion _baseRot;
        float _phase;
        float _spin;

        void Awake()
        {
            _basePos = transform.localPosition;
            _baseScale = transform.localScale;
            _baseRot = transform.localRotation;
            _phase = randomPhase ? Random.value * 10f : 0f;
        }

        /// <summary>Перезаписать базовую позу (если объект перемещён извне).</summary>
        public void Rebase()
        {
            _basePos = transform.localPosition;
            _baseScale = transform.localScale;
            _baseRot = transform.localRotation;
        }

        void Update()
        {
            float dt = unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float time = (unscaledTime ? Time.unscaledTime : Time.time) + _phase;
            _spin += spinSpeed * dt;
            var rot = _baseRot * Quaternion.AngleAxis(_spin, spinAxis);
            if (tiltAmplitude > 0f)
                rot = rot * Quaternion.Euler(Mathf.Sin(time * 1.3f) * tiltAmplitude, 0, Mathf.Cos(time * 1.7f) * tiltAmplitude);
            transform.localRotation = rot;
            if (bobAmplitude > 0f)
                transform.localPosition = _basePos + Vector3.up * Mathf.Sin(time * bobFrequency * Mathf.PI * 2f) * bobAmplitude;
            if (pulseAmplitude > 0f)
                transform.localScale = _baseScale * (1f + Mathf.Sin(time * pulseFrequency * Mathf.PI * 2f) * pulseAmplitude);
        }
    }
}
