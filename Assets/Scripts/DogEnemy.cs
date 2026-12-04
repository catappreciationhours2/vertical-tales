using System.Collections;
using UnityEngine;

// The corrupted dog. Deliberately simple and easy to beat:
//   IDLE   - waits until you get close (or you hit it)
//   CHASE  - trots straight at you
//   WINDUP - stops and flashes yellow for half a second (your warning - hit it or dash away)
//   LUNGE  - a short fast bite toward where you were
//   RECOVER- stands still for a moment (free hits!)
// Needs: Rigidbody2D, a Collider2D, a SpriteRenderer, and the "Enemy" layer. The setup tool makes a prefab with all of that.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class DogEnemy : MonoBehaviour, IDamageable
{
    private enum State { Idle, Chase, Windup, Lunge, Recover, Dead }

    [Header("Health")]
    [SerializeField] private int maxHealth = 24;

    [Header("Movement")]
    [SerializeField] private float chaseSpeed = 2.3f;
    [Tooltip("Wakes up when you get this close (or when you hit it).")]
    [SerializeField] private float aggroRange = 14f;

    [Header("Attack")]
    [SerializeField] private float attackTriggerDistance = 1.5f;
    [Tooltip("Seconds of yellow flashing before the bite. Longer = easier.")]
    [SerializeField] private float windupTime = 0.5f;
    [SerializeField] private float lungeTime = 0.2f;
    [SerializeField] private float lungeSpeed = 7f;
    [SerializeField] private float recoverTime = 0.8f;
    [SerializeField] private int damage = 8;
    [SerializeField] private float hitReach = 0.6f;
    [SerializeField] private float hitRadius = 0.7f;

    [Header("Feedback")]
    [SerializeField] private Color telegraphColor = new Color(1f, 0.85f, 0.2f, 1f);
    [SerializeField] private Color hitFlashColor = Color.white;
    [SerializeField] private float flashDuration = 0.1f;
    [Range(0f, 1f)] [SerializeField] private float knockbackResistance = 0.2f;
    [SerializeField] private float healthBarHeight = 0.9f;
    [SerializeField] private float healthBarWidth = 1.1f;

    // ---- ANIMATION LISTS (same idea as Nona). Drag the sprites of each row in, in the order they should play.
    // You can fill these by hand, or let  Tools > Game Setup > Fill Dog Animations  do it from your sheet.
    // Any list you leave empty is simply skipped. This same block is the template for every enemy.
    [Header("Walk animation (frames play left to right while chasing)")]
    [SerializeField] private Sprite[] walkUp;
    [SerializeField] private Sprite[] walkDown;
    [SerializeField] private Sprite[] walkLeft;
    [SerializeField] private Sprite[] walkRight;
    [SerializeField] private float walkFps = 8f;

    [Header("Attack animation (spread over the wind-up + bite, so it ends on the bite)")]
    [SerializeField] private Sprite[] attackUp;
    [SerializeField] private Sprite[] attackDown;
    [SerializeField] private Sprite[] attackLeft;
    [SerializeField] private Sprite[] attackRight;

    [Header("Simple fallback (only used if the lists above are all empty)")]
    [Tooltip("One list of walk frames for every direction.")]
    [SerializeField] private Sprite[] frames;
    [Tooltip("Tick if the fallback artwork faces RIGHT. It gets flipped when running left.")]
    [SerializeField] private bool spritesFaceRight = true;

    // Used by the corridor tutorial: while true, hits can't kill this dog (it stays at 1 HP).
    [HideInInspector] public bool protectedFromKill;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private WorldHealthBar healthBar;
    private PlayerHealth player;

    private State state = State.Idle;
    private int currentHealth;
    private bool provoked;
    private Color baseColor;
    private Vector2 lungeDir = Vector2.down;
    private float facingX = 1f;
    private Vector2 facing = Vector2.down;
    private float attackTimer;
    private float walkTimer;
    private Coroutine aiRoutine;
    private Coroutine flashRoutine;

    public int CurrentHealth { get { return currentHealth; } }
    public int MaxHealth { get { return maxHealth; } }
    public bool IsDead { get { return state == State.Dead; } }

    // Makes the dog notice you right away (the spawner calls this).
    public void Wake() { provoked = true; }

    public void SetMaxHealth(int hp)
    {
        maxHealth = hp;
        currentHealth = hp;
    }

    private PlayerHealth Player
    {
        get
        {
            if (player == null) player = PlayerHealth.Instance;
            if (player == null) player = FindAnyObjectByType<PlayerHealth>();
            return player;
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        rb.gravityScale = 0f;
        rb.linearDamping = 8f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        currentHealth = maxHealth;
        baseColor = sr.color;
    }

    void Start()
    {
        healthBar = WorldHealthBar.Attach(transform, healthBarHeight, healthBarWidth);
        aiRoutine = StartCoroutine(AI());
    }

    void Update()
    {
        if (state == State.Dead) return;

        if (HasDirectionalSprites())
        {
            UpdateDirectionalSprite();
            sr.flipX = false;
            return;
        }

        if (frames != null && frames.Length > 0)
        {
            int index = 0;
            if (state == State.Chase)
            {
                walkTimer += Time.deltaTime;
                index = (int)(walkTimer * walkFps) % frames.Length;
            }
            sr.sprite = frames[index];
        }
        sr.flipX = spritesFaceRight ? facingX < 0f : facingX > 0f;
    }

    // ------------------------------------------------------------------ animation

    private bool HasDirectionalSprites()
    {
        return Has(walkUp) || Has(walkDown) || Has(walkLeft) || Has(walkRight) ||
               Has(attackUp) || Has(attackDown) || Has(attackLeft) || Has(attackRight);
    }

    private static bool Has(Sprite[] a) { return a != null && a.Length > 0; }

    // 0 = up, 1 = down, 2 = left, 3 = right
    private int FacingIndex()
    {
        if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y)) return facing.x < 0f ? 2 : 3;
        return facing.y > 0f ? 0 : 1;
    }

    private Sprite[] Pick(int dir, Sprite[] up, Sprite[] down, Sprite[] left, Sprite[] right)
    {
        Sprite[] want = dir == 0 ? up : dir == 1 ? down : dir == 2 ? left : right;
        if (Has(want)) return want;
        // this direction wasn't filled in: use any other one so the dog never goes invisible
        if (Has(down)) return down;
        if (Has(left)) return left;
        if (Has(right)) return right;
        return up;
    }

    private void UpdateDirectionalSprite()
    {
        int dir = FacingIndex();

        if (state == State.Windup || state == State.Lunge)
        {
            attackTimer += Time.deltaTime;
            Sprite[] set = Pick(dir, attackUp, attackDown, attackLeft, attackRight);
            if (Has(set))
            {
                float total = Mathf.Max(0.01f, windupTime + lungeTime);
                int idx = Mathf.Clamp((int)(attackTimer / total * set.Length), 0, set.Length - 1);
                sr.sprite = set[idx];
                return;
            }
        }

        Sprite[] walk = Pick(dir, walkUp, walkDown, walkLeft, walkRight);
        if (!Has(walk)) return;
        int w = 0;
        if (state == State.Chase)
        {
            walkTimer += Time.deltaTime;
            w = (int)(walkTimer * walkFps) % walk.Length;
        }
        sr.sprite = walk[w];
    }

    void FixedUpdate()
    {
        switch (state)
        {
            case State.Chase:
            {
                Vector2 dir = DirToPlayer();
                if (dir.sqrMagnitude > 0.0001f) facing = dir;
                rb.linearVelocity = dir * chaseSpeed;
                if (Mathf.Abs(dir.x) > 0.05f) facingX = Mathf.Sign(dir.x);
                break;
            }
            case State.Lunge:
                rb.linearVelocity = lungeDir * lungeSpeed;
                break;
            case State.Idle:
            case State.Windup:
                rb.linearVelocity = Vector2.zero;
                break;
            // Recover / Dead: leave the velocity alone so knockback plays out
        }
    }

    // ------------------------------------------------------------------ behaviour

    private IEnumerator AI()
    {
        state = State.Idle;
        while (!provoked && (Player == null || DistanceToPlayer() > aggroRange)) yield return null;

        while (state != State.Dead)
        {
            // don't keep biting a player who is already out of the fight
            while (Player == null || Player.IsDead) yield return null;

            state = State.Chase;
            while (DistanceToPlayer() > attackTriggerDistance) yield return null;

            // WINDUP (the warning)
            state = State.Windup;
            attackTimer = 0f;
            AudioManager.Sfx(GameAssets.Instance.dogBarkSfx);
            float t = 0f;
            while (t < windupTime)
            {
                t += Time.deltaTime;
                Vector2 d = DirToPlayer();
                if (d.sqrMagnitude > 0.0001f) facing = d;
                if (Mathf.Abs(d.x) > 0.05f) facingX = Mathf.Sign(d.x);
                sr.color = Color.Lerp(baseColor, telegraphColor, Mathf.PingPong(t * 8f, 1f));
                yield return null;
            }
            sr.color = baseColor;

            // LUNGE
            lungeDir = DirToPlayer();
            if (lungeDir.sqrMagnitude > 0.0001f) facing = lungeDir;
            state = State.Lunge;
            float lt = 0f;
            bool hit = false;
            while (lt < lungeTime)
            {
                lt += Time.deltaTime;
                if (!hit) hit = TryBite();
                yield return null;
            }

            // RECOVER
            state = State.Recover;
            yield return new WaitForSeconds(recoverTime);
        }
    }

    private bool TryBite()
    {
        Vector2 point = (Vector2)transform.position + lungeDir * hitReach;
        Collider2D[] cols = Physics2D.OverlapCircleAll(point, hitRadius);
        foreach (Collider2D c in cols)
        {
            PlayerHealth ph = c.GetComponentInParent<PlayerHealth>();
            if (ph != null)
            {
                ph.TakeDamage(damage, transform.position);
                return true;
            }
        }
        return false;
    }

    // ------------------------------------------------------------------ taking damage

    public void TakeDamage(int dmg, Vector2 attackerPosition, float knockbackForce, bool canKill = true, bool isMomentum = false)
    {
        if (state == State.Dead) return;

        provoked = true;
        int before = currentHealth;
        currentHealth -= dmg;

        bool blocked = false;
        if (currentHealth <= 0 && (!canKill || protectedFromKill))
        {
            currentHealth = 1;
            blocked = !canKill;     // only Mycena's blocked finisher shows the "CAN'T FINISH" text
        }
        int dealt = before - currentHealth;
        bool killed = currentHealth <= 0;

        HitFeedback.EnemyHit(transform.position, dealt, isMomentum, blocked, killed);
        if (healthBar != null) healthBar.SetFraction(Mathf.Max(currentHealth, 0) / (float)maxHealth);

        if (flashRoutine != null) StopCoroutine(flashRoutine);   // NOT StopAllCoroutines: that would stop the AI
        flashRoutine = StartCoroutine(FlashRoutine());

        if (state != State.Windup)   // a winding-up dog holds its ground
        {
            Vector2 push = ((Vector2)transform.position - attackerPosition).normalized;
            rb.AddForce(push * knockbackForce * (1f - knockbackResistance), ForceMode2D.Impulse);
        }

        if (killed) StartCoroutine(DieRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        sr.color = hitFlashColor;
        yield return new WaitForSeconds(flashDuration);
        if (state != State.Dead) sr.color = baseColor;
    }

    private IEnumerator DieRoutine()
    {
        state = State.Dead;
        if (aiRoutine != null) StopCoroutine(aiRoutine);
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;               // can't be hit or block you any more
        if (healthBar != null) healthBar.Remove();

        if (GameEvents.EnemyKilled != null) GameEvents.EnemyKilled();
        EssencePickup.Spawn(transform.position);

        float t = 0f;
        float fade = 0.45f;
        while (t < fade)
        {
            t += Time.deltaTime;
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - t / fade);
            yield return null;
        }
        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ helpers

    private Vector2 DirToPlayer()
    {
        if (Player == null) return Vector2.down;
        Vector2 d = (Vector2)(Player.transform.position - transform.position);
        return d.sqrMagnitude < 0.0001f ? Vector2.down : d.normalized;
    }

    private float DistanceToPlayer()
    {
        if (Player == null) return float.MaxValue;
        return Vector2.Distance(transform.position, Player.transform.position);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, aggroRange);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, attackTriggerDistance);
    }
}
