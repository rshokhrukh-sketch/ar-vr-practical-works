using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;
using UnityEngine;

namespace ARPractice.EditorTools
{
    /// <summary>
    /// Убирает из манифеста разрешение INTERNET. Его добавляет Unity в режиме Internet Access = Auto,
    /// потому что сборка ARCore XR Plugin ссылается на UnityWebRequest (ARCoreImageDatabase — трекинг
    /// изображений, в наших приложениях не используется). Обоим приложениям сеть не нужна:
    /// остаётся только CAMERA.
    /// </summary>
    public class AndroidManifestCleaner : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 1000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) return;
            string xml = File.ReadAllText(manifest);
            string cleaned = Regex.Replace(xml, @"\s*<uses-permission\s+android:name=""android\.permission\.INTERNET""\s*/>", "");
            if (cleaned != xml)
            {
                File.WriteAllText(manifest, cleaned);
                Debug.Log("[Manifest] removed android.permission.INTERNET");
            }
        }
    }
}
