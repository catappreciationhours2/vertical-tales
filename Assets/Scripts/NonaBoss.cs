using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Nona the Enkindled - mini boss.
//
// THE PATTERN (what the player learns):
//   1. CHASE    - she walks straight at you.
//   2. WINDUP   - she stops, tracks you and flashes RED. (this is your warning)
//   3. SWING    - she commits to the direction you were in and lunges with the club. Dash sideways / away!
//   4. RECOVERY - she's tired and stands still. This is your window to hit her (and she gets knocked back).
//   Below half health (phase 2): faster, shorter warning, and she does TWO swings in a row.
//
// Sprites are swapped in code (no Animator needed): drag your sliced Nona frames into the arrays below.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class NonaBoss : MonoBehaviour, IDamageable
{
    private enum BossState { Dormant, Chase, Windup, Swing, Recovery, Dead }
    private enum Facing { Down, Up, Left, Right }

    [Header("Health")]
    [SerializeField] private int maxHealth = 300;
    [Tooltip("Name shown on the big boss health bar at the bottom of the screen.")]
    [SerializeField] private string bossDisplayName = "NONA THE ENKINDLED";
    [Range(0.1f, 0.9f)] [SerializeField] private float phase2Threshold = 0.5f;

    [Header("Awareness")]
    [Tooltip("She wakes up when you get this close (or when you hit her).")]
    [SerializeField] private float aggroRange = 7f;

    [Header("Attack Pattern (tune these!)")]
    [SerializeField] private float chaseSpeed = 2.5f;
    [Tooltip("She starts her windup when this close to you.")]
    [SerializeField] private float attackTriggerDistance = 2.2f;
    [Tooltip("Seconds of red flashing before the swing. Longer = easier to dodge.")]
    [SerializeField] private float windupTime = 0.7f;
    [SerializeField] private float swingTime = 0.25f;
    [SerializeField] private float lungeSpeed = 9f;
    [Tooltip("Seconds she stands still after attacking. Longer = bigger window to hit her.")]
    [SerializeField] private float recoveryTime = 1.1f;

    [Header("Attack Hit")]
    [SerializeField] private int attackDamage = 15;
    [Tooltip("How far in front of her the hit circle is centered.")]
    [SerializeField] private float hitReach = 1.4f;
    [SerializeField] private float hitRadius = 0.9f;

    [Header("Phase 2 (below half health)")]
    [SerializeField] private float phase2SpeedMultiplier = 1.3f;
    [SerializeField] private float phase2WindupMultiplier = 0.75f;
    [SerializeField] private Color phase2Tint = new Color(1f, 0.8f, 0.8f, 1f);

    [Header("Feedback")]
    [SerializeField] private Color telegraphColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private Color hitFlashColor = Color.white;
    [SerializeField] private float flashDuration = 0.1f;
    [Tooltip("0 = full knockback, 1 = immune. She is only knocked back during Recovery.")]
    [Range(0f, 1f)] [SerializeField] private float knockbackResistance = 0.5f;
    [SerializeField] private float deathFadeTime = 1.5f;

    [Header("Sprites - walk (drag the 3 frames of each direction)")]
    [SerializeField] private Sprite[] walkDown;
    [SerializeField] private Sprite[] walkUp;
    [SerializeField] private Sprite[] walkLeft;
    [SerializeField] private Sprite[] walkRight;
    [SerializeField] private float walkFps = 7f;

    [Header("Sprites - attack (one per direction)")]
    [SerializeField] private Sprite attackDown;
    [SerializeField] private Sprite attackUp;
    [SerializeField] private Sprite attackLeft;
    [SerializeField] private Sprite attackRight;

    [Header("Events")]
    [Tooltip("Fires when she dies. Hook up Rowan's cutscene / dialog here later.")]
    public UnityEvent onDefeated;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Transform player;
    private PlayerHealth playerHealth;

    private BossState state = BossState.Dormant;
    private Facing facing = Facing.Down;
    private Vector2 lungeDir = Vector2.down;
    private int currentHealth;
    private bool inPhase2;
    private bool provoked;
    private Color baseColor;
    private float walkTimer;
    private Coroutine bossRoutine;
    private Coroutine flashRoutine;

    private float CurrentChaseSpeed => inPhase2 ? chaseSpeed * phase2SpeedMultiplier : chaseSpeed;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();

        // top-down physics setup (same idea as DummyEnemy)
        rb.gravityScale = 0f;
        rb.linearDamping = 8f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    void Start()
    {
        // Once she's been beaten she never comes back (also if you walk out of the arena and return).
        if (GameState.Has(Flags.NonaDefeated))
        {
            Destroy(gameObject);
            return;
        }

        currentHealth = maxHealth;
        baseColor = sr.color;

        playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth == null)
        {
            Debug.LogError("NonaBoss: couldn't find the player. Add the PlayerHealth component to your Player object.");
            enabled = false;
            return;
        }
        player = playerHealth.transform;

        bossRoutine = StartCoroutine(BossRoutine());
    }

    void Update()
    {
        if (state == BossState.Dead) return;
        UpdateSprite();
    }

    void FixedUpdate()
    {
        switch (state)
        {
            case BossState.Chase:
            {
                Vector2 dir = DirToPlayer();
                rb.linearVelocity = dir * CurrentChaseSpeed;
                SetFacing(dir);
                break;
            }
            case BossState.Swing:
                rb.linearVelocity = lungeDir * lungeSpeed;
                break;
            case BossState.Dormant:
            case BossState.Windup:
                rb.linearVelocity = Vector2.zero;
                break;
            // Recovery / Dead: leave velocity alone so knockback plays out and drag slows her down.
        }
    }

    // ---------------------------------------------------------------- the pattern

    private IEnumerator BossRoutine()
    {
        state = BossState.Dormant;
        while (!provoked && DistanceToPlayer() > aggroRange) yield return null;

        GameUI.ShowBossBar(bossDisplayName);

        while (state != BossState.Dead)
        {
            // 1. CHASE until close enough
            state = BossState.Chase;
            while (DistanceToPlayer() > attackTriggerDistance) yield return null;

            // 2 + 3. WINDUP then SWING (twice in phase 2)
            int swings = inPhase2 ? 2 : 1;
            for (int i = 0; i < swings; i++)
            {
                float wind = windupTime * (inPhase2 ? phase2WindupMultiplier : 1f);
                if (i > 0) wind *= 0.5f;    // quicker follow-up swing
                yield return WindupRoutine(wind);
                yield return SwingRoutine();
            }

            // 4. RECOVERY - the punish window
            state = BossState.Recovery;
            yield return new WaitForSeconds(recoveryTime);
        }
    }

    private IEnumerator WindupRoutine(float duration)
    {
        state = BossState.Windup;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            SetFacing(DirToPlayer());   // she tracks you during the warning...
            sr.color = Color.Lerp(baseColor, telegraphColor, Mathf.PingPong(t * 6f, 1f));
            yield return null;
        }
        sr.color = baseColor;

        lungeDir = DirToPlayer();       // ...then commits to that direction. Move out of the way!
        SetFacing(lungeDir);
    }

    private IEnumerator SwingRoutine()
    {
        state = BossState.Swing;
        bool hasHit = false;
        float t = 0f;
        while (t < swingTime)
        {
            t += Time.deltaTime;
            if (!hasHit) hasHit = TryHitPlayer();
            yield return null;
        }
    }

    // Returns true once the swing has found the player (so one swing can only hit once)
    private bool TryHitPlayer()
    {
        Vector2 point = (Vector2)transform.position + lungeDir * hitReach;
        Collider2D[] cols = Physics2D.OverlapCircleAll(point, hitRadius);
        foreach (Collider2D c in cols)
        {
            PlayerHealth ph = c.GetComponentInParent<PlayerHealth>();
            if (ph != null)
            {
                ph.TakeDamage(attackDamage, transform.position);
                return true;
            }
        }
        return false;
    }

    // ---------------------------------------------------------------- taking damage

    public void TakeDamage(int damage, Vector2 attackerPosition, float knockbackForce, bool canKill = true, bool isMomentum = false)
    {
        if (state == BossState.Dead) return;

        provoked = true;
        int before = currentHealth;
        currentHealth -= damage;
        bool blocked = false;
        if (!canKill && currentHealth <= 0)
        {
            currentHealth = 1;      // Mycena can't land the final blow
            blocked = true;
        }
        int dealt = before - currentHealth;
        bool killed = currentHealth <= 0;

        GameUI.SetBossBar(Mathf.Max(currentHealth, 0) / (float)maxHealth);
        HitFeedback.EnemyHit(transform.position + Vector3.up * 0.4f, dealt, isMomentum, blocked, killed);

        if (flashRoutine != null) StopCoroutine(flashRoutine);   // NOT StopAllCoroutines - that would kill her AI
        flashRoutine = StartCoroutine(FlashRoutine());

        // Knockback only while she's recovering (windup/swing have "super armor" so the pattern stays readable)
        if (state == BossState.Recovery)
        {
            Vector2 push = ((Vector2)transform.position - attackerPosition).normalized;
            rb.AddForce(push * knockbackForce * (1f - knockbackResistance), ForceMode2D.Impulse);
        }

        if (currentHealth <= 0)
        {
            StartCoroutine(DieRoutine());
            return;
        }

        if (!inPhase2 && currentHealth <= maxHealth * phase2Threshold)
        {
            inPhase2 = true;
            baseColor = phase2Tint;
            sr.color = baseColor;
        }
    }

    private IEnumerator FlashRoutine()
    {
        sr.color = hitFlashColor;
        yield return new WaitForSeconds(flashDuration);
        sr.color = baseColor;
    }

    private IEnumerator DieRoutine()
    {
        state = BossState.Dead;
        if (bossRoutine != null) StopCoroutine(bossRoutine);
        if (flashRoutine != null) StopCoroutine(flashRoutine);

        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;           // turns off her collider too, so she can't be hit or block you
        GameUI.HideBossBar();

        GameState.Set(Flags.NonaDefeated);
        if (GameEvents.EnemyKilled != null) GameEvents.EnemyKilled();
        for (int i = 0; i < 3; i++) EssencePickup.Spawn(transform.position + (Vector3)(Random.insideUnitCircle * 1.1f));

        if (onDefeated != null) onDefeated.Invoke();

        Color start = baseColor;
        float t = 0f;
        while (t < deathFadeTime)
        {
            t += Time.deltaTime;
            Color c = start;
            c.a = 1f - Mathf.Clamp01(t / deathFadeTime);
            sr.color = c;
            yield return null;
        }

        Destroy(gameObject);
    }

    // ---------------------------------------------------------------- helpers

    private Vector2 DirToPlayer()
    {
        if (player == null) return Vector2.down;
        Vector2 d = (Vector2)(player.position - transform.position);
        return d.sqrMagnitude < 0.0001f ? Vector2.down : d.normalized;
    }

    private float DistanceToPlayer()
    {
        if (player == null) return float.MaxValue;
        return Vector2.Distance(transform.position, player.position);
    }

    private void SetFacing(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
            facing = dir.x > 0f ? Facing.Right : Facing.Left;
        else
            facing = dir.y > 0f ? Facing.Up : Facing.Down;
    }

    private Sprite[] WalkFrames()
    {
        switch (facing)
        {
            case Facing.Up: return walkUp;
            case Facing.Left: return walkLeft;
            case Facing.Right: return walkRight;
            default: return walkDown;
        }
    }

    private Sprite AttackSprite()
    {
        switch (facing)
        {
            case Facing.Up: return attackUp;
            case Facing.Left: return attackLeft;
            case Facing.Right: return attackRight;
            default: return attackDown;
        }
    }

    private void UpdateSprite()
    {
        if (state == BossState.Swing)
        {
            Sprite atk = AttackSprite();
            if (atk != null) sr.sprite = atk;
            return;
        }

        Sprite[] frames = WalkFrames();
        if (frames == null || frames.Length == 0) return;

        if (state == BossState.Chase)
        {
            walkTimer += Time.deltaTime;
            sr.sprite = frames[(int)(walkTimer * walkFps) % frames.Length];
        }
        else
        {
            // standing still (dormant / windup / recovery): use the middle frame as the idle pose
            sr.sprite = frames[frames.Length / 2];
        }
    }

    private Vector2 FacingVector()
    {
        switch (facing)
        {
            case Facing.Up: return Vector2.up;
            case Facing.Left: return Vector2.left;
            case Facing.Right: return Vector2.right;
            default: return Vector2.down;
        }
    }

    // Scene view helper: yellow = wake-up range, orange = where windup starts, red = swing hit circle
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, aggroRange);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, attackTriggerDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere((Vector2)transform.position + FacingVector() * hitReach, hitRadius);
    }
}
