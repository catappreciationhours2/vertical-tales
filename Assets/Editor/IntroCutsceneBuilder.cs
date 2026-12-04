using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// EDITOR TOOL - must live in a folder called "Editor" inside Assets.
// Menu: Tools > Intro Cutscene > Build UI In Open Scene
// Builds the whole cutscene UI (canvas, eyes, letterbox, narration, bordered dialogue box, portraits, choice box)
// and wires every field on a new CutsceneController object. You only drag in your 4 pictures afterwards.
public static class IntroCutsceneBuilder
{
    [MenuItem("Tools/Intro Cutscene/Build UI In Open Scene")]
    public static void Build()
    {
        if (UnityEngine.Object.FindAnyObjectByType<CutsceneController>() != null)
        {
            EditorUtility.DisplayDialog("Intro Cutscene",
                "This scene already has a CutsceneController.\nDelete the old IntroCanvas and CutsceneController objects first, then run this again.",
                "OK");
            return;
        }

        Color lavender = new Color(0.86f, 0.80f, 0.96f);   // Knowledge's colour (purple) from the design doc
        Color grey = new Color(0.65f, 0.65f, 0.65f);

        // ---------------------------------------------------------------- canvas
        GameObject canvasGO = new GameObject("IntroCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Build Intro Cutscene UI");

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvasGO.transform;

        // ---------------------------------------------------------------- black background
        RectTransform bg = NewRect("Background", root);
        Stretch(bg);
        AddImage(bg, Color.black);

        // ---------------------------------------------------------------- eyes (closed underneath, open on top)
        RectTransform eyesRootRT = NewRect("EyesRoot", root);
        Stretch(eyesRootRT);
        CanvasGroup eyesRootCG = AddGroup(eyesRootRT, 0f);

        RectTransform closedRT = NewRect("EyesClosed", eyesRootRT);
        Stretch(closedRT);
        Image closedImg = AddImage(closedRT, Color.white);
        closedImg.preserveAspect = true;

        RectTransform openRT = NewRect("EyesOpen", eyesRootRT);
        Stretch(openRT);
        Image openImg = AddImage(openRT, Color.white);
        openImg.preserveAspect = true;
        CanvasGroup eyesOpenCG = AddGroup(openRT, 0f);

        // ---------------------------------------------------------------- cinematic letterbox bars (delete "Letterbox" if you don't want them)
        RectTransform letterbox = NewRect("Letterbox", root);
        Stretch(letterbox);

        RectTransform barTop = NewRect("BarTop", letterbox);
        barTop.anchorMin = new Vector2(0f, 1f);
        barTop.anchorMax = new Vector2(1f, 1f);
        barTop.pivot = new Vector2(0.5f, 1f);
        barTop.offsetMin = new Vector2(0f, -100f);
        barTop.offsetMax = new Vector2(0f, 0f);
        AddImage(barTop, Color.black);

        RectTransform barBottom = NewRect("BarBottom", letterbox);
        barBottom.anchorMin = new Vector2(0f, 0f);
        barBottom.anchorMax = new Vector2(1f, 0f);
        barBottom.pivot = new Vector2(0.5f, 0f);
        barBottom.offsetMin = new Vector2(0f, 0f);
        barBottom.offsetMax = new Vector2(0f, 100f);
        AddImage(barBottom, Color.black);

        // ---------------------------------------------------------------- narration
        RectTransform narrationRT = NewRect("Narration", root);
        Stretch(narrationRT);
        CanvasGroup narrationCG = AddGroup(narrationRT, 0f);

        RectTransform narrationTextRT = NewRect("NarrationText", narrationRT);
        Place(narrationTextRT, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1300f, 420f));
        TextMeshProUGUI narrationTMP = AddText(narrationTextRT, "", 46f, TextAlignmentOptions.Center, lavender);

        // ---------------------------------------------------------------- portraits (drawn BEFORE the box so the box overlaps their bottom edge)
        RectTransform osseonRT = NewRect("OsseonPortrait", root);
        Place(osseonRT, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(520f, 300f), new Vector2(760f, 760f));
        Image osseonImg = AddImage(osseonRT, Color.white);
        osseonImg.preserveAspect = true;
        CanvasGroup osseonCG = AddGroup(osseonRT, 0f);

        RectTransform mycenaRT = NewRect("MycenaPortrait", root);
        Place(mycenaRT, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(-520f, 300f), new Vector2(760f, 760f));
        Image mycenaImg = AddImage(mycenaRT, Color.white);
        mycenaImg.preserveAspect = true;
        CanvasGroup mycenaCG = AddGroup(mycenaRT, 0f);

        // ---------------------------------------------------------------- dialogue box: white border (outer) + black fill (Inner)
        RectTransform dialogueRT = NewRect("Dialogue", root);
        Stretch(dialogueRT);
        CanvasGroup dialogueCG = AddGroup(dialogueRT, 0f);

        RectTransform boxRT = NewRect("DialogueBox", dialogueRT);
        boxRT.anchorMin = new Vector2(0f, 0f);
        boxRT.anchorMax = new Vector2(1f, 0f);
        boxRT.pivot = new Vector2(0.5f, 0f);
        boxRT.offsetMin = new Vector2(160f, 110f);     // left padding, distance from bottom
        boxRT.offsetMax = new Vector2(-160f, 370f);    // right padding, top edge (110 + 260 tall)
        AddImage(boxRT, Color.white);

        RectTransform boxInner = NewRect("Inner", boxRT);
        Stretch(boxInner, 4f, 4f, 4f, 4f);              // 4 pixel white border
        AddImage(boxInner, Color.black);

        RectTransform nameRT = NewRect("SpeakerName", boxInner);
        Place(nameRT, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -22f), new Vector2(700f, 56f));
        TextMeshProUGUI nameTMP = AddText(nameRT, "NAME", 38f, TextAlignmentOptions.TopLeft, Color.white);
        nameTMP.fontStyle = FontStyles.Bold;

        RectTransform dialogueTextRT = NewRect("DialogueText", boxInner);
        Stretch(dialogueTextRT, 44f, 44f, 90f, 28f);
        TextMeshProUGUI dialogueTMP = AddText(dialogueTextRT, "", 38f, TextAlignmentOptions.TopLeft, Color.white);

        // ---------------------------------------------------------------- choice box
        RectTransform choiceRT = NewRect("Choice", root);
        Place(choiceRT, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(520f, 96f));
        AddImage(choiceRT, Color.white);
        CanvasGroup choiceCG = AddGroup(choiceRT, 0f);

        RectTransform choiceInner = NewRect("Inner", choiceRT);
        Stretch(choiceInner, 4f, 4f, 4f, 4f);
        AddImage(choiceInner, Color.black);

        RectTransform choiceTextRT = NewRect("ChoiceText", choiceInner);
        Stretch(choiceTextRT);
        TextMeshProUGUI choiceTMP = AddText(choiceTextRT, "> Remember.", 40f, TextAlignmentOptions.Center, Color.white);

        // ---------------------------------------------------------------- "SPACE" hint
        RectTransform contRT = NewRect("ContinueIndicator", root);
        Place(contRT, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(400f, 44f));
        CanvasGroup contCG = AddGroup(contRT, 0f);
        AddText(contRT, "SPACE", 24f, TextAlignmentOptions.Center, grey);

        // ---------------------------------------------------------------- controller object + wiring
        GameObject ctrlGO = new GameObject("CutsceneController");
        Undo.RegisterCreatedObjectUndo(ctrlGO, "Build Intro Cutscene UI");
        CutsceneController ctrl = ctrlGO.AddComponent<CutsceneController>();

        SerializedObject so = new SerializedObject(ctrl);
        Wire(so, "eyesRoot", eyesRootCG);
        Wire(so, "eyesOpen", eyesOpenCG);
        Wire(so, "narrationGroup", narrationCG);
        Wire(so, "narrationText", narrationTMP);
        Wire(so, "dialogueGroup", dialogueCG);
        Wire(so, "speakerNameText", nameTMP);
        Wire(so, "dialogueText", dialogueTMP);
        Wire(so, "osseonPortrait", osseonCG);
        Wire(so, "mycenaPortrait", mycenaCG);
        Wire(so, "choiceGroup", choiceCG);
        Wire(so, "choiceText", choiceTMP);
        Wire(so, "continueIndicator", contCG);
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = ctrlGO;

        EditorUtility.DisplayDialog("Intro Cutscene",
            "UI built!\n\nNow drag your 4 pictures onto the 'Source Image' of:\n" +
            "  EyesRoot > EyesClosed\n  EyesRoot > EyesOpen\n  OsseonPortrait\n  MycenaPortrait\n\n" +
            "Then set 'Next Scene Name' on the CutsceneController.",
            "OK");
    }

    // ---------------------------------------------------------------- helpers

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    // Fill the parent, with optional padding on each side
    private static void Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    private static Image AddImage(RectTransform rt, Color color)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static CanvasGroup AddGroup(RectTransform rt, float alpha)
    {
        CanvasGroup cg = rt.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = alpha;
        cg.interactable = false;
        cg.blocksRaycasts = false;
        return cg;
    }

    private static TextMeshProUGUI AddText(RectTransform rt, string text, float size, TextAlignmentOptions align, Color color)
    {
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void Wire(SerializedObject so, string property, UnityEngine.Object value)
    {
        SerializedProperty p = so.FindProperty(property);
        if (p == null)
        {
            Debug.LogError("IntroCutsceneBuilder: CutsceneController has no field called " + property);
            return;
        }
        p.objectReferenceValue = value;
    }
}
