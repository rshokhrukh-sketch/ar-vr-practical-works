using UnityEngine;

namespace ARPractice.Common
{
    /// <summary>Медленный облёт камеры вокруг 3D-превью на стартовых экранах.</summary>
    public class PreviewOrbit : MonoBehaviour
    {
        public Vector3 target;
        public Vector3 lookOffset;
        public float distance = 5f;
        public float height = 2f;
        public float yaw = 0f;
        public float speed = 5f;       // градусов в секунду
        public float sway = 12f;       // амплитуда покачивания (градусы); 0 — полный круг

        void LateUpdate()
        {
            float a = sway > 0f ? yaw + Mathf.Sin(Time.unscaledTime * speed * 0.05f) * sway : yaw + Time.unscaledTime * speed;
            var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
            transform.position = target + dir * distance + Vector3.up * height;
            transform.LookAt(target + lookOffset);
        }
    }
}
