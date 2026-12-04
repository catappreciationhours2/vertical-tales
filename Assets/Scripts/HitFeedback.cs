using System.Collections;
using UnityEngine;

// One-stop "juice" for combat: floating damage numbers, sparks, screen shake, a tiny freeze-frame ("hit stop") and a hit sound.
// Enemies call EnemyHit(...) when they get hit, the player's health calls PlayerHit(...).
public static class HitFeedback
{
    public static Vector2 ShakeOffset { get { return FeedbackRunner.Offset; } }

    public static void Shake(float amount) { FeedbackRunner.Get().AddShake(amount); }
    public static void HitStop(float seconds) { FeedbackRunner.Get().StartHitStop(seconds); }

    public static void EnemyHit(Vector3 worldPos, int dealt, bool momentum, bool finisherBlocked, bool killed)
    {
        Color c = momentum ? new Color(1f, 0.62f, 0.1f) : Color.white;
        string label = dealt.ToString();
        if (momentum) label += "!";

        Vector3 p = worldPos + new Vector3(Random.Range(-0.25f, 0.25f), 0.55f, 0f);
        FloatingText.Spawn(p, label, c, momentum ? 1.5f : 1.1f);
        SparkBit.Burst(worldPos, momentum ? new Color(1f, 0.7f, 0.2f) : Color.white, momentum ? 12 : 7);

        Shake(momentum ? 0.12f : 0.06f);
        if (killed) Shake(0.2f);
        HitStop(momentum ? 0.07f : 0.04f);
        int who = PlayerMovement.Instance != null ? PlayerMovement.Instance.CurrentCharacterIndex : 0;
        AudioManager.Sfx(GameAssets.Instance.HitFor(who));

        if (momentum)
            FloatingText.Spawn(worldPos + new Vector3(0f, 1.05f, 0f), "MOMENTUM", new Color(1f, 0.8f, 0.3f), 0.6f, 0.7f);

        if (finisherBlocked)
        {
            FloatingText.Spawn(worldPos + new Vector3(0f, 1.3f, 0f), "CAN'T FINISH", new Color(0.8f, 0.6f, 1f), 0.8f, 1.2f);
            if (GameEvents.MycenaBlockedFinisher != null) GameEvents.MycenaBlockedFinisher();
        }
        if (GameEvents.EnemyHitLanded != null) GameEvents.EnemyHitLanded(momentum);
    }

    public static void PlayerHit(Vector3 worldPos, int dealt)
    {
        FloatingText.Spawn(worldPos + new Vector3(0f, 0.9f, 0f), "-" + dealt, new Color(1f, 0.3f, 0.3f), 1.3f);
        SparkBit.Burst(worldPos, new Color(1f, 0.3f, 0.3f), 9);
        Shake(0.14f);
        HitStop(0.05f);
        AudioManager.Sfx(GameAssets.Instance.hurtSfx);
    }

    public static void Healed(Vector3 worldPos, int amount)
    {
        FloatingText.Spawn(worldPos + new Vector3(0f, 0.9f, 0f), "+" + amount, new Color(0.5f, 1f, 0.55f), 1.3f, 1.1f);
        SparkBit.Burst(worldPos, new Color(0.5f, 1f, 0.55f), 14);
        AudioManager.Sfx(GameAssets.Instance.healSfx);
    }
}

// Invisible helper that lives forever. Runs the screen shake and the freeze-frame.
public class FeedbackRunner : MonoBehaviour
{
    private static FeedbackRunner inst;
    public static Vector2 Offset;

    private float shake;
    private Coroutine stopRoutine;

    public static FeedbackRunner Get()
    {
        if (inst == null)
        {
            GameObject go = new GameObject("FeedbackRunner");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<FeedbackRunner>();
        }
        return inst;
    }

    public void AddShake(float amount)
    {
        shake = Mathf.Max(shake, amount);
    }

    private void Update()
    {
        if (shake > 0.001f && !GameState.Paused)
        {
            Offset = Random.insideUnitCircle * shake;
            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 0.7f);
        }
        else
        {
            shake = 0f;
            Offset = Vector2.zero;
        }
    }

    public void StartHitStop(float seconds)
    {
        if (GameState.Paused) return;
        if (stopRoutine != null) StopCoroutine(stopRoutine);
        stopRoutine = StartCoroutine(HitStopRoutine(seconds));
    }

    private IEnumerator HitStopRoutine(float seconds)
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(seconds);
        if (!GameState.Paused) Time.timeScale = 1f;
        stopRoutine = null;
    }
}
