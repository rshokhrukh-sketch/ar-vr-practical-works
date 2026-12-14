using System.Collections;
using UnityEngine;

namespace TreasureHunt
{
    /// <summary>Сундук с наградой: появление «с отскоком», открытие крышки на петле, свечение и искры.</summary>
    public class ChestController : MonoBehaviour
    {
        public Transform lid;
        public Transform glow;
        public ParticleSystem sparkles;
        public float openAngle = -110f;

        Vector3 _scale;

        void Awake()
        {
            _scale = transform.localScale;
            HideInstant();
        }

        public void HideInstant()
        {
            StopAllCoroutines();
            transform.localScale = Vector3.zero;
            if (lid != null) lid.localRotation = Quaternion.identity;
            if (glow != null) glow.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        public IEnumerator AppearAndOpen()
        {
            gameObject.SetActive(true);
            // появление
            float t = 0;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                transform.localScale = _scale * ARPractice.Common.UIAnim.EaseOutBack(Mathf.Clamp01(t / 0.5f));
                yield return null;
            }
            transform.localScale = _scale;
            yield return new WaitForSeconds(0.25f);
            // открытие крышки
            AudioManager.Instance?.Play(Sfx.Chest);
            if (glow != null) glow.gameObject.SetActive(true);
            if (sparkles != null) sparkles.Play();
            t = 0;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                float k = ARPractice.Common.UIAnim.EaseOutBack(Mathf.Clamp01(t / 0.7f));
                if (lid != null) lid.localRotation = Quaternion.Euler(openAngle * k, 0, 0);
                if (glow != null) glow.localScale = Vector3.one * Mathf.Lerp(0.02f, 0.16f, Mathf.Clamp01(t / 0.7f));
                yield return null;
            }
        }

        void Update()
        {
            if (glow != null && glow.gameObject.activeSelf)
            {
                var cam = Camera.main;
                if (cam != null) glow.rotation = Quaternion.LookRotation(glow.position - cam.transform.position);
            }
        }
    }
}
