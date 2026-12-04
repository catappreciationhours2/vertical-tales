using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Plays the opening cutscene:
//   black -> eyes fade in (closed) -> slow wake-up + a couple of blinks -> eyes close, fade to black
//   -> Knowledge's narration types in on black -> "Remember." choice
//   -> Osseon / Mycena speak with a portrait + white-bordered box -> Knowledge again -> load the game scene.
//
// To change the story: edit the Script() method near the bottom. One line per Narrate(...) / Say(...).
// Controls: Space / Enter / click = advance (also finishes a line that is still typing). Esc = skip cutscene.
// The dialogue lines are shown in the game's dialogue box (GameUI) using YOUR box art from GameAssets.asset, and the
// names show as ??? until the characters learn them.
// The two intro sounds (build-up before the eyes open, fade-out after) come from GameAssets.asset too.
//
// Use Tools > Intro Cutscene > Build UI In Open Scene to create all the UI objects this script needs.
[DisallowMultipleComponent]
public class CutsceneController : MonoBehaviour
{
    private enum Speaker { Knowledge, Osseon, Mycena }

    [Header("After the cutscene")]
    [SerializeField] private string nextSceneName = "main";
    [SerializeField] private bool allowSkipWithEscape = true;

    [Header("Blink intro")]
    [SerializeField] private CanvasGroup eyesRoot;      // the whole eyes picture (fades in/out of black)
    [SerializeField] private CanvasGroup eyesOpen;      // the open-eyes picture, sitting on top of the closed one
    [SerializeField] private float introZoomAmount = 0.08f;   // slow push-in while the eyes are on screen

    [Header("Narration (Knowledge)")]
    [SerializeField] private CanvasGroup narrationGroup;
    [SerializeField] private TMP_Text narrationText;

    [Header("Dialogue (Osseon / Mycena)")]
    [SerializeField] private CanvasGroup dialogueGroup;       // the white-bordered box
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private CanvasGroup osseonPortrait;
    [SerializeField] private CanvasGroup mycenaPortrait;
    [SerializeField] private Color osseonNameColor = new Color(0.9f, 0.4f, 0.4f);
    [SerializeField] private Color mycenaNameColor = new Color(0.6f, 0.85f, 0.55f);
    [Tooltip("Optional: expression sprites (index 0 = neutral). Say(Speaker.Osseon, \"...\", 2) uses the third one.")]
    [SerializeField] private Sprite[] osseonExpressions;
    [SerializeField] private Sprite[] mycenaExpressions;

    [Header("Choice + prompt")]
    [SerializeField] private CanvasGroup choiceGroup;
    [SerializeField] private TMP_Text choiceText;
    [SerializeField] private CanvasGroup continueIndicator;   // little "SPACE" hint

    [Header("Typing speed (seconds per character)")]
    [SerializeField] private float narrationCharDelay = 0.04f;
    [SerializeField] private float dialogueCharDelay = 0.028f;

    private bool dialogueShown;
    private Speaker currentSpeaker;

    // ------------------------------------------------------------------ setup / flow

    private void Awake()
    {
        Time.timeScale = 1f;
        GameState.ResetAll();    // a new playthrough starts here
        GameUI.ResetExpressions();

        // intro text uses the Narrator font from GameAssets (your typewriter font)
        TMP_FontAsset introFont = GameAssets.Instance.narratorFont;
        if (introFont != null)
        {
            if (narrationText != null) narrationText.font = introFont;
            if (choiceText != null) choiceText.font = introFont;
        }
        SetAlpha(eyesRoot, 0f);
        SetAlpha(eyesOpen, 0f);
        SetAlpha(narrationGroup, 0f);
        SetAlpha(dialogueGroup, 0f);
        SetAlpha(osseonPortrait, 0f);
        SetAlpha(mycenaPortrait, 0f);
        SetAlpha(choiceGroup, 0f);
        SetAlpha(continueIndicator, 0f);
        if (narrationText != null) narrationText.text = "";
        if (dialogueText != null) dialogueText.text = "";
    }

    private void Update()
    {
        if (allowSkipWithEscape && Input.GetKeyDown(KeyCode.Escape))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(0.5f);   // a beat of pure black
        yield return BlinkIntro();
        yield return Script();
        yield return Finish();
    }

    private IEnumerator Finish()
    {
        if (dialogueShown) yield return HideDialogue();
        yield return new WaitForSeconds(1.5f);   // hold in the dark
        SceneManager.LoadScene(nextSceneName);
    }

    // ------------------------------------------------------------------ the blinking intro

    private IEnumerator BlinkIntro()
    {
        GameAssets assets = GameAssets.Instance;

        // ~6 seconds of build-up on black / closed eyes ...
        AudioManager.Music(assets.introBuild, false, 0.05f);
        StartCoroutine(SlowZoom(eyesRoot.transform, 12f));

        yield return Fade(eyesRoot, 1f, 2.5f);      // black -> eyes (closed)
        float buildLength = assets.introBuild != null ? assets.introBuild.length : 6f;
        yield return new WaitForSeconds(Mathf.Max(0.2f, buildLength - 2.5f));

        // ... then the eyes open, with ~6 seconds of fade-out audio while they blink and close again
        AudioManager.Music(assets.introFadeout, false, 0.05f);
        yield return Fade(eyesOpen, 1f, 1.6f);      // slow, heavy first opening
        yield return new WaitForSeconds(0.9f);
        yield return Blink();
        yield return new WaitForSeconds(0.8f);
        yield return Blink();
        yield return new WaitForSeconds(0.6f);
        yield return Fade(eyesOpen, 0f, 0.8f);      // eyes close
        yield return Fade(eyesRoot, 0f, 0.7f);      // fade to black
        yield return new WaitForSeconds(0.5f);
    }

    private IEnumerator Blink()
    {
        yield return Fade(eyesOpen, 0f, 0.08f);
        yield return new WaitForSeconds(0.06f);
        yield return Fade(eyesOpen, 1f, 0.14f);
    }

    private IEnumerator SlowZoom(Transform target, float duration)
    {
        if (target == null) yield break;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            target.localScale = Vector3.one * (1f + introZoomAmount * (t / duration));
            yield return null;
        }
    }

    // ------------------------------------------------------------------ THE SCRIPT (edit this!)

    private IEnumerator Script()
    {
        yield return Narrate("Two children rise, abandoned on an altar in the wilderness.");
        yield return Narrate("The wind is gentle upon their faces, and the sun itself seems to be kinder to them.");
        yield return Narrate("But who are you, little ones? How did you come to be here?");
        yield return Narrate("Were you truly abandoned?");
        yield return Narrate("What are your names?", waitForInput: false);   // stays on screen above the choice
        yield return Choice("Remember.");

        yield return Narrate("Both of you search in the annals of your memory.");
        yield return Narrate("Unfortunately, you do not find anything, but...");
        yield return Narrate("You know each other! You know, you know.");

        yield return Say(Speaker.Osseon, "You, stranger, are familiar to me. Why?");

        yield return Say(Speaker.Mycena, "Oh, thank goodness you're here!");
        yield return Say(Speaker.Mycena, "...");
        yield return Say(Speaker.Mycena, "I know you.");
        yield return Say(Speaker.Mycena, "But I don't know why.");
        yield return Say(Speaker.Mycena, "What's your name? I can't seem to remember, for the life of me.");

        yield return Narrate("Ah, small formalities. I cannot help with much but this, this I can help with.");

        GameState.NamesRevealed = true;     // from here on the boxes show their real names instead of ???
        yield return Say(Speaker.Osseon, "I am Osseon. And you are Mycena, this I know.");

        yield return Narrate("Wonderful! Introductions are out of the way. I fear my job is over, now.");
        yield return Narrate("Stick together. Have as much fun as you can in this dead world.");
        yield return Narrate("Is dead the right word?");
    }

    // ------------------------------------------------------------------ line types

    // Knowledge: text typing in on the black screen, no box.
    private IEnumerator Narrate(string line, bool waitForInput = true)
    {
        if (dialogueShown) yield return HideDialogue();

        SetAlpha(narrationGroup, 1f);
        yield return Type(narrationText, line, narrationCharDelay);

        if (waitForInput)
        {
            yield return WaitForAdvance();
            yield return Fade(narrationGroup, 0f, 0.35f);
        }
    }

    // Osseon / Mycena: portrait + the dialogue box (your box art, name shows as ??? until they learn it).
    private IEnumerator Say(Speaker who, string line, int expression = 0)
    {
        // narration out (if it's still up)
        if (narrationGroup != null && narrationGroup.alpha > 0f)
            yield return Fade(narrationGroup, 0f, 0.3f);

        // Expression sprites now come from Tools > Game Setup > Dialogue Expressions (same as the rest of the game).
        dialogueShown = true;
        currentSpeaker = who;

        Who speaker = who == Speaker.Osseon ? Who.Osseon : (who == Speaker.Mycena ? Who.Mycena : Who.Knowledge);
        yield return GameUI.Say(speaker, line);
    }

    private void SetExpression(Speaker who, int expression)
    {
        Sprite[] list = who == Speaker.Osseon ? osseonExpressions : (who == Speaker.Mycena ? mycenaExpressions : null);
        CanvasGroup portrait = PortraitFor(who);
        if (list == null || portrait == null || expression < 0 || expression >= list.Length || list[expression] == null) return;

        Image img = portrait.GetComponent<Image>();
        if (img == null) img = portrait.GetComponentInChildren<Image>();
        if (img != null) img.sprite = list[expression];
    }

    // The "Remember." dialog option. Press Space / Enter / click to pick it.
    private IEnumerator Choice(string label)
    {
        choiceText.text = "> " + label;
        yield return new WaitForSeconds(0.6f);
        yield return Fade(choiceGroup, 1f, 0.5f);
        yield return WaitForAdvance();

        StartCoroutine(Fade(narrationGroup, 0f, 0.7f));
        yield return Fade(choiceGroup, 0f, 0.7f);
        yield return new WaitForSeconds(0.5f);
    }

    private IEnumerator HideDialogue()
    {
        dialogueShown = false;
        StartCoroutine(Fade(osseonPortrait, 0f, 0.3f));
        StartCoroutine(Fade(mycenaPortrait, 0f, 0.3f));
        yield return GameUI.Close();
    }

    // ------------------------------------------------------------------ building blocks

    private bool Advance()
    {
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
    }

    private IEnumerator WaitForAdvance()
    {
        float t = 0f;
        while (!Advance())
        {
            t += Time.deltaTime;
            SetAlpha(continueIndicator, 0.15f + 0.85f * Mathf.PingPong(t * 1.2f, 1f));
            yield return null;
        }
        SetAlpha(continueIndicator, 0f);
        yield return null;   // one frame so this same key press can't also skip the next line's typing
    }

    // Typewriter. Pressing the advance key mid-line reveals the rest at once.
    private IEnumerator Type(TMP_Text label, string text, float charDelay)
    {
        label.text = text;
        label.maxVisibleCharacters = 0;
        label.ForceMeshUpdate();
        int total = label.textInfo.characterCount;

        bool skipped = false;
        for (int i = 1; i <= total && !skipped; i++)
        {
            label.maxVisibleCharacters = i;

            float wait = charDelay + PauseAfter(label.textInfo.characterInfo[i - 1].character);
            while (wait > 0f)
            {
                if (Advance()) { skipped = true; break; }
                wait -= Time.deltaTime;
                yield return null;
            }
        }

        label.maxVisibleCharacters = total;
        if (skipped) yield return null;
    }

    private static float PauseAfter(char c)
    {
        switch (c)
        {
            case '.':
            case '!':
            case '?':
                return 0.22f;
            case ',':
            case ';':
            case ':':
                return 0.12f;
            default:
                return 0f;
        }
    }

    private IEnumerator Fade(CanvasGroup group, float target, float duration)
    {
        if (group == null) yield break;

        float start = group.alpha;
        if (duration <= 0f) { group.alpha = target; yield break; }

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            group.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }
        group.alpha = target;
    }

    private static void SetAlpha(CanvasGroup group, float alpha)
    {
        if (group != null) group.alpha = alpha;
    }

    private CanvasGroup PortraitFor(Speaker who)
    {
        if (who == Speaker.Osseon) return osseonPortrait;
        if (who == Speaker.Mycena) return mycenaPortrait;
        return null;
    }
}