using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Replaces your existing PlayerMovement.cs (same class name, same serialized fields, so your Inspector values are kept).
public class PlayerMovement : MonoBehaviour
{
    public static PlayerMovement Instance { get; private set; }

    [Header("Movement & Input")]
    public float speed = 5f;
    private Vector3 change;
    private Vector2 lookDirection = Vector2.down; // Default facing front/down

    [Header("Dash Settings")]
    [SerializeField] private float dashSpeed = 16f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 0.4f;
    [Tooltip("Squash/stretch applied to the active character while dashing. Set to (1,1,1) to turn it off.")]
    [SerializeField] private Vector3 dashStretchScale = new Vector3(1.4f, 0.7f, 1f);
    [Tooltip("The blur / afterimage left behind while dashing.")]
    [SerializeField] private bool dashAfterImages = true;
    [SerializeField] private float afterImageInterval = 0.03f;

    [Header("Hit Detection")]
    [SerializeField] private LayerMask enemyLayers;
    [Tooltip("When during the attack the hit lands: 0 = first frame, 1 = last frame. Tune so the damage lands on the swing frame of the animation. 0 = instant (old behaviour).")]
    [Range(0f, 1f)] [SerializeField] private float hitTiming = 0.5f;
    [Tooltip("Mycena hits harder than Osseon (design: she's the support / crowd control, he finishes). Multiplies her damage numbers.")]
    [SerializeField] private float mycenaDamageMultiplier = 1.6f;

    [Header("Components")]
    [SerializeField] private GameObject osseonGameObject;
    [SerializeField] private GameObject mycenaGameObject;
    private Rigidbody2D myRigidBody;

    private enum Character { Osseon, Mycena }
    private int numCharacters = 2;

    [Header("switching")]
    [SerializeField] private Character currentCharacter;
    [Tooltip("Seconds before you can switch again. Shown as the bar at the top of the screen. 2-3 feels good.")]
    [SerializeField] private float switchCooldownTime = 3.0f;
    private bool canSwitch = true;
    private float switchCooldownTimer;

    private int currentCharacterIndex; // 0 - Osseon, 1 - Mycena
    private IPlayableCharacter osseonScript;
    private IPlayableCharacter mycenaScript;
    private IPlayableCharacter currentCharacterScript;

    // The active character's transform. Dash squash/stretch is applied to this.
    private Transform visualRoot;
    private Vector3 originalSpriteScale = Vector3.one;
    private SpriteRenderer activeRenderer;

    // These are NOT set in the Inspector: SwitchCharacter() copies them from whichever character is active.
    private float attackDuration;
    private float dashAttackDuration;
    private float attackForwardDashForce;
    private float inputBufferWindow;
    private float attackRange;
    private float attackRadius;
    private int attackDamage;
    private int dashAttackDamage;
    private float normalKnockbackForce;
    private float dashKnockbackForce;

    // Internal State Machine
    private enum CombatState { IdleMove, Dashing, Attacking, DashAttacking }
    private CombatState currentState = CombatState.IdleMove;

    private float nextDashTime;
    private float stateTimer;
    private Vector2 activeDashDirection;
    private float afterImageTimer;

    // Buffer Memory
    private bool attackBuffered;
    private float bufferTimer;

    // ---- used by other scripts
    public bool IsDodging { get { return currentState == CombatState.Dashing; } }
    public int CurrentCharacterIndex { get { return currentCharacterIndex; } }
    public Vector2 LookDirection { get { return lookDirection; } }

    // 0..1: how recharged the switch is (1 = ready). Drives the bar at the top of the screen.
    public float SwitchCooldown01
    {
        get { return canSwitch ? 1f : 1f - Mathf.Clamp01(switchCooldownTimer / Mathf.Max(0.01f, switchCooldownTime)); }
    }
    // True when the other character is downed and can't be switched to.
    public bool SwitchLocked { get { return GameState.Downed[1 - currentCharacterIndex]; } }

    void Awake()
    {
        Instance = this;
        myRigidBody = GetComponent<Rigidbody2D>();

        // Fetch references early in Awake
        if (osseonGameObject != null) osseonScript = osseonGameObject.GetComponent<IPlayableCharacter>();
        if (mycenaGameObject != null) mycenaScript = mycenaGameObject.GetComponent<IPlayableCharacter>();

        if (osseonScript == null) Debug.LogError("PlayerMovement: Osseon Game Object is missing or has no Osseon script on it.");
        if (mycenaScript == null) Debug.LogError("PlayerMovement: Mycena Game Object is missing or has no Mycena script on it.");
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        // Start as whoever was active when we left the last room (and never as a downed character)
        int start = GameState.ActiveCharacter;
        if (start < 0 || start > 1) start = 0;
        if (GameState.Downed[start]) start = 1 - start;
        currentCharacter = (Character)start;

        SceneSpawnPoint.PlacePlayer(transform, myRigidBody);
        SwitchCharacter(currentCharacter);
    }

    void Update()
    {
        GatherInput();
        UpdateBuffer();
        HandleStateTransitions();
        UpdateAfterImages();
    }

    void FixedUpdate()
    {
        ExecuteStatePhysics();
    }

    private void GatherInput()
    {
        if (currentState == CombatState.IdleMove || currentState == CombatState.Dashing)
        {
            // KeyBindings returns zero while paused / in dialogue / fading
            Vector2 move = KeyBindings.Move();
            change = new Vector3(move.x, move.y, 0f);

            // Make sure we grab the ACTIVE character's animator
            Animator activeAnim = currentCharacterScript != null ? currentCharacterScript.GetAnimator() : null;

            if (change != Vector3.zero)
            {
                lookDirection = change.normalized;

                if (activeAnim != null)
                {
                    activeAnim.SetFloat("MoveX", change.x);
                    activeAnim.SetFloat("MoveY", change.y);
                    activeAnim.SetBool("moving", true);
                }
            }
            else
            {
                if (activeAnim != null)
                {
                    activeAnim.SetBool("moving", false);
                }
            }
        }

        // Dash Trigger
        if (KeyBindings.Down(GameAction.Dash) && Time.time >= nextDashTime)
        {
            StartDash();
        }

        // Queue Attack Input
        if (KeyBindings.Down(GameAction.Attack))
        {
            attackBuffered = true;
            bufferTimer = inputBufferWindow;
        }

        // Switching
        if (KeyBindings.Down(GameAction.Switch))
        {
            TrySwitch();
        }

        // Heal (Mycena spends all stored essence)
        if (KeyBindings.Down(GameAction.Heal) && PlayerHealth.Instance != null)
        {
            PlayerHealth.Instance.TryHeal();
        }
    }

    private void UpdateBuffer()
    {
        if (attackBuffered)
        {
            bufferTimer -= Time.deltaTime;
            if (bufferTimer <= 0f)
            {
                attackBuffered = false;
            }
        }

        if (!canSwitch)
        {
            switchCooldownTimer -= Time.deltaTime;
            if (switchCooldownTimer <= 0f)
            {
                canSwitch = true;
            }
        }
    }

    private void HandleStateTransitions()
    {
        if (currentState == CombatState.Dashing || currentState == CombatState.Attacking || currentState == CombatState.DashAttacking)
        {
            stateTimer -= Time.deltaTime;

            if (currentState == CombatState.Dashing && attackBuffered)
            {
                attackBuffered = false;
                StartAttack(isDashAttack: true);
                return;
            }

            if (stateTimer <= 0)
            {
                ResetState();
            }
        }

        if (currentState == CombatState.IdleMove && attackBuffered)
        {
            attackBuffered = false;
            StartAttack(isDashAttack: false);
        }
    }

    private void ExecuteStatePhysics()
    {
        switch (currentState)
        {
            case CombatState.IdleMove:
                if (change != Vector3.zero)
                {
                    myRigidBody.MovePosition(transform.position + change.normalized * speed * Time.fixedDeltaTime);
                }
                break;

            case CombatState.Dashing:
                myRigidBody.linearVelocity = activeDashDirection * dashSpeed;
                break;

            case CombatState.Attacking:
            case CombatState.DashAttacking:
                myRigidBody.linearVelocity = Vector2.Lerp(myRigidBody.linearVelocity, Vector2.zero, Time.fixedDeltaTime * 15f);
                break;
        }
    }

    private void ResetState()
    {
        currentState = CombatState.IdleMove;
        myRigidBody.linearVelocity = Vector2.zero;
        ResetVisual();
    }

    private void ResetVisual()
    {
        if (visualRoot == null) return;
        visualRoot.localScale = originalSpriteScale;
        visualRoot.localRotation = Quaternion.identity;
    }

    // ------------------------------------------------------------------ dash

    private void StartDash()
    {
        currentState = CombatState.Dashing;
        stateTimer = dashDuration;
        nextDashTime = Time.time + dashCooldown;

        activeDashDirection = change != Vector3.zero ? (Vector2)change.normalized : lookDirection;
        visualRoot.localScale = Vector3.Scale(originalSpriteScale, dashStretchScale);

        afterImageTimer = 0f;   // first ghost appears immediately
        AudioManager.Sfx(GameAssets.Instance.dashSfx);
        if (GameEvents.PlayerDashed != null) GameEvents.PlayerDashed();
    }

    // The blur: a fading ghost of the character every few hundredths of a second while dashing
    private void UpdateAfterImages()
    {
        if (!dashAfterImages || currentState != CombatState.Dashing) return;

        afterImageTimer -= Time.deltaTime;
        if (afterImageTimer > 0f) return;
        afterImageTimer = afterImageInterval;

        Color tint = currentCharacter == Character.Osseon
            ? new Color(1f, 0.55f, 0.5f, 0.55f)
            : new Color(0.6f, 1f, 0.6f, 0.55f);
        AfterImage.Spawn(activeRenderer, tint);
    }

    // ------------------------------------------------------------------ attack

    private void StartAttack(bool isDashAttack)
    {
        currentState = isDashAttack ? CombatState.DashAttacking : CombatState.Attacking;
        stateTimer = isDashAttack ? dashAttackDuration : attackDuration;

        myRigidBody.linearVelocity = lookDirection * (isDashAttack ? attackForwardDashForce * 1.5f : attackForwardDashForce);
        ResetVisual();
        AudioManager.Sfx(GameAssets.Instance.SwingFor(currentCharacterIndex));

        // Same path for BOTH characters: face the right way, then fire the Attack trigger.
        // (The Attack Blend Tree in each character's Animator picks the correct directional clip.)
        Animator activeAnim = currentCharacterScript.GetAnimator();
        if (activeAnim != null)
        {
            activeAnim.SetFloat("MoveX", lookDirection.x);
            activeAnim.SetFloat("MoveY", lookDirection.y);
            activeAnim.SetTrigger("Attack");
        }

        // Damage lands part-way through the swing so it lines up with the swing frame, not the key press.
        float delay = stateTimer * hitTiming;
        if (delay <= 0.001f)
        {
            DetectHit(isDashAttack, lookDirection);
        }
        else
        {
            StartCoroutine(DelayedHit(isDashAttack, lookDirection, delay));
        }
    }

    private IEnumerator DelayedHit(bool isDashAttack, Vector2 direction, float delay)
    {
        CombatState stateWhenStarted = currentState;
        yield return new WaitForSeconds(delay);

        // If the attack got cancelled meanwhile (e.g. you dashed out of it), the hit doesn't land.
        if (currentState != stateWhenStarted) yield break;

        DetectHit(isDashAttack, direction);
    }

    private void DetectHit(bool isDashAttack, Vector2 direction)
    {
        Vector2 attackPoint = (Vector2)transform.position + (direction * attackRange);
        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint, attackRadius, enemyLayers);
        if (hits.Length == 0) return;

        int baseDamage = isDashAttack ? dashAttackDamage : attackDamage;
        float multiplier = currentCharacter == Character.Mycena ? mycenaDamageMultiplier : 1f;
        int damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * multiplier));
        float knockback = isDashAttack ? dashKnockbackForce : normalKnockbackForce;
        bool canKill = currentCharacter != Character.Mycena;   // design doc: Mycena can't land the final blow

        // Works on ANY enemy that implements IDamageable (DummyEnemy, DogEnemy, NonaBoss...).
        // The HashSet stops an enemy with 2 colliders from being hit twice by one swing.
        HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();
        foreach (Collider2D col in hits)
        {
            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target != null && alreadyHit.Add(target))
            {
                // damage, attacker position (for knockback direction), knockback force, may it kill?, was it a dash attack?
                target.TakeDamage(damage, transform.position, knockback, canKill, isDashAttack);
            }
        }
    }

    // Draws red attack circle in Scene View so you can see your attack range
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector2 attackPoint = (Vector2)transform.position + (lookDirection * attackRange);
        Gizmos.DrawWireSphere(attackPoint, attackRadius);
    }

    // ------------------------------------------------------------------ switching characters

    private void TrySwitch()
    {
        if (!canSwitch) return;

        int next = (currentCharacterIndex + 1) % numCharacters;
        if (GameState.Downed[next])
        {
            GameUI.Notify(GameState.CharacterName(next) + " is down and can't fight yet.");
            return;
        }

        canSwitch = false;
        switchCooldownTimer = switchCooldownTime;
        SwitchCharacter((Character)next);
    }

    // Used by the health system / tutorials: switches immediately, ignoring cooldown and downed checks.
    public void ForceSwitchTo(int index)
    {
        canSwitch = true;
        switchCooldownTimer = 0f;
        SwitchCharacter((Character)Mathf.Clamp(index, 0, 1));
    }

    // Changes the character by switching all necessary attributes
    private void SwitchCharacter(Character character)
    {
        // Cancel whatever we were doing and put the character we're leaving back to normal size
        currentState = CombatState.IdleMove;
        myRigidBody.linearVelocity = Vector2.zero;
        ResetVisual();

        // Sets the new current character
        currentCharacter = character;
        currentCharacterIndex = (int)character;
        GameState.ActiveCharacter = currentCharacterIndex;

        // Activate the new one BEFORE reading its settings (so its Awake has run)
        switch (character)
        {
            case Character.Osseon:
                osseonGameObject.SetActive(true);
                mycenaGameObject.SetActive(false);
                currentCharacterScript = osseonScript;
                visualRoot = osseonGameObject.transform;
                break;
            case Character.Mycena:
                osseonGameObject.SetActive(false);
                mycenaGameObject.SetActive(true);
                currentCharacterScript = mycenaScript;
                visualRoot = mycenaGameObject.transform;
                break;
        }

        originalSpriteScale = visualRoot.localScale;

        activeRenderer = currentCharacterScript.GetSpriteRenderer();
        if (activeRenderer == null) activeRenderer = visualRoot.GetComponentInChildren<SpriteRenderer>();

        // Make the newly activated character face the way we were already facing
        Animator newAnim = currentCharacterScript.GetAnimator();
        if (newAnim != null)
        {
            newAnim.SetFloat("MoveX", lookDirection.x);
            newAnim.SetFloat("MoveY", lookDirection.y);
            newAnim.SetBool("moving", false);
        }

        // Attack and hitbox
        AttackHitboxSettings s = currentCharacterScript.GetAttackHitboxSettings();
        attackDuration = s.attackDuration;
        dashAttackDuration = s.dashAttackDuration;
        inputBufferWindow = s.inputBufferWindow;
        attackForwardDashForce = s.attackForwardDashForce;

        HitDetectionSettings h = currentCharacterScript.GetHitDetectionSettings();
        attackDamage = h.attackDamage;
        dashAttackDamage = h.dashAttackDamage;
        attackRange = h.attackRange;
        attackRadius = h.attackRadius;
        normalKnockbackForce = h.normalKnockbackForce;
        dashKnockbackForce = h.dashKnockbackForce;

        if (GameEvents.CharacterSwitched != null) GameEvents.CharacterSwitched(currentCharacterIndex);
    }
}
