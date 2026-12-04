using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tiny helpers for building UI from code, plus a few procedurally drawn sprites
// (white pixel, circle, gear icon, arrow) so you don't need any art for bars and icons.
public static class UIKit
{
    private static Sprite pixel, circle, gear, arrowDown;

    private static Sprite MakeSprite(int w, int h, float ppu, Func<int, int, float> alphaAt, FilterMode filter)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = filter;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alphaAt(x, y))));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
    }

    // 1 x 1 unit solid white square (tint it with a color)
    public static Sprite Pixel
    {
        get
        {
            if (pixel == null) pixel = MakeSprite(1, 1, 1f, (x, y) => 1f, FilterMode.Point);
            return pixel;
        }
    }

    // Soft glowing dot, 1 unit wide
    public static Sprite Circle
    {
        get
        {
            if (circle == null)
                circle = MakeSprite(32, 32, 32f, (x, y) =>
                {
                    float dx = (x - 15.5f) / 16f, dy = (y - 15.5f) / 16f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    return d >= 1f ? 0f : Mathf.Clamp01((1f - d) * 5f);
                }, FilterMode.Bilinear);
            return circle;
        }
    }

    // Settings gear icon
    public static Sprite Gear
    {
        get
        {
            if (gear == null)
                gear = MakeSprite(128, 128, 100f, (x, y) =>
                {
                    float dx = x - 63.5f, dy = y - 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float outer = Mathf.Sin(ang * 8f) > 0f ? 60f : 49f;
                    float a = Mathf.Clamp01(outer - r) * Mathf.Clamp01(r - 20f);
                    return a;
                }, FilterMode.Bilinear);
            return gear;
        }
    }

    // Down-pointing triangle (continue arrow / explore arrow)
    public static Sprite ArrowDown
    {
        get
        {
            if (arrowDown == null)
                arrowDown = MakeSprite(64, 64, 64f, (x, y) =>
                {
                    float half = (y - 8f) / 48f * 28f;
                    if (y < 8 || y > 56) return 0f;
                    return Mathf.Abs(x - 31.5f) <= half ? 1f : 0f;
                }, FilterMode.Bilinear);
            return arrowDown;
        }
    }

    // ------------------------------------------------------------------ layout helpers

    public static RectTransform NewRect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Anchor + pivot at the same point; pos is relative to that point.
    public static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        r.anchorMin = anchor;
        r.anchorMax = anchor;
        r.pivot = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    public static void Stretch(RectTransform r, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(left, bottom);
        r.offsetMax = new Vector2(-right, -top);
    }

    public static Image Img(Transform parent, string name, Color color, Sprite sprite = null, bool raycast = false)
    {
        RectTransform r = NewRect(parent, name);
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    public static TextMeshProUGUI Txt(Transform parent, string name, string text, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
    {
        RectTransform r = NewRect(parent, name);
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        return t;
    }

    public static Canvas MakeCanvas(Transform parent, string name, int sortingOrder, bool raycaster)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(parent, false);
        Canvas c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = sortingOrder;
        CanvasScaler cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        if (raycaster) go.AddComponent<GraphicRaycaster>();
        return c;
    }

    public static Button MakeButton(Transform parent, string label, Vector2 size, UnityAction onClick, float fontSize = 28f)
    {
        Image img = Img(parent, "Button_" + label, new Color(0.30f, 0.20f, 0.12f, 0.95f), null, true);
        img.rectTransform.sizeDelta = size;
        Outline ol = img.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(1f, 0.8f, 0.5f, 0.55f);
        ol.effectDistance = new Vector2(2f, -2f);

        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        cb.selectedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        b.colors = cb;
        Navigation nav = new Navigation();
        nav.mode = Navigation.Mode.None;
        b.navigation = nav;

        TextMeshProUGUI t = Txt(img.transform, "Label", label, fontSize, Color.white);
        Stretch(t.rectTransform, 6f, 2f, 6f, 2f);

        b.onClick.AddListener(() =>
        {
            AudioManager.Click();
            if (onClick != null) onClick();
        });
        return b;
    }

    public static SimpleSlider MakeSlider(Transform parent, Vector2 size, float initial, Action<float> onChanged)
    {
        Image bg = Img(parent, "Slider", new Color(0.05f, 0.04f, 0.03f, 0.95f), null, true);
        bg.rectTransform.sizeDelta = size;

        Image fill = Img(bg.transform, "Fill", new Color(0.95f, 0.6f, 0.2f, 1f));
        Stretch(fill.rectTransform);

        Image knob = Img(bg.transform, "Knob", new Color(1f, 0.93f, 0.8f, 1f));
        knob.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        knob.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        knob.rectTransform.anchoredPosition = Vector2.zero;
        knob.rectTransform.sizeDelta = new Vector2(20f, size.y + 16f);

        SimpleSlider s = bg.gameObject.AddComponent<SimpleSlider>();
        s.track = bg.rectTransform;
        s.fill = fill.rectTransform;
        s.knob = knob.rectTransform;
        s.onChanged = onChanged;
        s.SetValue(initial, false);
        return s;
    }
}

// A draggable 0..1 slider built from plain Images (no Unity Slider hierarchy needed).
public class SimpleSlider : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public RectTransform track;
    public RectTransform fill;
    public RectTransform knob;
    public float value;
    public Action<float> onChanged;

    public void SetValue(float v, bool notify)
    {
        value = Mathf.Clamp01(v);
        if (fill != null) fill.anchorMax = new Vector2(value, 1f);
        if (knob != null)
        {
            knob.anchorMin = new Vector2(value, 0.5f);
            knob.anchorMax = new Vector2(value, 0.5f);
            knob.anchoredPosition = Vector2.zero;
        }
        if (notify && onChanged != null) onChanged(value);
    }

    public void OnPointerDown(PointerEventData e) { Apply(e); }
    public void OnDrag(PointerEventData e) { Apply(e); }

    private void Apply(PointerEventData e)
    {
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out local))
        {
            float v = (local.x - track.rect.xMin) / Mathf.Max(1f, track.rect.width);
            SetValue(v, true);
        }
    }
}
