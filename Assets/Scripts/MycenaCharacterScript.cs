using UnityEngine;

public class MycenaCharacterScript : MonoBehaviour, IPlayableCharacter
{
    // Mycena Specific Variables
    // Design doc: long scythe, slower swings, longer reach, less damage than Osseon.

    [Header("Mycena Attack & Hitbox Settings")]
    [SerializeField] private float attackDuration = 0.35f;
    [SerializeField] private float dashAttackDuration = 0.3f;
    [SerializeField] private float attackForwardDashForce = 2f;
    [SerializeField] private float inputBufferWindow = 0.15f;

    public AttackHitboxSettings attackSettings { get; set; }

    [Header("Mycena Hit Detection")]
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float attackRadius = 1.1f;
    [SerializeField] private int attackDamage = 8;
    [SerializeField] private int dashAttackDamage = 12;
    [SerializeField] private float normalKnockbackForce = 10f;
    [SerializeField] private float dashKnockbackForce = 18f;

    public HitDetectionSettings hitDetectionSettings { get; set; }

    [Header("Mycena Components")]
    [SerializeField] private Transform spriteContainer;
    public Animator anim { get; set; }
    public SpriteRenderer spriteRenderer { get; set; }

    // Awake (not Start!) so everything is filled in the moment PlayerMovement activates this object.
    // The old Start() version ran too late, so Mycena's attack settings were all zero when you switched to her.
    void Awake()
    {
        attackSettings = new(attackDuration, dashAttackDuration, attackForwardDashForce, inputBufferWindow);
        hitDetectionSettings = new(attackRange, attackRadius, attackDamage, dashAttackDamage, normalKnockbackForce, dashKnockbackForce);

        // Look on spriteContainer first, fall back to self or children
        if (spriteContainer != null)
        {
            spriteRenderer = spriteContainer.GetComponent<SpriteRenderer>();
            anim = spriteContainer.GetComponent<Animator>();
        }

        if (anim == null)
        {
            anim = GetComponent<Animator>();
        }

        if (anim == null)
        {
            anim = GetComponentInChildren<Animator>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
    }
}
