using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Put this on the Player (the same object that has PlayerMovement).
//
// EACH CHARACTER HAS THEIR OWN HEALTH (stored in GameState, so it survives scene changes).
//
// The "downed" rules from the design doc:
//   1. When the active character hits 0 they are DOWN. The game switches to the other one automatically.
//   2. A downed character can't be switched to until they have recovered to 30% health.
//      They recover slowly on their own, or faster if Mycena heals them with essence (key H).
//   3. If both are down at the same time, it's game over: the scene restarts with both at full health.
//      (Osseon down -> Mycena down = defeat.   Mycena down first -> Osseon free to fall too = defeat.)
// Dashing (Osseon's dodge) = no damage.
public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    // A downed character stands back up at this fraction of their max health.
    public const float ReviveFraction = 0.3f;

    [Header("Health (each character has their own pool)")]
    [SerializeField] private int osseonMaxHealth = 100;
    [SerializeField] private int mycenaMaxHealth = 100;
    [SerializeField] private float invulnerableTime = 0.8f;   // grace period after being hit

    [Header("Downed / healing")]
    [Tooltip("A downed character slowly gets back up on their own at this rate (health per second).")]
    [SerializeField] private float downedRegenPerSecond = 2f;
    [Tooltip("Pressing the Heal key spends ALL stored essence. Each essence heals this much.")]
    [SerializeField] private int healPerEssence = 35;

    [Header("Feedback")]
    [SerializeField] private Color hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private float flashDuration = 0.12f;

    [Header("Death (both down)")]
    [SerializeField] private float deathFadeTime = 1.2f;

    private float invulnerableUntil;
    private bool dead;
    private float[] regenBuffer = new float[2];

    private PlayerMovement movement;
    private Rigidbody2D rb;
    private SpriteRenderer[] renderers;
    private Color[] originalColors;
    private Coroutine flashRoutine;

    public bool IsDead { get { return dead; } }

    void Awake()
    {
        Instance = this;
        movement = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody2D>();

        // Include inactive children so the character we're not using right now is covered too
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) originalColors[i] = renderers[i].color;

        GameState.MaxHP[GameState.Osseon] = osseonMaxHealth;
        GameState.MaxHP[GameState.Mycena] = mycenaMaxHealth;
        if (!GameState.HealthInitialised)
        {
            GameState.HP[GameState.Osseon] = osseonMaxHealth;
            GameState.HP[GameState.Mycena] = mycenaMaxHealth;
            GameState.HealthInitialised = true;
        }
        for (int i = 0; i < 2; i++) GameState.HP[i] = Mathf.Min(GameState.HP[i], GameState.MaxHP[i]);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (dead) return;

        // downed characters slowly get back up
        for (int i = 0; i < 2; i++)
        {
            if (!GameState.Downed[i]) continue;
            regenBuffer[i] += downedRegenPerSecond * Time.deltaTime;
            int add = Mathf.FloorToInt(regenBuffer[i]);
            if (add > 0)
            {
                regenBuffer[i] -= add;
                AddHealth(i, add);
            }
        }
    }

    public int ReviveThreshold(int index)
    {
        return Mathf.CeilToInt(GameState.MaxHP[index] * ReviveFraction);
    }

    // ------------------------------------------------------------------ taking damage

    // Called by enemies. Returns true if the hit actually landed.
    public bool TakeDamage(int damage, Vector2 sourcePosition)
    {
        if (dead) return false;
        if (GameState.Transitioning) return false;
        if (Time.time < invulnerableUntil) return false;
        if (movement != null && movement.IsDodging) return false;   // dash = dodge

        int idx = GameState.ActiveCharacter;
        GameState.HP[idx] = Mathf.Max(GameState.HP[idx] - damage, 0);
        invulnerableUntil = Time.time + invulnerableTime;
        HitFeedback.PlayerHit(transform.position, damage);

        if (GameState.HP[idx] <= 0)
        {
            Down(idx);
        }
        else
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());
        }
        return true;
    }

    // Puts a character into the downed state (also used by the corridor tutorial).
    public void Down(int index)
    {
        if (dead) return;
        GameState.HP[index] = 0;
        GameState.Downed[index] = true;
        regenBuffer[index] = 0f;
        if (GameEvents.CharacterDowned != null) GameEvents.CharacterDowned(index);

        int other = 1 - index;
        if (GameState.Downed[other])
        {
            StartCoroutine(DieRoutine());
            return;
        }

        string down = GameState.CharacterName(index);
        string up = GameState.CharacterName(other);
        GameUI.Notify(down + " is down! " + up + " takes over. " + down + " can't return until recovered.", 4.5f);

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine());

        if (movement != null) movement.ForceSwitchTo(other);
    }

    // ------------------------------------------------------------------ healing

    // Heal key: Mycena spends ALL stored essence on whoever is hurt the most.
    public void TryHeal()
    {
        if (dead) return;

        if (GameState.Essence <= 0)
        {
            GameUI.Notify("No essence stored. Osseon collects it from fallen enemies.");
            return;
        }
        if (GameState.Downed[GameState.Mycena])
        {
            GameUI.Notify("Mycena is down and can't heal.");
            return;
        }

        int target = -1;
        float lowest = 2f;
        for (int i = 0; i < 2; i++)
        {
            if (GameState.HP[i] >= GameState.MaxHP[i]) continue;
            float f = GameState.HP[i] / (float)GameState.MaxHP[i];
            if (f < lowest) { lowest = f; target = i; }
        }
        if (target < 0)
        {
            GameUI.Notify("Both of you are at full health.");
            return;
        }

        int amount = GameState.Essence * healPerEssence;
        GameState.Essence = 0;
        int before = GameState.HP[target];
        AddHealth(target, amount);
        HitFeedback.Healed(transform.position, GameState.HP[target] - before);
        GameUI.Notify("Mycena heals " + GameState.CharacterName(target) + ".", 2.2f);
        if (GameEvents.PlayerHealed != null) GameEvents.PlayerHealed();
    }

    private void AddHealth(int index, int amount)
    {
        GameState.HP[index] = Mathf.Min(GameState.HP[index] + amount, GameState.MaxHP[index]);

        if (GameState.Downed[index] && GameState.HP[index] >= ReviveThreshold(index))
        {
            GameState.Downed[index] = false;
            GameUI.Notify(GameState.CharacterName(index) + " can fight again!", 3f);
            if (GameEvents.CharacterRevived != null) GameEvents.CharacterRevived(index);
        }
    }

    // ------------------------------------------------------------------ visuals + death

    private IEnumerator FlashRoutine()
    {
        for (int i = 0; i < renderers.Length; i++) renderers[i].color = hitFlashColor;
        yield return new WaitForSeconds(flashDuration);
        for (int i = 0; i < renderers.Length; i++) renderers[i].color = originalColors[i];
    }

    private IEnumerator DieRoutine()
    {
        dead = true;
        if (movement != null) movement.enabled = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        GameUI.Notify("Both of you have fallen...", 3f);

        float t = 0f;
        while (t < deathFadeTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / deathFadeTime);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].color = Color.Lerp(originalColors[i], Color.black, k);
            yield return null;
        }

        // restart this room with both at full health (the spawn point stays the same)
        GameUI.GoToScene(SceneManager.GetActiveScene().name, GameState.SpawnId, () => GameState.RestoreAllHealth());
    }
}
