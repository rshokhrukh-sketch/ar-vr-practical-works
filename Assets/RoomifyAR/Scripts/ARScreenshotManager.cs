using System;
using System.Collections;
using ARPractice.Common;
using UnityEngine;

namespace Roomify
{
    /// <summary>
    /// Фото AR-сцены: скрываем интерфейс и служебные элементы, ждём конца кадра,
    /// снимаем экран (изображение камеры + виртуальная мебель), кодируем в PNG
    /// и сохраняем в Галерею (MediaStore, альбом «Roomify AR»).
    /// </summary>
    public class ARScreenshotManager : MonoBehaviour
    {
        public Canvas hudCanvas;
        public ARPlacementManager placement;
        public ARPlaneController planes;
        public ARReticle reticle;
        public AudioSource sfx;
        public AudioClip shutterClip;

        public bool IsCapturing { get; private set; }
        /// <summary>Успех/ошибка, превью-текстура, URI/путь сохранённого файла.</summary>
        public event Action<bool, Texture2D, string> Captured;

        Texture2D _lastPreview;

        public void Capture()
        {
            if (!IsCapturing) StartCoroutine(CaptureRoutine());
        }

        IEnumerator CaptureRoutine()
        {
            IsCapturing = true;
            bool planesWereVisible = planes != null && planes.planesVisible;

            hudCanvas.enabled = false;
            placement.SetHelpersVisible(false);
            if (planes != null) planes.SetVisible(false);
            if (reticle != null) reticle.SetHidden(true);

            yield return new WaitForEndOfFrame();
            var shot = ScreenCapture.CaptureScreenshotAsTexture();

            hudCanvas.enabled = true;
            placement.SetHelpersVisible(true);
            if (planes != null) planes.SetVisible(planesWereVisible);
            if (reticle != null) reticle.SetHidden(false);
            if (sfx != null && shutterClip != null) sfx.PlayOneShot(shutterClip);

            byte[] png = shot.EncodeToPNG();
            string file = $"Roomify_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            string saved = AndroidGallery.SaveImage(png, file, out string error);

            if (_lastPreview != null) Destroy(_lastPreview);
            _lastPreview = shot;
            Captured?.Invoke(saved != null, shot, saved ?? error);
            IsCapturing = false;
        }
    }
}
