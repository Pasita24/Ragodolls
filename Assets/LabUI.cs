using UnityEngine;
using UnityEngine.UI;

public static class LabUI
{
    public static RectTransform Rect(GameObject obj, Transform parent, Vector2 size, Vector2 position,
        Vector2? anchor = null)
    {
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor ?? Vector2.up;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    public static Text Label(Transform parent, string value, Vector2 size, Vector2 position,
        int fontSize, TextAnchor align, Color color, bool bold = false)
    {
        var text = new GameObject(value.Length == 0 ? "Texto" : value, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        Rect(text.gameObject, parent, size, position);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.alignment = align;
        text.color = color;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    public static Image Panel(Transform parent, string name, Vector2 size, Vector2 position, Color color, Vector2? anchor = null)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        Rect(image.gameObject, parent, size, position, anchor);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
