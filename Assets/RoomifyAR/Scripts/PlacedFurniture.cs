using System.Collections;
using ARPractice.Common;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace Roomify
{
    /// <summary>
    /// Размещённый в AR предмет мебели. Хранит свои данные каталога, текущий масштаб,
    /// ссылку на ARAnchor и визуальную индикацию выбора (кольцо-контур + «подпрыгивание»).
    /// Иерархия: [Anchor (ARAnchor)] → [PlacedFurniture] → модель, тень, кольцо выбора.
    /// </summary>
    public class PlacedFurniture : MonoBehaviour
    {
        public ARObjectData data;
        public Transform model;
        public Transform selectionRing;
        public float footprintRadius = 0.5f;

        public float ScaleFactor { get; private set; } = 1f;
        public ARAnchor Anchor { get; private set; }
        public bool IsSelected { get; private set; }

        Coroutine _bounce;

        public void Init(ARObjectData d, Transform modelRoot, Transform ring, Transform shadow)
        {
            data = d;
            model = modelRoot;
            selectionRing = ring;
            // радиус «следа» предмета по габаритам рендереров — для кольца выбора и тени
            var b = new Bounds(transform.position, Vector3.zero);
            foreach (var r in modelRoot.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            footprintRadius = Mathf.Max(b.extents.x, b.extents.z) + 0.06f;
            float d2 = footprintRadius * 2f;
            ring.localScale = new Vector3(d2, d2, 1f) * 1.08f;
            shadow.localScale = new Vector3(b.size.x * 1.35f + 0.1f, b.size.z * 1.35f + 0.1f, 1f);
            ring.gameObject.SetActive(false);
        }

        public void SetScale(float factor)
        {
            ScaleFactor = Mathf.Clamp(factor, data.minScale, data.maxScale);
            transform.localScale = Vector3.one * ScaleFactor;
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (selectionRing != null) selectionRing.gameObject.SetActive(selected);
            if (selected)
            {
                if (_bounce != null) StopCoroutine(_bounce);
                _bounce = StartCoroutine(Bounce());
            }
        }

        IEnumerator Bounce()
        {
            // короткое «подпрыгивание» модели — заметная обратная связь при выборе
            var basePos = Vector3.zero;
            yield return UIAnim.Tween(0.32f, k =>
            {
                float h = Mathf.Sin(k * Mathf.PI) * 0.06f;
                model.localPosition = basePos + Vector3.up * h;
            }, t => t);
            model.localPosition = basePos;
        }

        /// <summary>Отцепить от якоря (на время перетаскивания).</summary>
        public void DetachFromAnchor()
        {
            transform.SetParent(null, true);
            if (Anchor != null) Destroy(Anchor.gameObject);
            Anchor = null;
        }

        /// <summary>
        /// Закрепить в реальном мире: создаём ARAnchor в текущей позе и делаем его родителем.
        /// AR Foundation сам обновляет позу якоря по мере уточнения карты пространства,
        /// поэтому предмет не «уплывает» при движении камеры.
        /// </summary>
        public void AttachToNewAnchor()
        {
            if (Anchor != null) Destroy(Anchor.gameObject);
            var go = new GameObject($"Anchor_{data.id}");
            go.transform.SetPositionAndRotation(transform.position, Quaternion.identity);
            Anchor = go.AddComponent<ARAnchor>();
            transform.SetParent(go.transform, true);
        }

        void OnDestroy()
        {
            if (Anchor != null) Destroy(Anchor.gameObject);
        }
    }
}
