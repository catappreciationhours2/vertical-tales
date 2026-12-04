using TMPro;
using UnityEngine;

// A number / word that pops up in the world, floats up and fades. Created by FloatingText.Spawn(...).
public class FloatingText : MonoBehaviour
{
    private TextMeshPro tmp;
    private Color baseColor;
    private Vector3 startPos;
    private float t;
    private float duration;
    private float baseScale = 1f;

    public static void Spawn(Vector3 pos, string text, Color color, float size = 1f, float duration = 0.85f)
    {
        GameObject go = new GameObject("FloatingText");
        FloatingText ft = go.AddComponent<FloatingText>();
        ft.tmp = go.AddComponent<TextMeshPro>();
        ft.tmp.text = text;
        ft.tmp.fontSize = 3.2f * size;
        ft.tmp.alignment = TextAlignmentOptions.Center;
        ft.tmp.fontStyle = FontStyles.Bold;
        ft.tmp.color = color;
        ft.tmp.rectTransform.sizeDelta = new Vector2(8f, 2f);
        ft.tmp.sortingOrder = 500;
        ft.tmp.outlineWidth = 0.22f;
        ft.tmp.outlineColor = new Color32(0, 0, 0, 255);

        go.transform.position = pos;
        ft.startPos = pos;
        ft.baseColor = color;
        ft.duration = duration;
    }

    private void Update()
    {
        if (GameState.Paused) return;

        t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(t / duration);

        float ease = 1f - (1f - k) * (1f - k);
        transform.position = startPos + new Vector3(0f, 0.9f * ease, 0f);

        float pop = 1f + 0.35f * Mathf.Max(0f, 1f - k * 7f);
        transform.localScale = Vector3.one * baseScale * pop;

        float alpha = k > 0.55f ? 1f - (k - 0.55f) / 0.45f : 1f;
        tmp.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);

        if (k >= 1f) Destroy(gameObject);
    }
}
