using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ARPractice.Common
{
    /// <summary>Плавный переход между сценами: затемнение при выходе и проявление при входе.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        public float duration = 0.35f;
        CanvasGroup _g;
        bool _busy;

        void Awake()
        {
            _g = GetComponent<CanvasGroup>();
            _g.alpha = 1f;
            _g.blocksRaycasts = true;
        }

        IEnumerator Start()
        {
            yield return null;
            yield return UIAnim.Tween(duration, k => _g.alpha = 1f - k);
            _g.blocksRaycasts = false;
        }

        public void LoadScene(string scene)
        {
            if (_busy) return;
            _busy = true;
            StartCoroutine(LoadRoutine(scene));
        }

        IEnumerator LoadRoutine(string scene)
        {
            _g.blocksRaycasts = true;
            yield return UIAnim.Tween(duration, k => _g.alpha = k);
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }
    }
}
