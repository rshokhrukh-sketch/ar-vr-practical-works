using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ARPractice.Common
{
    /// <summary>Утилиты построения uGUI из кода (используются Editor-генератором сцен).</summary>
    public static class UIKit
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Растянуть на весь родитель с отступами.</summary>
        public static RectTransform Stretch(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Якорь + pivot + позиция + размер.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Горизонтальная полоса: растянута по ширине, фиксирована по высоте, привязана к верху/низу.</summary>
        public static RectTransform HBand(RectTransform rt, bool top, float y, float height, float side = 0)
        {
            float a = top ? 1 : 0;
            rt.anchorMin = new Vector2(0, a); rt.anchorMax = new Vector2(1, a);
            rt.pivot = new Vector2(0.5f, a);
            rt.anchoredPosition = new Vector2(0, y);
            rt.sizeDelta = new Vector2(-side * 2, height);
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            img.preserveAspect = sprite != null && sprite.border == Vector4.zero && sprite.name.StartsWith("ic_");
            return img;
        }

        public static Text Text(Transform parent, string name, string value, Font font, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = value;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.1f;
            return t;
        }

        /// <summary>Кнопка с фоном, необязательной иконкой и подписью.</summary>
        public static Button Button(Transform parent, string name, Sprite bg, Color bgColor, Sprite icon, Color fg,
            string label = null, Font font = null, int fontSize = 40, float iconSize = 56, bool iconLeft = true)
        {
            var img = Image(parent, name, bg, bgColor, true);
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.97f, 0.97f, 0.97f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.5f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            img.gameObject.AddComponent<PressFeedback>();

            bool hasLabel = !string.IsNullOrEmpty(label);
            if (icon != null)
            {
                var ic = Image(img.transform, "Icon", icon, fg);
                ic.preserveAspect = true;
                var rt = ic.rectTransform;
                if (hasLabel && iconLeft)
                    Place(rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(iconSize * 0.75f, 0), new Vector2(iconSize, iconSize));
                else if (hasLabel)
                    Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -iconSize * 0.35f), new Vector2(iconSize, iconSize));
                else
                    Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize));
            }
            if (hasLabel)
            {
                var t = Text(img.transform, "Label", label, font, fontSize, fg);
                var rt = t.rectTransform;
                Stretch(rt);
                if (icon != null && iconLeft) rt.offsetMin = new Vector2(iconSize * 1.2f, 0);
                if (icon != null && !iconLeft) { rt.offsetMax = new Vector2(0, -iconSize * 1.1f); t.alignment = TextAnchor.MiddleCenter; }
            }
            return btn;
        }

        public static CanvasGroup Group(GameObject go)
        {
            var g = go.GetComponent<CanvasGroup>();
            return g != null ? g : go.AddComponent<CanvasGroup>();
        }

        public static void SetIcon(Button b, Sprite s)
        {
            var t = b.transform.Find("Icon");
            if (t != null) t.GetComponent<Image>().sprite = s;
        }

        public static void SetLabel(Button b, string s)
        {
            var t = b.transform.Find("Label");
            if (t != null) t.GetComponent<Text>().text = s;
        }
    }

    /// <summary>Короткие корутинные анимации интерфейса (на unscaled time — работают и на паузе).</summary>
    public static class UIAnim
    {
        public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float EaseInOut(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static IEnumerator Tween(float duration, Action<float> step, Func<float, float> ease = null)
        {
            ease ??= EaseOutCubic;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                step(ease(Mathf.Clamp01(t / duration)));
                yield return null;
            }
            step(1f);
        }

        /// <summary>Показ панели: прозрачность + сдвиг снизу.</summary>
        public static IEnumerator Show(CanvasGroup g, float duration = 0.28f, float slide = 40f)
        {
            g.gameObject.SetActive(true);
            var rt = (RectTransform)g.transform;
            var basePos = rt.anchoredPosition;
            g.interactable = true; g.blocksRaycasts = true;
            yield return Tween(duration, k =>
            {
                g.alpha = k;
                rt.anchoredPosition = basePos + Vector2.down * slide * (1f - k);
            });
            rt.anchoredPosition = basePos;
        }

        public static IEnumerator Hide(CanvasGroup g, float duration = 0.2f)
        {
            g.interactable = false; g.blocksRaycasts = false;
            float a0 = g.alpha;
            yield return Tween(duration, k => g.alpha = Mathf.Lerp(a0, 0f, k));
            g.gameObject.SetActive(false);
        }

        public static IEnumerator Pop(Transform t, float duration = 0.35f)
        {
            var s = t.localScale == Vector3.zero ? Vector3.one : t.localScale;
            yield return Tween(duration, k => t.localScale = s * Mathf.LerpUnclamped(0.6f, 1f, k), EaseOutBack);
        }
    }

    /// <summary>Проверка: находится ли точка экрана над элементом UI (чтобы касание UI не считалось касанием сцены).</summary>
    public static class UIHitTest
    {
        static readonly List<RaycastResult> Results = new List<RaycastResult>();

        public static bool IsOverUI(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screenPos };
            Results.Clear();
            es.RaycastAll(data, Results);
            return Results.Count > 0;
        }
    }
}
