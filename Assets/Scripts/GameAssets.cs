
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[System.Serializable]
public class LineExpression
{
    public Who who;
    [Tooltip("Which conversation / script this line is from (just for finding it).")]
    public string group;
    [TextArea(1, 4)] public string text;
    [Tooltip("Leave empty to keep showing this character's previous expression.")]
    public Sprite sprite;
}

// THE DRAG-AND-DROP SHELF.
// There is exactly one of these: Assets/Resources/GameAssets.asset (the setup tool creates it for you).
// Click it in the Project window and drag your audio / art into the slots in the Inspector. Empty slots are fine (silent / default art).
[CreateAssetMenu(fileName = "GameAssets", menuName = "Game/Game Assets")]
public class GameAssets : ScriptableObject
{
    [Header("Intro cutscene audio")]
    [Tooltip("The ~6 second build-up that plays before the eyes open.")]
    public AudioClip introBuild;
    [Tooltip("The ~6 second fade-out that plays as the eyes open and close again.")]
    public AudioClip introFadeout;

    [Header("Music")]
    public AudioClip osseonBattleTheme;
    public AudioClip mycenaBattleTheme;
    public AudioClip townMusic;
    [Tooltip("Optional: plays in the temple. Leave empty for silence.")]
    public AudioClip templeMusic;

    [Header("Sound effects")]
    [Tooltip("Osseon swinging his sword (plays on every swing, hit or miss).")]
    public AudioClip osseonSwingSfx;
    [Tooltip("Osseon actually LANDING a hit on something.")]
    public AudioClip osseonHitSfx;
    [Tooltip("Mycena swinging (every swing).")]
    public AudioClip mycenaSwingSfx;
    [Tooltip("Mycena actually LANDING a hit.")]
    public AudioClip mycenaHitSfx;
    public AudioClip dashSfx;
    [Tooltip("Played when a dog winds up to bite.")]
    public AudioClip dogBarkSfx;
    [Tooltip("Optional: plays when you get hurt.")]
    public AudioClip hurtSfx;
    [Tooltip("The click for every button / menu / dialogue choice (use 'Little UI').")]
    public AudioClip uiClick;
    [Tooltip("Optional: heal / essence pickup sounds.")]
    public AudioClip healSfx;
    public AudioClip essenceSfx;

    [Header("Typewriter blips (one tiny sound, played per letter)")]
    public AudioClip osseonBlip;
    public AudioClip mycenaBlip;
    [Tooltip("Optional. Also used for Rowan, Ascleria, Altus and narration if their own slot is empty.")]
    public AudioClip knowledgeBlip;
    public AudioClip otherBlip;

    [Header("Dialogue box art (black box with a border)")]
    public Sprite knowledgeBox;
    public Sprite mycenaBox;
    public Sprite osseonBox;
    [Tooltip("Used for Rowan and everyone else. Falls back to Knowledge's box if empty, then to a plain box.")]
    public Sprite otherBox;

    [Header("Expression sprites")]
    [Tooltip("Shown for a character until a line gives them a different one. Leave empty for none. " +
             "Per-line sprites: Tools > Game Setup > Dialogue Expressions.")]
    public Sprite knowledgeDefaultExpression;
    public Sprite osseonDefaultExpression;
    public Sprite mycenaDefaultExpression;
    public Sprite rowanDefaultExpression;
    public Sprite ascleriaDefaultExpression;
    public Sprite altusDefaultExpression;
    [Tooltip("Filled in by Tools > Game Setup > Dialogue Expressions (one row per line of dialogue).")]
    public List<LineExpression> lineExpressions = new List<LineExpression>();

    [Header("Expression sprite size (applies to EVERY expression sprite)")]
    [Tooltip("How tall the TALLEST expression picture of each character is on screen (the screen is 1080 tall). " +
             "All of one character's pictures are scaled together, so they stay the same size relative to each other.")]
    public float expressionHeight = 215f;
    [Tooltip("How far the bottom of the picture tucks BEHIND the dialogue box, so no bottom edge shows. 0 = just touching.")]
    public float expressionBoxOverlap = 26f;
    [Tooltip("Slides the picture sideways. 0 = its outer edge lines up exactly with the edge of the dialogue box. Positive = inwards.")]
    public float expressionSideOffset = 0f;

    [Header("Dialogue box text")]
    [Tooltip("Space between the text and the box edges (UI units).")]
    public float dialoguePadLeft = 90f;
    public float dialoguePadTop = 46f;
    public float dialoguePadRight = 120f;
    public float dialoguePadBottom = 40f;
    [Tooltip("Font for what everyone says. Empty = the default font.")]
    public TMP_FontAsset dialogueFont;
    [Tooltip("Font for the Narrator (and the intro cutscene text). Make a TextMeshPro Font Asset from your typewriter font and drop it here.")]
    public TMP_FontAsset narratorFont;

    [Header("Warm filter (the orange tint over the whole game)")]
    [Tooltip("The tint colour. Pick any colour; its alpha is ignored (strength comes from the setting below and the Settings slider).")]
    public Color warmFilterColor = new Color(1f, 0.55f, 0.15f, 1f);
    [Tooltip("How strong the tint is when the Settings slider is at max. 0.2 = subtle.")]
    [Range(0f, 0.6f)] public float warmFilterMaxStrength = 0.2f;

    [Header("Town people (standing pictures replace the coloured placeholder blocks)")]
    public Sprite townRowanSprite;
    public Sprite townAscleriaSprite;
    public Sprite townAltusSprite;
    [Tooltip("Size of all three. 1 = the picture's natural size.")]
    public float townNpcScale = 1f;
    [Tooltip("Show the little name above each person.")]
    public bool townNameLabels = false;

    [Header("Rowan in the arena (walks up to you after Nona falls)")]
    [Tooltip("Single standing picture. Only used if the walk lists below are empty.")]
    public Sprite rowanArenaSprite;
    public float rowanArenaScale = 1f;
    [Tooltip("Walk frames for each direction, in order. The first frame is his standing pose.")]
    public Sprite[] rowanWalkUp;
    public Sprite[] rowanWalkDown;
    public Sprite[] rowanWalkLeft;
    public Sprite[] rowanWalkRight;
    public float rowanWalkFps = 7f;

    [Header("Temple plants")]
    public Sprite alivePlant;
    public Sprite deadPlant;

    // ---------------------------------------------------------------------------------------
    private static GameAssets cached;

    // Never returns null (an empty one is created if the asset is missing).
    public static GameAssets Instance
    {
        get
        {
            if (cached == null)
            {
                cached = Resources.Load<GameAssets>("GameAssets");
                if (cached == null)
                {
                    Debug.LogWarning("GameAssets.asset not found in a Resources folder. Run Tools > Game Setup > 1. Create Game Assets. Using empty defaults.");
                    cached = CreateInstance<GameAssets>();
                }
            }
            return cached;
        }
    }

    public Sprite DefaultExpressionFor(Who who)
    {
        switch (who)
        {
            case Who.Osseon: return osseonDefaultExpression;
            case Who.Mycena: return mycenaDefaultExpression;
            case Who.Rowan: return rowanDefaultExpression;
            case Who.Ascleria: return ascleriaDefaultExpression;
            case Who.Altus: return altusDefaultExpression;
        }
        return knowledgeDefaultExpression;   // Knowledge + Narration
    }

    private Dictionary<string, Sprite> expressionLookup;
    private Dictionary<Who, float> referenceHeights;

    private void OnEnable()
    {
        expressionLookup = null;
        referenceHeights = null;
    }

    // The tallest expression picture this character has. Everything of theirs is scaled by the same amount.
    public float ReferenceHeight(Who who)
    {
        who = Normal(who);
        if (referenceHeights == null)
        {
            referenceHeights = new Dictionary<Who, float>();
            if (lineExpressions != null)
                foreach (LineExpression e in lineExpressions)
                {
                    if (e == null || e.sprite == null) continue;
                    Who k = Normal(e.who);
                    float h = e.sprite.rect.height, cur;
                    if (!referenceHeights.TryGetValue(k, out cur) || h > cur) referenceHeights[k] = h;
                }
            foreach (Who k in new[] { Who.Knowledge, Who.Osseon, Who.Mycena, Who.Rowan, Who.Ascleria, Who.Altus })
            {
                Sprite d = DefaultExpressionFor(k);
                float cur;
                if (d != null && (!referenceHeights.TryGetValue(k, out cur) || d.rect.height > cur)) referenceHeights[k] = d.rect.height;
            }
        }
        float r;
        return referenceHeights.TryGetValue(who, out r) ? r : 0f;
    }

    private static Who Normal(Who who) { return who == Who.Narration ? Who.Knowledge : who; }

    // The sprite this exact line of dialogue sets (null = this line doesn't change the expression).
    public Sprite ExpressionForLine(Who who, string text)
    {
        if (lineExpressions == null || lineExpressions.Count == 0 || string.IsNullOrEmpty(text)) return null;
        who = Normal(who);

        if (expressionLookup == null)
        {
            expressionLookup = new Dictionary<string, Sprite>();
            foreach (LineExpression e in lineExpressions)
                if (e != null && e.sprite != null && !string.IsNullOrEmpty(e.text))
                    expressionLookup[(int)Normal(e.who) + "|" + e.text] = e.sprite;
        }

        Sprite s;
        if (expressionLookup.TryGetValue((int)who + "|" + text, out s)) return s;

        // lines built from several string pieces were scanned only up to the first piece
        foreach (LineExpression e in lineExpressions)
            if (e != null && e.sprite != null && Normal(e.who) == who && !string.IsNullOrEmpty(e.text) && text.StartsWith(e.text))
                return e.sprite;
        return null;
    }

    public Sprite BoxFor(Who who)
    {
        Sprite s = null;
        switch (who)
        {
            case Who.Knowledge: s = knowledgeBox; break;
            case Who.Narration: s = knowledgeBox; break;
            case Who.Mycena: s = mycenaBox; break;
            case Who.Osseon: s = osseonBox; break;
            default: s = otherBox != null ? otherBox : knowledgeBox; break;
        }
        return s;
    }

    public AudioClip BlipFor(Who who)
    {
        AudioClip c = null;
        switch (who)
        {
            case Who.Osseon: c = osseonBlip; break;
            case Who.Mycena: c = mycenaBlip; break;
            case Who.Knowledge: c = knowledgeBlip; break;
            case Who.Narration: c = knowledgeBlip; break;
            default: c = otherBlip != null ? otherBlip : knowledgeBlip; break;
        }
        return c;
    }

    // index 0 = Osseon, 1 = Mycena. Empty slots just return null (= silence).
    public AudioClip SwingFor(int character) { return character == 0 ? osseonSwingSfx : mycenaSwingSfx; }
    public AudioClip HitFor(int character) { return character == 0 ? osseonHitSfx : mycenaHitSfx; }
}
