using System;
using System.IO;
using UnityEngine;

namespace Roomify
{
    /// <summary>
    /// Сохранение изображения в общую Галерею Android через MediaStore (Android 10+, без разрешений
    /// на хранилище) и открытие сохранённого файла системным просмотрщиком.
    /// В редакторе файл сохраняется в Application.persistentDataPath/Screenshots.
    /// </summary>
    public static class AndroidGallery
    {
        public const string Album = "Roomify AR";

        /// <returns>URI (content://…) на Android или путь к файлу в редакторе; null при ошибке.</returns>
        public static string SaveImage(byte[] png, string fileName, out string error)
        {
            error = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                using var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media");
                using var collection = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                using var values = new AndroidJavaObject("android.content.ContentValues");
                values.Call("put", "_display_name", fileName);
                values.Call("put", "mime_type", "image/png");
                values.Call("put", "relative_path", "Pictures/" + Album);
                using (var pending = new AndroidJavaObject("java.lang.Integer", 1))
                    values.Call("put", "is_pending", pending);

                var uri = resolver.Call<AndroidJavaObject>("insert", collection, values);
                if (uri == null) { error = "MediaStore.insert вернул null"; return null; }

                using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                {
                    // byte[] → Java byte[]: CLR допускает приведение byte[] к sbyte[]
                    stream.Call("write", (sbyte[])(Array)png);
                    stream.Call("flush");
                    stream.Call("close");
                }
                using (var done = new AndroidJavaObject("android.content.ContentValues"))
                using (var zero = new AndroidJavaObject("java.lang.Integer", 0))
                {
                    done.Call("put", "is_pending", zero);
                    resolver.Call<int>("update", uri, done, null, null);
                }
                string s = uri.Call<string>("toString");
                uri.Dispose();
                return s;
            }
            catch (Exception e)
            {
                error = e.Message;
                Debug.LogError("[Gallery] " + e);
                return null;
            }
#else
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "Screenshots");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, fileName);
                File.WriteAllBytes(path, png);
                return path;
            }
            catch (Exception e)
            {
                error = e.Message;
                return null;
            }
#endif
        }

        /// <summary>Открыть сохранённое изображение в системном просмотрщике (Галерея / Google Фото).</summary>
        public static void Open(string uriOrPath)
        {
            if (string.IsNullOrEmpty(uriOrPath)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var uriClass = new AndroidJavaClass("android.net.Uri");
                using var uri = uriClass.CallStatic<AndroidJavaObject>("parse", uriOrPath);
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW");
                intent.Call<AndroidJavaObject>("setDataAndType", uri, "image/png");
                // FLAG_GRANT_READ_URI_PERMISSION | FLAG_ACTIVITY_NEW_TASK
                intent.Call<AndroidJavaObject>("addFlags", 0x00000001 | 0x10000000);
                activity.Call("startActivity", intent);
            }
            catch (Exception e) { Debug.LogError("[Gallery] open: " + e); }
#else
            Application.OpenURL("file:///" + uriOrPath.Replace('\\', '/'));
#endif
        }
    }
}
