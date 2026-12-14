using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ARPractice.Common
{
    /// <summary>
    /// Набор визуальных ресурсов интерфейса (шрифты, спрайты, иконки, цвета).
    /// У каждого приложения — свой экземпляр темы.
    /// </summary>
    [CreateAssetMenu(menuName = "AR Practice/UI Theme")]
    public class UITheme : ScriptableObject
    {
        [Header("Шрифты")] public Font regular; public Font semibold; public Font bold;
        [Header("Спрайты")] public Sprite rr40; public Sprite rr24; public Sprite rr12; public Sprite circle; public Sprite fade; public Sprite glow;
        public List<Sprite> icons = new List<Sprite>();

        [Header("Цвета")]
        public Color background = Color.white;
        public Color surface = Color.white;
        public Color surfaceAlt = new Color(0.95f, 0.95f, 0.95f);
        public Color text = Color.black;
        public Color textMuted = Color.gray;
        public Color primary = Color.black;
        public Color onPrimary = Color.white;
        public Color accent = new Color(0.72f, 0.55f, 0.38f);
        public Color danger = new Color(0.82f, 0.29f, 0.25f);
        public Color overlay = new Color(0, 0, 0, 0.45f);

        public Sprite Icon(string name)
        {
            foreach (var s in icons)
                if (s != null && (s.name == name || s.name == "ic_" + name)) return s;
            Debug.LogWarning($"[UITheme] icon not found: {name}");
            return null;
        }
    }
}
