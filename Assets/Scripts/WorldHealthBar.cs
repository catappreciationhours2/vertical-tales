using UnityEngine;

// A small health bar that floats above an enemy. Built entirely from code:
//   WorldHealthBar bar = WorldHealthBar.Attach(transform, 1.0f);   bar.SetFraction(hp / maxHp);
// It stays hidden until the enemy has taken damage (unless alwaysVisible), and has a white "damage trail".
public class WorldHealthBar : MonoBehaviour
{
    private Transform target;
    private Vector3 offset;
    private float width;
    private float height = 0.14f;
    private bool alwaysVisible;

    private Transform bg, trail, fill;
    private float frac = 1f;
    private float trailFrac = 1f;

    public static WorldHealthBar Attach(Transform target, float yOffset, float width = 1.2f, bool alwaysVisible = false)
    {
        GameObject go = new GameObject("WorldHealthBar");
        WorldHealthBar bar = go.AddComponent<WorldHealthBar>();
        bar.target = target;
        bar.offset = new Vector3(0f, yOffset, 0f);
        bar.width = width;
        bar.alwaysVisible = alwaysVisible;
        bar.Build();
        return bar;
    }

    private Transform MakePiece(string name, Color color, int order)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(transform, false);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = UIKit.Pixel;
        sr.color = color;
        sr.sortingOrder = order;
        return g.transform;
    }

    private void Build()
    {
        bg = MakePiece("BG", new Color(0f, 0f, 0f, 0.8f), 300);
        bg.localScale = new Vector3(width + 0.1f, height + 0.1f, 1f);
        trail = MakePiece("Trail", new Color(1f, 1f, 1f, 0.85f), 301);
        fill = MakePiece("Fill", new Color(0.88f, 0.16f, 0.16f, 1f), 302);
        Apply();
        transform.position = target.position + offset;
        gameObject.SetActive(alwaysVisible);
    }

    public void SetFraction(float f)
    {
        frac = Mathf.Clamp01(f);
        if (!gameObject.activeSelf && frac < 1f) gameObject.SetActive(true);
    }

    public void Remove()
    {
        Destroy(gameObject);
    }

    private void Apply()
    {
        fill.localScale = new Vector3(width * frac, height, 1f);
        fill.localPosition = new Vector3(-(width * (1f - frac)) * 0.5f, 0f, 0f);
        trail.localScale = new Vector3(width * trailFrac, height, 1f);
        trail.localPosition = new Vector3(-(width * (1f - trailFrac)) * 0.5f, 0f, 0f);
    }

    private void LateUpdate()
    {
        if (target == null) { Destroy(gameObject); return; }
        transform.position = target.position + offset;
        transform.rotation = Quaternion.identity;
        trailFrac = Mathf.MoveTowards(trailFrac, frac, Time.deltaTime * 0.7f);
        Apply();
    }
}
