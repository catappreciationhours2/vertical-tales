using UnityEngine;

// Life essence left behind by a fallen enemy. Osseon collects it by walking over it;
// Mycena can then spend ALL stored essence to heal (key H). Spawned from code: EssencePickup.Spawn(position).
public class EssencePickup : MonoBehaviour
{
    private SpriteRenderer sr;
    private Vector3 basePos;
    private float t;
    private bool collected;

    public static void Spawn(Vector3 position)
    {
        GameObject go = new GameObject("Essence");
        go.transform.position = position;
        EssencePickup e = go.AddComponent<EssencePickup>();
        e.Setup();
    }

    private void Setup()
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = UIKit.Circle;
        sr.color = new Color(0.5f, 1f, 0.8f, 0.95f);
        sr.sortingOrder = 120;
        transform.localScale = Vector3.one * 0.7f;
        basePos = transform.position;
        t = Random.value * 6f;

        if (!GameState.Has("EssenceTip"))
        {
            GameState.Set("EssenceTip");
            GameUI.Notify("Essence! Walk over it as Osseon to collect it. Mycena spends it to heal.", 4.5f);
        }
    }

    private void Update()
    {
        if (collected || GameState.Paused) return;

        t += Time.deltaTime;
        transform.position = basePos + new Vector3(0f, Mathf.Sin(t * 3f) * 0.08f, 0f);
        float pulse = 0.7f + 0.12f * Mathf.Sin(t * 5f);
        transform.localScale = Vector3.one * pulse;

        PlayerMovement pm = PlayerMovement.Instance;
        if (pm == null) return;

        // The design doc: Osseon reaps essence from the fallen.
        bool osseonActive = GameState.ActiveCharacter == GameState.Osseon;
        if (osseonActive && Vector2.Distance(pm.transform.position, transform.position) < 0.9f)
        {
            collected = true;
            GameState.Essence += 1;
            HitFeedback_Collected();
            Destroy(gameObject);
        }
    }

    private void HitFeedback_Collected()
    {
        FloatingText.Spawn(transform.position + Vector3.up * 0.5f, "+1 ESSENCE", new Color(0.55f, 1f, 0.85f), 0.9f, 1.0f);
        SparkBit.Burst(transform.position, new Color(0.55f, 1f, 0.85f), 8);
        AudioManager.Sfx(GameAssets.Instance.essenceSfx);
        if (GameEvents.EssenceCollected != null) GameEvents.EssenceCollected();
    }
}
