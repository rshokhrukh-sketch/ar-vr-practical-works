using System;
using System.Collections;
using UnityEngine;

namespace TreasureHunt
{
    public enum CollectibleType { Coin, Crystal, Star }

    /// <summary>
    /// Коллекционный предмет: тип и очки, собственная анимация (вращение монеты, мерцание кристалла,
    /// парение звезды — через SimpleMotion), подсветка при выборе цели и эффект исчезновения при сборе.
    /// Касание определяется лучом Physics.Raycast по SphereCollider предмета.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CollectibleItem : MonoBehaviour
    {
        public CollectibleType type;
        public Transform visual;
        public GameObject collectFxPrefab;
        public SpriteRenderer targetMarker;

        public bool IsCollected { get; private set; }
        public bool IsTargeted { get; private set; }
        public int Points => ScoreManager.PointsFor(type);

        public event Action<CollectibleItem> Collected;

        Vector3 _baseScale;

        void Awake()
        {
            _baseScale = transform.localScale;
            if (targetMarker != null) targetMarker.enabled = false;
        }

        void Update()
        {
            if (IsTargeted && !IsCollected && targetMarker != null)
            {
                float k = 1f + Mathf.Sin(Time.time * 10f) * 0.12f;
                targetMarker.transform.localScale = Vector3.one * k * 0.06f;
            }
        }

        public void MarkTargeted()
        {
            IsTargeted = true;
            if (targetMarker != null) targetMarker.enabled = true;
            StartCoroutine(Punch());
        }

        IEnumerator Punch()
        {
            float t = 0;
            while (t < 0.2f)
            {
                t += Time.deltaTime;
                float s = 1f + Mathf.Sin(t / 0.2f * Mathf.PI) * 0.25f;
                transform.localScale = _baseScale * s;
                yield return null;
            }
            transform.localScale = _baseScale;
        }

        /// <summary>Сбор: отключаем коллайдер, запускаем частицы и «улёт» вверх с исчезновением.</summary>
        public void Collect()
        {
            if (IsCollected) return;
            IsCollected = true;
            GetComponent<Collider>().enabled = false;
            if (targetMarker != null) targetMarker.enabled = false;
            if (collectFxPrefab != null)
            {
                var fx = Instantiate(collectFxPrefab, transform.position, Quaternion.identity, transform.parent);
                fx.transform.localScale = Vector3.one;
                Destroy(fx, 2f);
            }
            Collected?.Invoke(this);
            StartCoroutine(Vanish());
        }

        IEnumerator Vanish()
        {
            var start = transform.localPosition;
            float t = 0, d = 0.45f;
            while (t < d)
            {
                t += Time.deltaTime;
                float k = t / d;
                transform.localPosition = start + Vector3.up * (0.06f * k);
                transform.localScale = _baseScale * Mathf.Lerp(1.3f, 0f, k * k);
                if (visual != null) visual.Rotate(Vector3.up, 900f * Time.deltaTime, Space.Self);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
