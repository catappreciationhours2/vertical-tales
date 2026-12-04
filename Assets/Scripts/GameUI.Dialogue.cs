using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The in-game dialogue box (uses YOUR box art from GameAssets, one per speaker) + dialogue choices.
//
// How to use it from any script (inside a coroutine):
//     yield return GameUI.Say(Who.Rowan, <your text>);
//     yield return GameUI.Ask("Save it", "Kill it");   int picked = GameUI.Picked;   // 0 or 1
//     yield return GameUI.Close();
public partial class GameUI
{
    private CanvasGroup dialogueGroup;
    private Image boxBorder, boxInner;
    private TextMeshProUGUI speakerText, bodyText;
    private Image continueArrow;
    private RectTransform choiceRoot;
    private bool dialogueVisible;

    // dark fade behind the dialogue + the speaker's expression sprite
    private CanvasGroup dimGroup;
    private Image portraitImage;
    private RectTransform portraitRect;
    private TMP_FontAsset defaultFont;
    private readonly Dictionary<Who, Sprite> lastExpression = new Dictionary<Who, Sprite>();
    private static Sprite dimSprite;

    public static void ResetExpressions()
    {
        if (Instance != null) Instance.lastExpression.Clear();
    }

    private static Sprite DimSprite()
    {
        if (dimSprite != null) return dimSprite;
        // a tall 1px-wide gradient: darkest at the bottom (behind the box), still clearly dim at the top
        int h = 64;
        Texture2D t = new Texture2D(1, h, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            float k = y / (h - 1f);                       // 0 bottom, 1 top
            float a = Mathf.Lerp(0.88f, 0.48f, Mathf.SmoothStep(0f, 1f, k));
            t.SetPixel(0, y, new Color(0f, 0f, 0f, a));
        }
        t.Apply();
        dimSprite = Sprite.Create(t, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), 100f);
        return dimSprite;
    }

    private static Who NormalWho(Who w) { return w == Who.Narration ? Who.Knowledge : w; }

    public int LastChoice { get; private set; }
    public static int Picked { get { return Instance != null ? Instance.LastChoice : 0; } }

    private void BuildDialogue()
    {
        // dark gradient over the whole game while someone is talking
        RectTransform dim = UIKit.NewRect(hud, "DialogueDim");
        UIKit.Stretch(dim);
        dimGroup = dim.gameObject.AddComponent<CanvasGroup>();
        dimGroup.alpha = 0f;
        dimGroup.blocksRaycasts = false;
        dimGroup.interactable = false;
        Image dimImg = UIKit.Img(dim, "Shade", Color.white, DimSprite());
        UIKit.Stretch(dimImg.rectTransform);

        RectTransform root = UIKit.NewRect(hud, "Dialogue");
        UIKit.Place(root, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(1400f, 280f));
        dialogueGroup = root.gameObject.AddComponent<CanvasGroup>();
        dialogueGroup.alpha = 0f;
        dialogueGroup.blocksRaycasts = false;
        dialogueGroup.interactable = false;

        // expression sprite: a child of the box, drawn BEHIND the box art so its bottom edge is hidden
        portraitImage = UIKit.Img(root, "Expression", Color.white);
        portraitImage.preserveAspect = true;
        portraitRect = portraitImage.rectTransform;
        portraitImage.enabled = false;

        boxBorder = UIKit.Img(root, "Border", Color.white);
        UIKit.Stretch(boxBorder.rectTransform);
        boxInner = UIKit.Img(root, "Inner", new Color(0.04f, 0.03f, 0.05f, 0.96f));
        UIKit.Stretch(boxInner.rectTransform, 6f, 6f, 6f, 6f);

        speakerText = UIKit.Txt(root, "Speaker", "", 34f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
        bodyText = UIKit.Txt(root, "Body", "", 34f, Color.white, TextAlignmentOptions.TopLeft);
        defaultFont = bodyText.font;
        LayoutDialogueText();

        continueArrow = UIKit.Img(root, "Continue", Gold, UIKit.ArrowDown);
        UIKit.Place(continueArrow.rectTransform, new Vector2(1f, 0f), new Vector2(-70f, 40f), new Vector2(30f, 24f));
        continueArrow.color = new Color(Gold.r, Gold.g, Gold.b, 0f);
    }

    // text padding comes from GameAssets (Dialogue box text)
    private void LayoutDialogueText()
    {
        GameAssets a = GameAssets.Instance;
        const float boxW = 1400f, boxH = 280f;
        float nameH = 48f;
        UIKit.Place(speakerText.rectTransform, new Vector2(0f, 1f), new Vector2(a.dialoguePadLeft, -a.dialoguePadTop), new Vector2(700f, nameH));
        float bodyTop = a.dialoguePadTop + nameH + 8f;
        UIKit.Place(bodyText.rectTransform, new Vector2(0f, 1f), new Vector2(a.dialoguePadLeft, -bodyTop),
            new Vector2(Mathf.Max(200f, boxW - a.dialoguePadLeft - a.dialoguePadRight), Mathf.Max(60f, boxH - bodyTop - a.dialoguePadBottom)));
    }

    // ------------------------------------------------------------------ names + colours

    private static string DisplayName(Who who)
    {
        switch (who)
        {
            case Who.Knowledge: return "NARRATOR";
            case Who.Osseon: return GameState.NamesRevealed ? "OSSEON" : "???";
            case Who.Mycena: return GameState.NamesRevealed ? "MYCENA" : "???";
            case Who.Rowan: return "ROWAN";
            case Who.Ascleria: return "ASCLERIA";
            case Who.Altus: return "ALTUS";
        }
        return "";
    }

    private static Color SpeakerColor(Who who)
    {
        switch (who)
        {
            case Who.Knowledge: return KnowledgeColor;
            case Who.Osseon: return OsseonColor;
            case Who.Mycena: return MycenaColor;
            case Who.Narration: return new Color(0.8f, 0.8f, 0.85f);
        }
        return Gold;
    }

    // Works out which expression to show for this line and puts it on screen.
    private void ShowExpression(Who who, string text)
    {
        Who key = NormalWho(who);
        GameAssets assets = GameAssets.Instance;

        Sprite fromLine = assets.ExpressionForLine(who, text);
        if (fromLine != null) lastExpression[key] = fromLine;

        Sprite show;
        if (!lastExpression.TryGetValue(key, out show) || show == null) show = assets.DefaultExpressionFor(key);

        if (show == null)
        {
            portraitImage.enabled = false;
            return;
        }

        portraitImage.enabled = true;
        portraitImage.sprite = show;

        // keep the picture's proportions, 640 tall, standing just above the box
        // every picture of this character is scaled by the same factor (tallest one = Expression Height),
        // so a pose drawn with more empty margin doesn't look smaller than the others
        float refH = assets.ReferenceHeight(key);
        if (refH <= 0f) refH = show.rect.height;
        float k = assets.expressionHeight / Mathf.Max(1f, refH);
        Vector2 size = new Vector2(show.rect.width * k, show.rect.height * k);

        bool left = key == Who.Osseon || key == Who.Mycena || key == Who.Knowledge;
        // anchored to the top corner of the dialogue box: the outer edge lines up with the box edge,
        // and the bottom is tucked behind the box (the box is drawn in front)
        float x = left ? assets.expressionSideOffset : -assets.expressionSideOffset;
        portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(left ? 0f : 1f, 1f);
        portraitRect.pivot = new Vector2(left ? 0f : 1f, 0f);
        portraitRect.sizeDelta = size;
        portraitRect.anchoredPosition = new Vector2(x, -assets.expressionBoxOverlap);
    }

    private void ApplyBoxArt(Who who)
    {
        Sprite s = GameAssets.Instance.BoxFor(who);
        if (s != null)
        {
            boxBorder.sprite = s;
            boxBorder.type = s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            boxBorder.color = Color.white;
            boxInner.gameObject.SetActive(false);
        }
        else
        {
            // no art dropped in yet: plain black box with a border in the speaker's colour
            boxBorder.sprite = null;
            boxBorder.type = Image.Type.Simple;
            boxBorder.color = SpeakerColor(who);
            boxInner.gameObject.SetActive(true);
        }

        LayoutDialogueText();
        TMP_FontAsset font = (who == Who.Knowledge || who == Who.Narration) ? GameAssets.Instance.narratorFont : GameAssets.Instance.dialogueFont;
        if (font == null) font = defaultFont;
        if (font != null) { speakerText.font = font; bodyText.font = font; }
        speakerText.text = DisplayName(who);
        speakerText.color = SpeakerColor(who);
        bodyText.fontStyle = who == Who.Narration ? FontStyles.Italic : FontStyles.Normal;
    }

    // ------------------------------------------------------------------ input

    private bool AdvancePressed()
    {
        if (GameState.Paused || Time.frameCount <= resumeFrame + 1) return false;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyBindings.Get(GameAction.Interact)))
            return true;

        if (Input.GetMouseButtonDown(0))
        {
            // a click on a button (like the settings gear) shouldn't also advance the dialogue
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;
            return true;
        }
        return false;
    }

    private IEnumerator FadeGroup(CanvasGroup g, float to, float duration)
    {
        float from = g.alpha;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            g.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        g.alpha = to;
    }

    private static float PauseAfter(char c)
    {
        switch (c)
        {
            case '.': case '!': case '?': return 0.2f;
            case ',': case ';': case ':': return 0.1f;
        }
        return 0f;
    }

    // ------------------------------------------------------------------ one line of dialogue

    public IEnumerator Line(Who who, string text)
    {
        yield return null;   // never read the same key press that started the conversation

        if (!dialogueVisible)
        {
            dialogueVisible = true;
            GameState.InDialogue = true;
            bodyText.text = "";
            ApplyBoxArt(who);
            ShowExpression(who, text);
            StartCoroutine(FadeGroup(dimGroup, 1f, 0.3f));
            yield return FadeGroup(dialogueGroup, 1f, 0.18f);
        }
        else
        {
            ApplyBoxArt(who);
            ShowExpression(who, text);
        }

        // type it out
        bodyText.text = text;
        bodyText.maxVisibleCharacters = 0;
        bodyText.ForceMeshUpdate();
        int total = bodyText.textInfo.characterCount;

        bool skipped = false;
        int counter = 0;
        for (int i = 1; i <= total && !skipped; i++)
        {
            bodyText.maxVisibleCharacters = i;
            char ch = bodyText.textInfo.characterInfo[i - 1].character;
            if (!char.IsWhiteSpace(ch) && (counter++ % 2 == 0)) AudioManager.Blip(who);

            float wait = 0.03f + PauseAfter(ch);
            while (wait > 0f)
            {
                if (AdvancePressed()) { skipped = true; break; }
                wait -= Time.deltaTime;
                yield return null;
            }
        }
        bodyText.maxVisibleCharacters = total;
        if (skipped) yield return null;

        // wait for the player
        float pulse = 0f;
        while (!AdvancePressed())
        {
            pulse += Time.unscaledDeltaTime;
            continueArrow.color = new Color(Gold.r, Gold.g, Gold.b, 0.25f + 0.75f * Mathf.PingPong(pulse * 1.5f, 1f));
            yield return null;
        }
        continueArrow.color = new Color(Gold.r, Gold.g, Gold.b, 0f);
        AudioManager.Click();
        yield return null;
    }

    public IEnumerator CloseDialogue()
    {
        if (dialogueVisible)
        {
            StartCoroutine(FadeGroup(dimGroup, 0f, 0.3f));
            yield return FadeGroup(dialogueGroup, 0f, 0.2f);
            dialogueVisible = false;
        }
        GameState.InDialogue = false;
    }

    // ------------------------------------------------------------------ choices

    public IEnumerator Choice(string[] options)
    {
        yield return null;
        GameState.InDialogue = true;

        if (choiceRoot != null) Destroy(choiceRoot.gameObject);
        int count = options.Length;
        float rowH = 78f;

        choiceRoot = UIKit.NewRect(hud, "Choices");
        UIKit.Place(choiceRoot, new Vector2(0.5f, 0f), new Vector2(0f, dialogueVisible ? 380f : 200f), new Vector2(880f, rowH * count));

        int chosen = -1;
        int selected = 0;
        Image[] images = new Image[count];
        for (int i = 0; i < count; i++)
        {
            int index = i;
            Button b = UIKit.MakeButton(choiceRoot, "> " + options[i], new Vector2(860f, 66f), () => { chosen = index; }, 30f);
            UIKit.Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, (count - 1 - i) * rowH), new Vector2(860f, 66f));
            images[i] = b.GetComponent<Image>();
        }

        Color normal = new Color(0.30f, 0.20f, 0.12f, 0.95f);
        Color highlight = new Color(0.62f, 0.40f, 0.18f, 1f);

        while (chosen < 0)
        {
            if (!GameState.Paused)
            {
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyBindings.Get(GameAction.MoveDown)))
                    selected = (selected + 1) % count;
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyBindings.Get(GameAction.MoveUp)))
                    selected = (selected - 1 + count) % count;

                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyBindings.Get(GameAction.Interact)))
                    chosen = selected;
            }
            for (int i = 0; i < count; i++) images[i].color = i == selected ? highlight : normal;
            yield return null;
        }

        AudioManager.Click();
        LastChoice = chosen;
        Destroy(choiceRoot.gameObject);
        choiceRoot = null;
        yield return null;
    }

    // ------------------------------------------------------------------ static shortcuts

    public static IEnumerator Say(Who who, string text)
    {
        if (Instance == null) yield break;
        yield return Instance.Line(who, text);
    }

    public static IEnumerator Ask(params string[] options)
    {
        if (Instance == null) yield break;
        yield return Instance.Choice(options);
    }

    public static IEnumerator Close()
    {
        if (Instance == null) yield break;
        yield return Instance.CloseDialogue();
    }
}