using UnityEngine;

// A fading "ghost" copy of a sprite, left behind while dashing (the blur / afterimage effect).
public class AfterImage : MonoBehaviour
{
    private SpriteRenderer sr;
    private Color startColor;
    private float life;
    private float t;

    public static void Spawn(SpriteRenderer source, Color tint, float life = 0.26f)
    {
        if (source == null || source.sprite == null) return;

        GameObject go = new GameObject("AfterImage");
        go.transform.position = source.transform.position;
        go.transform.rotation = source.transform.rotation;
        go.transform.localScale = source.transform.lossyScale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.flipY = source.flipY;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder - 1;
        sr.color = tint;

        AfterImage a = go.AddComponent<AfterImage>();
        a.sr = sr;
        a.startColor = tint;
        a.life = life;
    }

    private void Update()
    {
        t += Time.deltaTime;
        float k = t / life;
        if (k >= 1f) { Destroy(gameObject); return; }
        sr.color = new Color(startColor.r, startColor.g, startColor.b, startColor.a * (1f - k));
    }
}
