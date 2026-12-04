using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// EDITOR TOOL - must live in a folder called "Editor" inside Assets.
// Menu: Tools > Game Setup > Dialogue Expressions
//
// Lists EVERY line of dialogue in the game (scanned from your scripts). Drop an expression sprite on a line and
// the character shows that sprite from that line onward. Lines you leave empty keep the character's previous sprite.
public class DialogueExpressionsWindow : EditorWindow
{
    private const string AssetPath = "Assets/Resources/GameAssets.asset";

    private GameAssets assets;
    private SerializedObject so;
    private Vector2 scroll;
    private int speakerFilter;      // 0 = everyone, then one per Who
    private string search = "";
    private readonly Dictionary<string, bool> open = new Dictionary<string, bool>();

    [MenuItem("Tools/Game Setup/Dialogue Expressions")]
    public static void Open()
    {
        DialogueExpressionsWindow w = GetWindow<DialogueExpressionsWindow>("Dialogue Expressions");
        w.minSize = new Vector2(620f, 420f);
        w.Load();
    }

    private void OnEnable() { Load(); }

    private void Load()
    {
        assets = AssetDatabase.LoadAssetAtPath<GameAssets>(AssetPath);
        so = assets != null ? new SerializedObject(assets) : null;
    }

    // ------------------------------------------------------------------ scanning the scripts

    private struct Found { public Who who; public string group; public string text; }

    private static Who ParseWho(string name)
    {
        switch (name)
        {
            case "Know": return Who.Knowledge;
            case "Narration": return Who.Knowledge;
        }
        try { return (Who)System.Enum.Parse(typeof(Who), name); }
        catch { return Who.Knowledge; }
    }

    private static List<Found> ScanScripts()
    {
        List<Found> list = new List<Found>();
        HashSet<string> seen = new HashSet<string>();

        string str = "\"((?:[^\"\\\\]|\\\\.)*)\"";
        Regex direct = new Regex(@"GameUI\.Say\(\s*Who\.(\w+)\s*,\s*" + str);
        Regex helper = new Regex(@"\b(Know|Rowan|Osseon|Mycena|Ascleria|Altus)\(\s*" + str + @"\s*\)");
        Regex cutscene = new Regex(@"\bSay\(\s*Speaker\.(\w+)\s*,\s*" + str);
        Regex methodName = new Regex(@"(?:public|private|internal)\s+(?:static\s+)?IEnumerator\s+(\w+)\s*\(");

        foreach (string file in Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories))
        {
            string norm = file.Replace('\\', '/');
            if (norm.Contains("/Editor/")) continue;
            string code = File.ReadAllText(file);
            string fileName = Path.GetFileNameWithoutExtension(file);

            foreach (Regex rx in new[] { direct, helper, cutscene })
            {
                foreach (Match m in rx.Matches(code))
                {
                    string text;
                    try { text = Regex.Unescape(m.Groups[2].Value); }
                    catch { text = m.Groups[2].Value; }
                    if (string.IsNullOrWhiteSpace(text)) continue;

                    Who who = ParseWho(m.Groups[1].Value);

                    string group = fileName;
                    Match last = null;
                    foreach (Match mm in methodName.Matches(code.Substring(0, m.Index))) last = mm;
                    if (last != null && last.Success && fileName == "Conversations") group = last.Groups[1].Value;
                    else if (fileName == "Conversations") group = "Conversations";

                    string key = (int)who + "|" + text;
                    if (!seen.Add(key)) continue;
                    list.Add(new Found { who = who, group = group, text = text });
                }
            }
        }
        return list;
    }

    private void Rescan()
    {
        if (so == null) return;
        so.Update();
        SerializedProperty list = so.FindProperty("lineExpressions");

        // remember what you've already assigned
        Dictionary<string, Object> have = new Dictionary<string, Object>();
        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            Object spr = e.FindPropertyRelative("sprite").objectReferenceValue;
            if (spr == null) continue;
            have[e.FindPropertyRelative("who").enumValueIndex + "|" + e.FindPropertyRelative("text").stringValue] = spr;
        }

        List<Found> found = ScanScripts();
        list.arraySize = found.Count;
        HashSet<string> used = new HashSet<string>();
        for (int i = 0; i < found.Count; i++)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("who").enumValueIndex = (int)found[i].who;
            e.FindPropertyRelative("group").stringValue = found[i].group;
            e.FindPropertyRelative("text").stringValue = found[i].text;
            string key = (int)found[i].who + "|" + found[i].text;
            Object spr;
            e.FindPropertyRelative("sprite").objectReferenceValue = have.TryGetValue(key, out spr) ? spr : null;
            if (spr != null) used.Add(key);
        }

        // sprites whose line text has since changed in the scripts: keep them at the bottom so nothing is lost
        int extra = 0;
        foreach (KeyValuePair<string, Object> kv in have)
        {
            if (used.Contains(kv.Key)) continue;
            int bar = kv.Key.IndexOf('|');
            list.arraySize++;
            SerializedProperty e = list.GetArrayElementAtIndex(list.arraySize - 1);
            e.FindPropertyRelative("who").enumValueIndex = int.Parse(kv.Key.Substring(0, bar));
            e.FindPropertyRelative("group").stringValue = "(line text changed - re-assign or delete)";
            e.FindPropertyRelative("text").stringValue = kv.Key.Substring(bar + 1);
            e.FindPropertyRelative("sprite").objectReferenceValue = kv.Value;
            extra++;
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(assets);
        AssetDatabase.SaveAssets();
        Debug.Log("Dialogue Expressions: found " + found.Count + " lines" + (extra > 0 ? " (" + extra + " old ones kept at the bottom)" : "") + ".");
    }

    // ------------------------------------------------------------------ window

    private static readonly string[] speakerNames = { "Everyone", "Narrator", "Osseon", "Mycena", "Rowan", "Ascleria", "Altus" };
    private static readonly Who[] speakerWho = { Who.Knowledge, Who.Knowledge, Who.Osseon, Who.Mycena, Who.Rowan, Who.Ascleria, Who.Altus };

    private void OnGUI()
    {
        if (assets == null || so == null)
        {
            Load();
            EditorGUILayout.HelpBox("Assets/Resources/GameAssets.asset not found.\nRun Tools > Game Setup > 1 - Create Assets and Prefabs first.", MessageType.Warning);
            return;
        }

        so.Update();

        EditorGUILayout.HelpBox(
            "Drop a sprite on a line and that character shows it from this line on, until another line gives them a new one.\n" +
            "Leave a line empty to keep their previous expression. If you leave everything empty (e.g. Knowledge) no picture is shown.",
            MessageType.None);

        // default sprites
        EditorGUILayout.LabelField("Starting expression per character (used until a line sets one)", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        DefaultField("Osseon", "osseonDefaultExpression");
        DefaultField("Mycena", "mycenaDefaultExpression");
        DefaultField("Rowan", "rowanDefaultExpression");
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        DefaultField("Ascleria", "ascleriaDefaultExpression");
        DefaultField("Altus", "altusDefaultExpression");
        DefaultField("Narrator", "knowledgeDefaultExpression");
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Scan scripts for dialogue lines", GUILayout.Height(26))) Rescan();
        speakerFilter = EditorGUILayout.Popup(speakerFilter, speakerNames, GUILayout.Width(110), GUILayout.Height(26));
        EditorGUILayout.EndHorizontal();
        search = EditorGUILayout.TextField("Search", search);

        SerializedProperty list = so.FindProperty("lineExpressions");
        if (list.arraySize == 0)
        {
            EditorGUILayout.HelpBox("No lines yet. Click 'Scan scripts for dialogue lines'. (Run it again any time you change the dialogue; your sprites are kept.)", MessageType.Info);
            so.ApplyModifiedProperties();
            return;
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        string currentGroup = null;
        bool groupOpen = true;
        int assigned = 0;

        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            Who who = (Who)e.FindPropertyRelative("who").enumValueIndex;
            string group = e.FindPropertyRelative("group").stringValue;
            string text = e.FindPropertyRelative("text").stringValue;
            SerializedProperty spr = e.FindPropertyRelative("sprite");
            if (spr.objectReferenceValue != null) assigned++;

            if (speakerFilter > 0 && who != speakerWho[speakerFilter]) continue;
            if (!string.IsNullOrEmpty(search) && text.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0 &&
                who.ToString().IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0) continue;

            if (group != currentGroup)
            {
                currentGroup = group;
                bool isOpen;
                if (!open.TryGetValue(group, out isOpen)) isOpen = false;
                groupOpen = EditorGUILayout.Foldout(isOpen, group, true, EditorStyles.foldoutHeader);
                open[group] = groupOpen;
            }
            if (!groupOpen && string.IsNullOrEmpty(search) && speakerFilter == 0) continue;

            EditorGUILayout.BeginHorizontal();
            GUIStyle tag = new GUIStyle(EditorStyles.miniBoldLabel);
            GUILayout.Label(who == Who.Knowledge ? "NARRATOR" : who.ToString().ToUpper(), tag, GUILayout.Width(76));
            GUIStyle wrap = new GUIStyle(EditorStyles.label) { wordWrap = true };
            GUILayout.Label(text, wrap, GUILayout.ExpandWidth(true));
            spr.objectReferenceValue = EditorGUILayout.ObjectField(spr.objectReferenceValue, typeof(Sprite), false, GUILayout.Width(90));
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.LabelField(assigned + " of " + list.arraySize + " lines have an expression sprite.", EditorStyles.miniLabel);

        if (so.ApplyModifiedProperties()) EditorUtility.SetDirty(assets);
    }

    private void DefaultField(string label, string property)
    {
        SerializedProperty p = so.FindProperty(property);
        EditorGUILayout.BeginVertical(GUILayout.Width(190));
        GUILayout.Label(label, EditorStyles.miniLabel);
        p.objectReferenceValue = EditorGUILayout.ObjectField(p.objectReferenceValue, typeof(Sprite), false);
        EditorGUILayout.EndVertical();
    }
}