using System;
using System.Collections;
using UnityEngine;

// A withered plant in the temple. Walk up, press Interact, then choose:
//   Save it  (Mycena)  -> the plant turns alive (your "alive plant" sprite)
//   Kill it  (Osseon)  -> the plant is let go (the dead sprite, darkened)
// First time only: the long flavour text from the design doc. Plants remember what you did.
// The two plant sprites come from GameAssets.asset (Alive Plant / Dead Plant).
public class PlantInteractable : Interactable
{
    public enum PlantState { Withered, Saved, Killed }

    public static event Action Changed;

    [Header("Manual setup (recommended for one big vine)")]
    [Tooltip("Child object holding the ALIVE picture. Size and place it yourself in the Scene view.")]
    [SerializeField] private GameObject aliveVisual;
    [Tooltip("Child object holding the DEAD picture. Size and place it yourself in the Scene view.")]
    [SerializeField] private GameObject deadVisual;

    [Header("Automatic setup (only used if the two objects above are empty)")]
    [Tooltip("Optional: overrides the sprite from GameAssets.")]
    [SerializeField] private Sprite aliveSpriteOverride;
    [SerializeField] private Sprite deadSpriteOverride;

    public PlantState State { get; private set; }

    // the state the plant was most recently switched to (the tutorial watches this)
    public static PlantState LastChangedTo { get; private set; }

    // The vine is big: measure the distance to the nearest edge of its sprite, not its centre.
    private bool UsingChildren { get { return aliveVisual != null && deadVisual != null; } }

    private SpriteRenderer Visible
    {
        get
        {
            if (!UsingChildren) return sr;
            GameObject g = State == PlantState.Saved ? aliveVisual : deadVisual;
            return g.GetComponentInChildren<SpriteRenderer>();
        }
    }

    public override float DistanceTo(Vector2 point)
    {
        SpriteRenderer v = Visible;
        if (v != null && v.sprite != null)
        {
            Vector3 c = v.bounds.ClosestPoint(new Vector3(point.x, point.y, v.bounds.center.z));
            return Vector2.Distance(point, c);
        }
        return base.DistanceTo(point);
    }

    [Tooltip("Keeps the vine the same size and in the same place when it swaps between the alive and dead art, " +
             "even if the two pictures have different canvas sizes / pivots. Untick if you want them used exactly as drawn.")]
    [SerializeField] private bool matchSpriteSizes = true;

    private Vector3 baseScale;
    private Vector3 basePos;
    private Vector2 refSize;
    private Vector2 refCenter;
    private bool refReady;
    private Coroutine popRoutine;

    private SpriteRenderer sr;
    private Transform marker;
    private bool highlighted;
    private float markerTime;

    private string SavedKey { get { return "Plant_" + gameObject.name + "_saved"; } }
    private string KilledKey { get { return "Plant_" + gameObject.name + "_killed"; } }

    private void Awake()
    {
        promptLabel = "Touch the vine";
        sr = GetComponent<SpriteRenderer>();
        if (UsingChildren)
        {
            if (sr != null) sr.enabled = false;      // the children draw the vine
        }
        else if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

        // remember how the vine is placed in the scene; the DEAD art is the reference for size and position
        baseScale = transform.localScale;
        basePos = transform.position;
        GameAssets ga = GameAssets.Instance;
        Sprite refSprite = deadSpriteOverride != null ? deadSpriteOverride : ga.deadPlant;
        if (refSprite == null && sr != null) refSprite = sr.sprite;
        if (refSprite != null)
        {
            refSize = refSprite.bounds.size;
            refCenter = refSprite.bounds.center;
            refReady = refSize.x > 0.0001f && refSize.y > 0.0001f;
        }

        if (GameState.Has(SavedKey)) State = PlantState.Saved;
        else if (GameState.Has(KilledKey)) State = PlantState.Killed;
        else State = PlantState.Withered;
        ApplyVisual();
    }

    public static int CountIn(PlantState state)
    {
        int n = 0;
        foreach (Interactable it in All)
        {
            PlantInteractable p = it as PlantInteractable;
            if (p != null && p.State == state) n++;
        }
        return n;
    }

    public void SetHighlight(bool on)
    {
        highlighted = on;
        if (on && marker == null)
        {
            GameObject m = new GameObject("PlantMarker");
            m.transform.SetParent(transform, false);
            SpriteRenderer msr = m.AddComponent<SpriteRenderer>();
            msr.sprite = UIKit.ArrowDown;
            msr.color = new Color(1f, 0.85f, 0.4f, 0.95f);
            msr.sortingOrder = 300;
            marker = m.transform;
            marker.localScale = Vector3.one * 0.6f;
        }
        if (marker != null) marker.gameObject.SetActive(on);
    }

    private void Update()
    {
        if (!highlighted || marker == null) return;
        markerTime += Time.deltaTime;
        float height = 1.1f;
        SpriteRenderer v = Visible;
        if (v != null && v.sprite != null) height = (v.bounds.max.y - transform.position.y) + 0.5f;
        marker.position = transform.position + new Vector3(0f, height + Mathf.Sin(markerTime * 4f) * 0.12f, 0f);
    }

    // ------------------------------------------------------------------ the interaction

    protected override IEnumerator Run()
    {
        bool first = !GameState.Has(Flags.PlantSeen);
        if (first)
        {
            GameState.Set(Flags.PlantSeen);
            yield return GameUI.Say(Who.Knowledge, "The plants here look dead.");
            yield return GameUI.Say(Who.Knowledge, "You take one of the wilted leaves in your hand, and the stem splits.");
            yield return GameUI.Say(Who.Knowledge, "Oh!");
            yield return GameUI.Say(Who.Knowledge, "It's still green inside! Perhaps you can still save this plant.");
        }

        yield return GameUI.Ask("Save it  (Mycena)", "Kill it  (Osseon)");
        int pick = GameUI.Picked;

        // same choice as the current state: nothing to change
        if ((pick == 0 && State == PlantState.Saved) || (pick == 1 && State == PlantState.Killed))
        {
            yield return GameUI.Say(Who.Knowledge, pick == 0 ? "It is already thriving." : "It is already still.");
            yield break;
        }

        if (pick == 0)
        {
            if (first)
            {
                yield return GameUI.Say(Who.Knowledge, "Mycena, this comes intuitively to you.");
                yield return GameUI.Say(Who.Knowledge, "You feel a surge of power through you. It twists and turns, splits and grows barbs within you. It feels as though it will tear through you. For a moment, you want to resist it.");
                yield return GameUI.Say(Who.Knowledge, "Instead, you redirect it. It flows through this poor plant.");
                yield return GameUI.Say(Who.Knowledge, "The shrivelled leaves rise in an ecstasy of color and life, stalks burgeoning with new growth. It looks pristine, emerald green. Alive.");
                yield return GameUI.Say(Who.Knowledge, "You feel the soil beneath the plant. It is loose and dry. You get the sense that without nutrition, it won't be long before this plant is in bad shape again.");
                yield return GameUI.Say(Who.Knowledge, "But, for now, it is healthy. You give it a few pats, it did a good job.");
            }
            SetState(PlantState.Saved, true);
        }
        else
        {
            if (first)
            {
                yield return GameUI.Say(Who.Knowledge, "Osseon, this comes naturally to you. The power that flows through you is crisp and direct, like clear water in a flowing stream.");
                yield return GameUI.Say(Who.Knowledge, "This plant is tired. It has fought long enough.");
                yield return GameUI.Say(Who.Knowledge, "You sever its connection to life. It wilts and withers in your hands. You hold it, for a while.");
                yield return GameUI.Say(Who.Knowledge, "As it decays, it will enrich the soil for these poor other plants.");
            }
            SetState(PlantState.Killed, true);
        }
    }

    private void SetState(PlantState newState, bool withEffects)
    {
        State = newState;
        LastChangedTo = newState;
        GameState.Clear(SavedKey);
        GameState.Clear(KilledKey);
        if (newState == PlantState.Saved) GameState.Set(SavedKey);
        if (newState == PlantState.Killed) GameState.Set(KilledKey);

        ApplyVisual();

        if (withEffects)
        {
            Vector3 p = transform.position + Vector3.up * 0.4f;
            if (newState == PlantState.Saved)
            {
                SparkBit.Burst(p, new Color(0.5f, 1f, 0.5f), 18);
                FloatingText.Spawn(p + Vector3.up * 0.6f, "ALIVE", new Color(0.55f, 1f, 0.55f), 1.1f, 1.3f);
            }
            else
            {
                SparkBit.Burst(p, new Color(0.55f, 0.45f, 0.35f), 14);
                FloatingText.Spawn(p + Vector3.up * 0.6f, "WITHERED", new Color(0.8f, 0.65f, 0.5f), 1.1f, 1.3f);
            }
            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(Pop());
        }

        if (Changed != null) Changed();
    }

    // Fit whichever sprite is showing to the reference (dead) sprite's size and position.
    private void Fit()
    {
        Sprite s = sr.sprite;
        float f = 1f;
        Vector2 offset = Vector2.zero;
        if (matchSpriteSizes && refReady && s != null)
        {
            Vector2 size = s.bounds.size;
            if (size.x > 0.0001f) f = refSize.x / size.x;
            Vector2 c = s.bounds.center;
            offset = new Vector2(refCenter.x * baseScale.x - c.x * baseScale.x * f,
                                 refCenter.y * baseScale.y - c.y * baseScale.y * f);
        }
        transform.localScale = new Vector3(baseScale.x * f, baseScale.y * f, baseScale.z);
        transform.position = new Vector3(basePos.x + offset.x, basePos.y + offset.y, basePos.z);
    }

    private void ApplyVisual()
    {
        if (UsingChildren)
        {
            aliveVisual.SetActive(State == PlantState.Saved);
            deadVisual.SetActive(State != PlantState.Saved);
            return;
        }

        GameAssets a = GameAssets.Instance;
        Sprite alive = aliveSpriteOverride != null ? aliveSpriteOverride : a.alivePlant;
        Sprite dead = deadSpriteOverride != null ? deadSpriteOverride : a.deadPlant;

        switch (State)
        {
            case PlantState.Saved:
                if (alive != null) { sr.sprite = alive; sr.color = Color.white; }
                else sr.color = new Color(0.55f, 1f, 0.55f);     // no art yet: tint green
                break;
            case PlantState.Killed:
                if (dead != null) { sr.sprite = dead; sr.color = Color.white; }
                else sr.color = new Color(0.55f, 0.45f, 0.4f);
                break;
            default:
                if (dead != null)
                {
                    sr.sprite = dead;
                    sr.color = Color.white;
                }
                break;
        }

        Fit();
    }

    private IEnumerator Pop()
    {
        Vector3 start = transform.localScale;
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            float k = t / 0.35f;
            transform.localScale = start * (1f + 0.25f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        transform.localScale = start;
        popRoutine = null;
    }
}