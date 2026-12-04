using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The game's whole on-screen UI, built from code. It creates itself and survives scene changes, so you never place it.
//   - health bar of the ACTIVE character (+ a small bar for the other one), essence count
//   - switch cooldown bar (top centre)
//   - hint box, toast messages, interact prompt, "EXPLORE" exit arrow, boss bar
//   - dialogue box + choices            (GameUI.Dialogue.cs)
//   - settings / pause menu + rebinding (GameUI.Settings.cs)
//   - black fade for scene changes, warm orange filter
public partial class GameUI : MonoBehaviour
{
    public static GameUI Instance { get; private set; }

    public static readonly Color Gold = new Color(1f, 0.82f, 0.45f);
    public static readonly Color OsseonColor = new Color(0.92f, 0.36f, 0.33f);
    public static readonly Color MycenaColor = new Color(0.45f, 0.83f, 0.4f);
    public static readonly Color KnowledgeColor = new Color(0.74f, 0.56f, 1f);

    private Transform hud;
    private Image warmImage;
    private Image fadeImage;
    private GameObject ownEventSystem;
    private bool inCutsceneScene;

    // player HUD
    private CanvasGroup playerGroup;
    private TextMeshProUGUI nameText, hpText, otherText, essenceText;
    private RectTransform hpFill, hpTrail, otherFill;
    private Image hpFillImg, otherFillImg;
    private float trailFrac = 1f;
    private int lastActive = -1;

    // switch cooldown
    private CanvasGroup switchGroup;
    private RectTransform switchFill;
    private TextMeshProUGUI switchLabel;

    // hint / toast / prompts
    private CanvasGroup hintGroup, toastGroup, exitGroup;
    private TextMeshProUGUI hintText, toastText, promptText, exitText;
    private RectTransform exitRect;
    private float hintTarget, toastTimer, toastDuration;
    private object exitOwner;
    private float exitAlpha, exitSlide;
    private string interactPrompt;

    // boss
    private CanvasGroup bossGroup;
    private TextMeshProUGUI bossName;
    private RectTransform bossFill, bossTrail;
    private float bossFrac = 1f, bossTrailFrac = 1f;

    // ------------------------------------------------------------------ boot

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("GameUI");
        DontDestroyOnLoad(go);
        go.AddComponent<GameUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        Canvas hudCanvas = UIKit.MakeCanvas(transform, "HUDCanvas", 100, true);
        Canvas warmCanvas = UIKit.MakeCanvas(transform, "WarmFilterCanvas", 500, false);
        Canvas fadeCanvas = UIKit.MakeCanvas(transform, "FadeCanvas", 1000, false);
        hud = hudCanvas.transform;

        warmImage = UIKit.Img(warmCanvas.transform, "Warm", new Color(1f, 0.55f, 0.15f, 0.12f));
        UIKit.Stretch(warmImage.rectTransform);

        BuildPlayerHud();
        BuildSwitchBar();
        BuildBossBar();
        BuildHintAndPrompts();
        BuildGear();
        BuildDialogue();
        BuildSettings(hud);

        fadeImage = UIKit.Img(fadeCanvas.transform, "Fade", new Color(0f, 0f, 0f, 0f));
        UIKit.Stretch(fadeImage.rectTransform);

        ApplyWarmFilter();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void Start()
    {
        EnsureEventSystem();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        inCutsceneScene = FindAnyObjectByType<CutsceneController>() != null;

        // Anywhere except the intro, the characters already know their names.
        if (!inCutsceneScene) GameState.NamesRevealed = true;

        // wipe anything left over from the previous scene
        HideBossBar();
        ClearHint();
        exitOwner = null;
        interactPrompt = null;
        toastTimer = 0f;
        GameState.InDialogue = false;
        if (dialogueGroup != null) dialogueGroup.alpha = 0f;
        dialogueVisible = false;
        if (choiceRoot != null) Destroy(choiceRoot.gameObject);

        ApplyWarmFilter();
        EnsureEventSystem();
    }

    private void EnsureEventSystem()
    {
        EventSystem[] all = FindObjectsByType<EventSystem>();
        if (all.Length == 0)
        {
            ownEventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            ownEventSystem.transform.SetParent(transform, false);
        }
        else if (all.Length > 1 && ownEventSystem != null)
        {
            Destroy(ownEventSystem);
            ownEventSystem = null;
        }
    }

    // ------------------------------------------------------------------ warm filter

    public static float WarmIntensity
    {
        get { return PlayerPrefs.GetFloat("warm_filter", 0.6f); }
        set { PlayerPrefs.SetFloat("warm_filter", Mathf.Clamp01(value)); }
    }

    public void ApplyWarmFilter()
    {
        if (warmImage == null) return;
        // Off during the intro (it should stay pure black).
        warmImage.color = new Color(1f, 0.55f, 0.15f, inCutsceneScene ? 0f : WarmIntensity * 0.2f);
    }

    // ------------------------------------------------------------------ building the HUD

    private void BuildPlayerHud()
    {
        RectTransform root = UIKit.NewRect(hud, "PlayerHUD");
        UIKit.Place(root, new Vector2(0f, 1f), new Vector2(110f, -80f), new Vector2(460f, 170f));
        playerGroup = root.gameObject.AddComponent<CanvasGroup>();
        playerGroup.alpha = 0f;
        playerGroup.blocksRaycasts = false;
        playerGroup.interactable = false;

        nameText = UIKit.Txt(root, "Name", "OSSEON", 32f, OsseonColor, TextAlignmentOptions.Left, FontStyles.Bold);
        UIKit.Place(nameText.rectTransform, new Vector2(0f, 1f), Vector2.zero, new Vector2(460f, 38f));

        Image bg = UIKit.Img(root, "BarBG", new Color(0.05f, 0.04f, 0.04f, 0.9f));
        UIKit.Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -42f), new Vector2(460f, 30f));
        Outline ol = bg.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(1f, 0.85f, 0.6f, 0.7f);
        ol.effectDistance = new Vector2(2f, -2f);
        Image trail = UIKit.Img(bg.transform, "Trail", new Color(1f, 1f, 1f, 0.75f));
        UIKit.Stretch(trail.rectTransform);
        hpTrail = trail.rectTransform;
        hpFillImg = UIKit.Img(bg.transform, "Fill", OsseonColor);
        UIKit.Stretch(hpFillImg.rectTransform);
        hpFill = hpFillImg.rectTransform;

        hpText = UIKit.Txt(root, "HPText", "100 / 100", 22f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        UIKit.Place(hpText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -42f), new Vector2(460f, 30f));

        otherText = UIKit.Txt(root, "OtherText", "MYCENA", 20f, MycenaColor, TextAlignmentOptions.Left);
        UIKit.Place(otherText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -80f), new Vector2(460f, 26f));
        Image obg = UIKit.Img(root, "OtherBG", new Color(0.05f, 0.04f, 0.04f, 0.9f));
        UIKit.Place(obg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -108f), new Vector2(300f, 10f));
        otherFillImg = UIKit.Img(obg.transform, "Fill", MycenaColor);
        UIKit.Stretch(otherFillImg.rectTransform);
        otherFill = otherFillImg.rectTransform;

        essenceText = UIKit.Txt(root, "Essence", "", 20f, new Color(0.7f, 1f, 0.85f), TextAlignmentOptions.Left);
        UIKit.Place(essenceText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -126f), new Vector2(460f, 28f));
    }

    private void BuildSwitchBar()
    {
        RectTransform root = UIKit.NewRect(hud, "SwitchBar");
        UIKit.Place(root, new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(420f, 40f));
        switchGroup = root.gameObject.AddComponent<CanvasGroup>();
        switchGroup.alpha = 0f;
        switchGroup.blocksRaycasts = false;
        switchGroup.interactable = false;

        switchLabel = UIKit.Txt(root, "Label", "SWITCH", 18f, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
        UIKit.Place(switchLabel.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(420f, 24f));

        Image bg = UIKit.Img(root, "BG", new Color(0.05f, 0.04f, 0.04f, 0.9f));
        UIKit.Place(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(420f, 10f));
        Image fill = UIKit.Img(bg.transform, "Fill", Gold);
        UIKit.Stretch(fill.rectTransform);
        switchFill = fill.rectTransform;
    }

    private void BuildBossBar()
    {
        RectTransform root = UIKit.NewRect(hud, "BossBar");
        UIKit.Place(root, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(900f, 70f));
        bossGroup = root.gameObject.AddComponent<CanvasGroup>();
        bossGroup.alpha = 0f;
        bossGroup.blocksRaycasts = false;
        bossGroup.interactable = false;

        bossName = UIKit.Txt(root, "Name", "BOSS", 28f, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
        UIKit.Place(bossName.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, 34f));

        Image bg = UIKit.Img(root, "BG", new Color(0.05f, 0.04f, 0.04f, 0.92f));
        UIKit.Place(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(900f, 22f));
        Outline ol = bg.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(1f, 0.85f, 0.6f, 0.7f);
        ol.effectDistance = new Vector2(2f, -2f);
        Image trail = UIKit.Img(bg.transform, "Trail", new Color(1f, 1f, 1f, 0.75f));
        UIKit.Stretch(trail.rectTransform);
        bossTrail = trail.rectTransform;
        Image fill = UIKit.Img(bg.transform, "Fill", new Color(0.85f, 0.25f, 0.15f, 1f));
        UIKit.Stretch(fill.rectTransform);
        bossFill = fill.rectTransform;
    }

    private void BuildHintAndPrompts()
    {
        // hint box
        RectTransform hintRoot = UIKit.NewRect(hud, "Hint");
        UIKit.Place(hintRoot, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1250f, 90f));
        hintGroup = hintRoot.gameObject.AddComponent<CanvasGroup>();
        hintGroup.alpha = 0f;
        hintGroup.blocksRaycasts = false;
        hintGroup.interactable = false;
        Image hbg = UIKit.Img(hintRoot, "BG", new Color(0.03f, 0.02f, 0.03f, 0.72f));
        UIKit.Stretch(hbg.rectTransform);
        Outline hol = hbg.gameObject.AddComponent<Outline>();
        hol.effectColor = new Color(1f, 0.82f, 0.45f, 0.6f);
        hol.effectDistance = new Vector2(2f, -2f);
        hintText = UIKit.Txt(hintRoot, "Text", "", 30f, Color.white);
        UIKit.Stretch(hintText.rectTransform, 24f, 6f, 24f, 6f);

        // toast
        RectTransform toastRoot = UIKit.NewRect(hud, "Toast");
        UIKit.Place(toastRoot, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(1200f, 56f));
        toastGroup = toastRoot.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        toastGroup.interactable = false;
        Image tbg = UIKit.Img(toastRoot, "BG", new Color(0.03f, 0.02f, 0.03f, 0.65f));
        UIKit.Stretch(tbg.rectTransform);
        toastText = UIKit.Txt(toastRoot, "Text", "", 28f, Color.white);
        UIKit.Stretch(toastText.rectTransform, 20f, 4f, 20f, 4f);

        // "[SPACE] Examine"
        promptText = UIKit.Txt(hud, "InteractPrompt", "", 32f, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
        UIKit.Place(promptText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 270f), new Vector2(900f, 46f));
        promptText.alpha = 0f;

        // "EXPLORE" with a bouncing arrow at the bottom of the screen
        exitRect = UIKit.NewRect(hud, "ExitPrompt");
        UIKit.Place(exitRect, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(500f, 100f));
        exitGroup = exitRect.gameObject.AddComponent<CanvasGroup>();
        exitGroup.alpha = 0f;
        exitGroup.blocksRaycasts = false;
        exitGroup.interactable = false;
        exitText = UIKit.Txt(exitRect, "Text", "EXPLORE", 40f, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
        UIKit.Place(exitText.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(500f, 50f));
        Image arrow = UIKit.Img(exitRect, "Arrow", Gold, UIKit.ArrowDown);
        UIKit.Place(arrow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(48f, 40f));
    }

    private void BuildGear()
    {
        Image gear = UIKit.Img(hud, "SettingsGear", new Color(1f, 0.9f, 0.7f, 0.85f), UIKit.Gear, true);
        UIKit.Place(gear.rectTransform, new Vector2(1f, 1f), new Vector2(-100f, -80f), new Vector2(64f, 64f));
        Button b = gear.gameObject.AddComponent<Button>();
        b.targetGraphic = gear;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.85f, 0.5f, 1f);
        cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        b.colors = cb;
        Navigation nav = new Navigation();
        nav.mode = Navigation.Mode.None;
        b.navigation = nav;
        b.onClick.AddListener(() => { AudioManager.Click(); ToggleSettings(); });
    }

    // ------------------------------------------------------------------ per-frame

    private void Update()
    {
        HandleSettingsInput();
        UpdatePlayerHud();
        UpdateBossBar();
        UpdateMessages();
    }

    private static void SetFill(RectTransform fill, float f)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(f), 1f);
    }

    private void UpdatePlayerHud()
    {
        float dt = Time.unscaledDeltaTime;
        PlayerMovement pm = PlayerMovement.Instance;
        bool show = pm != null && !inCutsceneScene;

        playerGroup.alpha = Mathf.MoveTowards(playerGroup.alpha, show ? 1f : 0f, dt * 4f);
        switchGroup.alpha = Mathf.MoveTowards(switchGroup.alpha, show ? (pm != null && pm.SwitchCooldown01 >= 1f && !pm.SwitchLocked ? 0.55f : 1f) : 0f, dt * 4f);
        if (!show) return;

        int a = GameState.ActiveCharacter;
        int o = 1 - a;

        // active character
        float f = GameState.HP[a] / (float)Mathf.Max(1, GameState.MaxHP[a]);
        if (a != lastActive) { trailFrac = f; lastActive = a; }
        trailFrac = f > trailFrac ? f : Mathf.MoveTowards(trailFrac, f, dt * 0.45f);
        SetFill(hpFill, f);
        SetFill(hpTrail, trailFrac);

        Color charColor = a == GameState.Osseon ? OsseonColor : MycenaColor;
        nameText.text = GameState.CharacterName(a).ToUpper();
        nameText.color = charColor;
        hpFillImg.color = GameState.Downed[a] ? new Color(0.5f, 0.5f, 0.5f) : charColor;
        hpText.text = GameState.Downed[a] ? "DOWN" : GameState.HP[a] + " / " + GameState.MaxHP[a];

        // the other character (small)
        float of = GameState.HP[o] / (float)Mathf.Max(1, GameState.MaxHP[o]);
        SetFill(otherFill, of);
        Color otherColor = o == GameState.Osseon ? OsseonColor : MycenaColor;
        otherFillImg.color = GameState.Downed[o] ? new Color(0.5f, 0.5f, 0.5f) : otherColor;
        otherText.color = otherColor;
        otherText.text = GameState.CharacterName(o).ToUpper() + (GameState.Downed[o]
            ? "  -  DOWN (recovering: " + GameState.HP[o] + "/" + Mathf.CeilToInt(GameState.MaxHP[o] * PlayerHealth.ReviveFraction) + ")"
            : "  " + GameState.HP[o] + "/" + GameState.MaxHP[o]);

        essenceText.text = "ESSENCE  " + GameState.Essence + (GameState.Essence > 0 ? "    " + KeyBindings.Tag(GameAction.Heal) + " to heal" : "");

        // switch cooldown bar
        float ready = pm.SwitchCooldown01;
        SetFill(switchFill, ready);
        if (pm.SwitchLocked)
        {
            switchLabel.text = GameState.CharacterName(o).ToUpper() + " IS DOWN - CAN'T SWITCH";
            switchLabel.color = new Color(1f, 0.45f, 0.4f);
        }
        else if (ready < 1f)
        {
            switchLabel.text = "SWITCH RECHARGING";
            switchLabel.color = Gold;
        }
        else
        {
            switchLabel.text = "SWITCH " + KeyBindings.Tag(GameAction.Switch);
            switchLabel.color = new Color(1f, 1f, 1f, 0.8f);
        }
    }

    private void UpdateBossBar()
    {
        float dt = Time.unscaledDeltaTime;
        bossTrailFrac = bossFrac > bossTrailFrac ? bossFrac : Mathf.MoveTowards(bossTrailFrac, bossFrac, dt * 0.25f);
        SetFill(bossFill, bossFrac);
        SetFill(bossTrail, bossTrailFrac);
    }

    private void UpdateMessages()
    {
        float dt = Time.unscaledDeltaTime;
        bool talking = GameState.InDialogue;

        // hint
        hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, talking ? 0f : hintTarget, dt * 5f);

        // toast
        if (toastTimer > 0f)
        {
            toastTimer -= dt;
            float a = Mathf.Clamp01(Mathf.Min(toastTimer, toastDuration - toastTimer) * 5f);
            toastGroup.alpha = a;
        }
        else toastGroup.alpha = 0f;

        // interact prompt
        float pa = (!talking && !string.IsNullOrEmpty(interactPrompt)) ? 1f : 0f;
        promptText.alpha = Mathf.MoveTowards(promptText.alpha, pa, dt * 8f);
        if (!string.IsNullOrEmpty(interactPrompt)) promptText.text = interactPrompt;

        // exit prompt (bounces; slides down off the screen as you get to the door)
        float target = (exitOwner != null && !talking) ? exitAlpha : 0f;
        exitGroup.alpha = Mathf.MoveTowards(exitGroup.alpha, target, dt * 4f);
        float bounce = Mathf.Sin(Time.unscaledTime * 4f) * 8f;
        exitRect.anchoredPosition = new Vector2(0f, 40f + bounce - exitSlide * 150f);
    }

    // ------------------------------------------------------------------ public API (call these from any script)

    public static void Notify(string text, float seconds = 2.8f)
    {
        if (Instance == null) return;
        Instance.toastText.text = text;
        Instance.toastDuration = seconds;
        Instance.toastTimer = seconds;
    }

    public static void Hint(string text)
    {
        if (Instance == null) return;
        Instance.hintText.text = text;
        Instance.hintTarget = 1f;
    }

    public static void ClearHint()
    {
        if (Instance == null) return;
        Instance.hintTarget = 0f;
    }

    public static void SetInteractPrompt(string text)
    {
        if (Instance != null) Instance.interactPrompt = text;
    }

    // Door arrow. strength 0..1 = how visible, slide 0..1 = how far it has sunk off the bottom of the screen.
    public static void SetExitPrompt(object owner, string text, float strength, float slide)
    {
        if (Instance == null) return;
        Instance.exitOwner = owner;
        Instance.exitText.text = text;
        Instance.exitAlpha = Mathf.Clamp01(strength);
        Instance.exitSlide = Mathf.Clamp01(slide);
    }

    public static void ClearExitPrompt(object owner)
    {
        if (Instance != null && Instance.exitOwner == owner) Instance.exitOwner = null;
    }

    public static void ShowBossBar(string bossDisplayName)
    {
        if (Instance == null) return;
        Instance.bossName.text = bossDisplayName;
        Instance.bossFrac = 1f;
        Instance.bossTrailFrac = 1f;
        Instance.bossGroup.alpha = 1f;
    }

    public static void SetBossBar(float fraction)
    {
        if (Instance != null) Instance.bossFrac = Mathf.Clamp01(fraction);
    }

    public static void HideBossBar()
    {
        if (Instance != null) Instance.bossGroup.alpha = 0f;
    }

    // ------------------------------------------------------------------ fading + scene changes

    public IEnumerator FadeRoutine(float targetAlpha, float duration)
    {
        float start = fadeImage.color.a;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(start, targetAlpha, Mathf.SmoothStep(0f, 1f, t / duration));
            fadeImage.color = new Color(0f, 0f, 0f, a);
            yield return null;
        }
        fadeImage.color = new Color(0f, 0f, 0f, targetAlpha);
    }

    // Smooth cut-to-black, load the scene, fade back in. spawnId says where the player appears.
    public static void GoToScene(string scene, string spawnId = "", Action beforeLoad = null)
    {
        if (Instance == null)
        {
            GameState.SpawnId = spawnId ?? "";
            SceneManager.LoadScene(scene);
            return;
        }
        if (GameState.Transitioning) return;
        Instance.StartCoroutine(Instance.TransitionRoutine(scene, spawnId, beforeLoad));
    }

    private IEnumerator TransitionRoutine(string scene, string spawnId, Action beforeLoad)
    {
        GameState.Transitioning = true;
        yield return FadeRoutine(1f, 0.7f);

        if (beforeLoad != null) beforeLoad();
        GameState.SpawnId = spawnId ?? "";

        AsyncOperation op = SceneManager.LoadSceneAsync(scene);
        while (!op.isDone) yield return null;
        yield return null;
        yield return null;

        yield return FadeRoutine(0f, 0.9f);
        GameState.Transitioning = false;
    }

    // Fade to black / back without changing scene (used for cutscene-like moments)
    public static IEnumerator FadeBlack(bool toBlack, float duration = 0.8f)
    {
        if (Instance == null) yield break;
        yield return Instance.FadeRoutine(toBlack ? 1f : 0f, duration);
    }
}
