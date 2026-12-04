using TMPro;
using UnityEngine;

// Stand-in "art" so rooms are playable before you draw them: coloured blocks with a name label above.
// Replace any of these with your real sprites later (just swap the Sprite on the Body child).
public static class Placeholders
{
    public static TextMeshPro MakeLabel(Transform parent, string text, Vector3 localPosition, float size = 1f)
    {
        GameObject go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        TextMeshPro t = go.AddComponent<TextMeshPro>();
        t.text = text;
        t.fontSize = 3f * size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1f, 0.95f, 0.8f, 1f);
        t.fontStyle = FontStyles.Bold;
        t.rectTransform.sizeDelta = new Vector2(8f, 1.2f);
        t.sortingOrder = 60;
        go.transform.localPosition = localPosition;
        return t;
    }

    // Returns an UNSCALED root object (safe to put colliders / scripts on) with a "Body" child and a "Label" child.
    public static GameObject MakeActor(string name, Vector3 position, Vector2 size, Color color, string label,
        Sprite sprite = null, Transform parent = null)
    {
        GameObject root = new GameObject(name);
        if (parent != null) root.transform.SetParent(parent, false);
        root.transform.position = position;

        GameObject body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer sr = body.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : UIKit.Pixel;
        sr.color = color;
        sr.sortingOrder = -1;

        if (!string.IsNullOrEmpty(label))
            MakeLabel(root.transform, label, new Vector3(0f, size.y * 0.5f + 0.35f, 0f), 0.9f);

        return root;
    }

    // A flat coloured rectangle (floors, walls). Pass a real white Sprite asset when building scenes in the editor.
    public static GameObject MakeBlock(string name, Vector3 position, Vector2 size, Color color, int sortingOrder,
        Sprite sprite = null, Transform parent = null)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : UIKit.Pixel;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return go;
    }
}
