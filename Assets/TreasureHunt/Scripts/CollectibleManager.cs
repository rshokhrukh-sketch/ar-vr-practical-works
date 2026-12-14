using System;
using System.Collections.Generic;
using UnityEngine;

namespace TreasureHunt
{
    /// <summary>
    /// Расстановка сокровищ по точкам острова и учёт оставшихся предметов.
    /// Состав уровня: 6 монет, 4 кристалла, 3 звезды (13 предметов при цели 10).
    /// </summary>
    public class CollectibleManager : MonoBehaviour
    {
        public Transform spawnRoot;       // пустые точки появления (дочерние объекты острова)
        public Transform itemsParent;
        public CollectibleItem coinPrefab, crystalPrefab, starPrefab;
        public int coins = 6, crystals = 4, stars = 3;

        public event Action<CollectibleItem> ItemCollected;
        public int Remaining => _items.FindAll(i => i != null && !i.IsCollected).Count;

        readonly List<CollectibleItem> _items = new List<CollectibleItem>();

        public void Bind(Transform spawns, Transform parent)
        {
            spawnRoot = spawns;
            itemsParent = parent;
        }

        public void SpawnAll(int seed)
        {
            Clear();
            var points = new List<Transform>();
            foreach (Transform t in spawnRoot) points.Add(t);
            var rnd = new System.Random(seed);
            // перемешиваем точки, чтобы раскладка отличалась между попытками
            for (int i = points.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (points[i], points[j]) = (points[j], points[i]); }

            var types = new List<CollectibleType>();
            for (int i = 0; i < stars; i++) types.Add(CollectibleType.Star);
            for (int i = 0; i < crystals; i++) types.Add(CollectibleType.Crystal);
            for (int i = 0; i < coins; i++) types.Add(CollectibleType.Coin);

            for (int i = 0; i < types.Count && i < points.Count; i++)
            {
                var prefab = types[i] switch { CollectibleType.Coin => coinPrefab, CollectibleType.Crystal => crystalPrefab, _ => starPrefab };
                var item = Instantiate(prefab, itemsParent);
                item.transform.localPosition = points[i].localPosition;
                item.transform.localRotation = Quaternion.Euler(0, rnd.Next(360), 0);
                item.Collected += OnCollected;
                _items.Add(item);
                StartCoroutine(AppearRoutine(item.transform, i * 0.05f));
            }
        }

        System.Collections.IEnumerator AppearRoutine(Transform t, float delay)
        {
            var s = t.localScale;
            t.localScale = Vector3.zero;
            yield return new WaitForSeconds(delay);
            float k = 0;
            while (k < 1f && t != null)
            {
                k += Time.deltaTime / 0.35f;
                t.localScale = s * ARPractice.Common.UIAnim.EaseOutBack(Mathf.Clamp01(k));
                yield return null;
            }
            if (t != null) t.localScale = s;
        }

        void OnCollected(CollectibleItem item) => ItemCollected?.Invoke(item);

        public void Clear()
        {
            foreach (var i in _items) if (i != null) Destroy(i.gameObject);
            _items.Clear();
        }

        public void SetCollidersEnabled(bool on)
        {
            foreach (var i in _items)
                if (i != null && !i.IsCollected) i.GetComponent<Collider>().enabled = on;
        }
    }
}
