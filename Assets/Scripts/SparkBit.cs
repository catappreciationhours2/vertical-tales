using UnityEngine;

// A tiny square spark that flies outward and fades. SparkBit.Burst(...) makes a handful of them.
public class SparkBit : MonoBehaviour
{
    private SpriteRenderer sr;
    private Vector2 velocity;
    private float life;
    private float t;
    private float size;
    private Color color;

    public static void Burst(Vector3 pos, Color color, int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject("Spark");
            go.transform.position = pos + (Vector3)(Random.insideUnitCircle * 0.15f);
            SparkBit s = go.AddComponent<SparkBit>();
            s.sr = go.AddComponent<SpriteRenderer>();
            s.sr.sprite = UIKit.Pixel;
            s.sr.sortingOrder = 450;
            s.color = color;
            s.sr.color = color;
            s.size = Random.Range(0.07f, 0.17f);
            s.life = Random.Range(0.22f, 0.4f);
            s.velocity = Random.insideUnitCircle.normalized * Random.Range(2.5f, 6.5f);
            go.transform.localScale = Vector3.one * s.size;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
        }
    }

    private void Update()
    {
        if (GameState.Paused) return;

        float dt = Time.unscaledDeltaTime;
        t += dt;
        float k = t / life;
        if (k >= 1f) { Destroy(gameObject); return; }

        transform.position += (Vector3)(velocity * dt);
        velocity *= Mathf.Clamp01(1f - 7f * dt);
        transform.localScale = Vector3.one * size * (1f - k);
        sr.color = new Color(color.r, color.g, color.b, 1f - k);
    }
}
