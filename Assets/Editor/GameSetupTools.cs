using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// EDITOR TOOL - must live in a folder called "Editor" inside Assets.
// Menu: Tools > Game Setup > ...   Run the numbered items in order (see the guide).
public static class GameSetupTools
{
    private const string PrefabDir = "Assets/Prefabs";
    private const string SceneDir = "Assets/Scenes";
    private const string PlayerPrefab = PrefabDir + "/Player.prefab";
    private const string NonaPrefab = PrefabDir + "/Nona.prefab";
    private const string CameraPrefab = PrefabDir + "/MainCamera.prefab";
    private const string BorderPrefab = PrefabDir + "/ScreenBorder.prefab";
    private const string DogPrefab = PrefabDir + "/Dog.prefab";
    private const string WhiteSpritePath = "Assets/Art/Generated/WhitePixel.png";

    // ------------------------------------------------------------------------------------------------ helpers

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    private static Sprite GetWhiteSprite()
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
        if (existing != null) return existing;

        EnsureFolder("Assets/Art/Generated");
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] px = new Color[16];
        for (int i = 0; i < px.Length; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(WhiteSpritePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(WhiteSpritePath);

        TextureImporter ti = AssetImporter.GetAtPath(WhiteSpritePath) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 4f;     // 4px / 4 ppu = exactly 1 world unit
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
    }

    private static int EnsureLayer(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing >= 0) return existing;

        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return -1;
        SerializedObject tm = new SerializedObject(assets[0]);
        SerializedProperty layers = tm.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty p = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue))
            {
                p.stringValue = layerName;
                tm.ApplyModifiedProperties();
                return i;
            }
        }
        return -1;
    }

    private static GameObject SavePrefab(GameObject go, string path, System.Text.StringBuilder log)
    {
        if (go == null) return null;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            log.AppendLine("- " + Path.GetFileName(path) + " already exists (kept).");
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        if (PrefabUtility.IsPartOfPrefabInstance(go))
        {
            log.AppendLine("- " + go.name + " is already part of another prefab - skipped.");
            return null;
        }
        GameObject saved = PrefabUtility.SaveAsPrefabAssetAndConnect(go, path, InteractionMode.AutomatedAction);
        log.AppendLine("- saved " + Path.GetFileName(path));
        return saved;
    }

    private static GameObject Inst(string prefabPath, Vector3 pos)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return null;
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.position = pos;
        return go;
    }

    private static GameObject Spawn(string id, Vector3 pos, Transform parent = null)
    {
        GameObject go = new GameObject("SpawnPoint_" + id);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = pos;
        SceneSpawnPoint sp = go.AddComponent<SceneSpawnPoint>();
        sp.spawnId = id;
        return go;
    }

    private static SceneDoor MakeDoor(string name, Vector3 pos, Vector2 size, string scene, string spawn, string flag,
        string locked, string prompt, Sprite white)
    {
        GameObject go = Placeholders.MakeBlock(name, pos, Vector2.one, new Color(0.95f, 0.8f, 0.4f, 0.35f), -4, white);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
        col.isTrigger = true;
        go.GetComponent<SpriteRenderer>().enabled = false;      // the door box is invisible; its outline shows in the Scene view
        SceneDoor d = go.AddComponent<SceneDoor>();
        d.targetScene = scene;
        d.targetSpawnId = spawn;
        d.requiredFlag = flag;
        d.lockedMessage = locked;
        d.promptText = prompt;
        return d;
    }

    private static void MakeRoom(Vector2 size, Color floorColor, Sprite white)
    {
        GameObject root = new GameObject("Room");
        Placeholders.MakeBlock("Floor", Vector3.zero, size, floorColor, -10, white, root.transform);
        Color wall = new Color(floorColor.r * 0.45f, floorColor.g * 0.45f, floorColor.b * 0.45f, 1f);
        float t = 3f;
        MakeWall(root.transform, "Wall_Top", new Vector3(0f, size.y * 0.5f + t * 0.5f, 0f), new Vector2(size.x + t * 2f, t), wall, white);
        MakeWall(root.transform, "Wall_Bottom", new Vector3(0f, -size.y * 0.5f - t * 0.5f, 0f), new Vector2(size.x + t * 2f, t), wall, white);
        MakeWall(root.transform, "Wall_Left", new Vector3(-size.x * 0.5f - t * 0.5f, 0f, 0f), new Vector2(t, size.y), wall, white);
        MakeWall(root.transform, "Wall_Right", new Vector3(size.x * 0.5f + t * 0.5f, 0f, 0f), new Vector2(t, size.y), wall, white);
    }

    private static void MakeWall(Transform parent, string name, Vector3 pos, Vector2 size, Color c, Sprite white)
    {
        GameObject w = Placeholders.MakeBlock(name, pos, size, c, -9, white, parent);
        BoxCollider2D col = w.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
    }

    private static void SetupCamera(Vector2 size)
    {
        GameObject cam = Inst(CameraPrefab, new Vector3(0f, 0f, -10f));
        if (cam == null) return;
        CameraMovement cm = cam.GetComponent<CameraMovement>();
        if (cm != null)
        {
            cm.useMapBounds = true;
            cm.mapMin = -size * 0.5f;
            cm.mapMax = size * 0.5f;
        }
        Inst(BorderPrefab, Vector3.zero);   // only if you saved one
    }

    private static bool Prerequisites()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(CameraPrefab) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(NonaPrefab) == null)
        {
            EditorUtility.DisplayDialog("Game Setup",
                "Missing prefabs. Open your 'main' scene and run:\n  Tools > Game Setup > 1 - Create Assets and Prefabs\nfirst.", "OK");
            return false;
        }
        return true;
    }

    private static string ScenePath(string name) { return SceneDir + "/" + name + ".unity"; }

    // ------------------------------------------------------------------------------------------------ 1

    [MenuItem("Tools/Game Setup/1 - Create Assets and Prefabs (open 'main' first)")]
    public static void CreateAssetsAndPrefabs()
    {
        System.Text.StringBuilder log = new System.Text.StringBuilder();
        EnsureFolder("Assets/Resources");
        EnsureFolder(PrefabDir);
        EnsureFolder(SceneDir);

        if (AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Resources/GameAssets.asset") == null)
        {
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameAssets>(), "Assets/Resources/GameAssets.asset");
            log.AppendLine("- created Assets/Resources/GameAssets.asset (drag your audio + art into it)");
        }
        else log.AppendLine("- GameAssets.asset already exists (kept).");

        GetWhiteSprite();
        EnsureLayer("Enemy");

        PlayerMovement pm = Object.FindAnyObjectByType<PlayerMovement>();
        if (pm != null) SavePrefab(pm.gameObject, PlayerPrefab, log); else log.AppendLine("! no Player (PlayerMovement) in this scene.");

        NonaBoss nona = Object.FindAnyObjectByType<NonaBoss>();
        if (nona != null) SavePrefab(nona.gameObject, NonaPrefab, log);
        else if (AssetDatabase.LoadAssetAtPath<GameObject>(NonaPrefab) == null) log.AppendLine("! no Nona in this scene.");

        CameraMovement cm = Object.FindAnyObjectByType<CameraMovement>();
        if (cm != null) SavePrefab(cm.gameObject, CameraPrefab, log); else log.AppendLine("! no camera with CameraMovement in this scene.");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Game Setup - step 1", log.ToString() +
            "\nOptional: select your screen-border canvas in the Hierarchy and run\nTools > Game Setup > Save Selected as ScreenBorder Prefab.", "OK");
    }

    [MenuItem("Tools/Game Setup/Save Selected as ScreenBorder Prefab")]
    public static void SaveBorderPrefab()
    {
        GameObject sel = Selection.activeGameObject;
        if (sel == null) { EditorUtility.DisplayDialog("Game Setup", "Select your border canvas in the Hierarchy first.", "OK"); return; }
        EnsureFolder(PrefabDir);
        System.Text.StringBuilder log = new System.Text.StringBuilder();
        SavePrefab(sel, BorderPrefab, log);
        EditorUtility.DisplayDialog("Game Setup", log.ToString(), "OK");
    }

    // ------------------------------------------------------------------------------------------------ 2

    [MenuItem("Tools/Game Setup/2 - Prepare Temple Scene (open 'main' first)")]
    public static void PrepareTemple()
    {
        PlayerMovement pm = Object.FindAnyObjectByType<PlayerMovement>();
        if (pm == null) { EditorUtility.DisplayDialog("Game Setup", "Open your 'main' scene (the one with the player) first.", "OK"); return; }

        System.Text.StringBuilder log = new System.Text.StringBuilder();
        Sprite white = GetWhiteSprite();
        Vector3 p = pm.transform.position;

        if (Object.FindAnyObjectByType<TempleTutorial>() == null)
        {
            new GameObject("TempleTutorial").AddComponent<TempleTutorial>();
            log.AppendLine("- added TempleTutorial");
        }

        // exit door: at the selected object, otherwise below the player
        Vector3 doorPos = Selection.activeTransform != null ? Selection.activeTransform.position : new Vector3(p.x, p.y - 8f, 0f);
        bool hasDoor = false;
        foreach (SceneDoor d in Object.FindObjectsByType<SceneDoor>())
            if (d.targetScene == SceneNames.Corridor) hasDoor = true;
        if (!hasDoor)
        {
            SceneDoor door = MakeDoor("Door_ToCorridor", doorPos, new Vector2(4f, 1.5f), SceneNames.Corridor, "from_temple",
                Flags.TempleTutorialDone, "Not yet. Finish what the narrator is showing you first.", "EXPLORE", white);
            door.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0f);   // invisible; the collider is what matters
            log.AppendLine("- added exit door 'Door_ToCorridor' at " + doorPos + " (move/resize it onto your steps)");
        }

        bool hasDefault = false, hasBack = false;
        foreach (SceneSpawnPoint s in Object.FindObjectsByType<SceneSpawnPoint>())
        {
            if (s.spawnId == "default") hasDefault = true;
            if (s.spawnId == "from_corridor") hasBack = true;
        }
        if (!hasDefault) Spawn("default", p);
        if (!hasBack) { Spawn("from_corridor", doorPos + new Vector3(0f, 2.2f, 0f)); log.AppendLine("- added spawn points (move 'from_corridor' to just above your steps)"); }

        if (Object.FindObjectsByType<PlantInteractable>().Length == 0)
        {
            GameAssets ga = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Resources/GameAssets.asset");
            GameObject plant = new GameObject("Plant_Vine");
            plant.transform.position = p + new Vector3(0f, 3f, 0f);
            SpriteRenderer sr = plant.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 0;
            sr.sprite = (ga != null && ga.deadPlant != null) ? ga.deadPlant : white;
            plant.AddComponent<PlantInteractable>();
            log.AppendLine("- added ONE plant 'Plant_Vine': move/scale it over your temple, then run Extras > Refresh Plant Sprites.");
        }

        // Nona leaves the temple (she lives in the Arena now)
        NonaBoss nona = Object.FindAnyObjectByType<NonaBoss>();
        if (nona != null)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(NonaPrefab) != null)
            {
                Object.DestroyImmediate(nona.gameObject);
                log.AppendLine("- removed Nona from this scene (her prefab is saved for the Arena)");
            }
            else log.AppendLine("! Nona NOT removed: run step 1 first so her prefab exists.");
        }

        CameraMovement cm = Object.FindAnyObjectByType<CameraMovement>();
        if (cm != null)
        {
            cm.useMapBounds = true;
            cm.AutoFillMapBounds();
            EditorUtility.SetDirty(cm);
            log.AppendLine("- camera map bounds auto-filled: " + cm.mapMin + " to " + cm.mapMax + " (check the cyan box in the Scene view)");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorUtility.DisplayDialog("Game Setup - step 2", log.ToString(), "OK");
    }

    // ------------------------------------------------------------------------------------------------ 3

    private static int TrailingNumber(string s)
    {
        Match m = Regex.Match(s, "(\\d+)$");
        return m.Success ? int.Parse(m.Value) : -1;
    }

    [MenuItem("Tools/Game Setup/3 - Create Dog Prefab (select your sliced dog sheet first)")]
    public static void CreateDogPrefab()
    {
        EnsureFolder(PrefabDir);
        Sprite white = GetWhiteSprite();
        List<Sprite> frames = new List<Sprite>();

        if (Selection.activeObject != null)
        {
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (!string.IsNullOrEmpty(path))
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o is Sprite) frames.Add((Sprite)o);
        }
        frames.Sort((a, b) =>
        {
            int na = TrailingNumber(a.name), nb = TrailingNumber(b.name);
            if (na != nb) return na.CompareTo(nb);
            return string.CompareOrdinal(a.name, b.name);
        });

        int enemyLayer = EnsureLayer("Enemy");

        GameObject dog = new GameObject("Dog");
        SpriteRenderer sr = dog.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 0;
        Rigidbody2D rb = dog.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        CircleCollider2D col = dog.AddComponent<CircleCollider2D>();
        DogEnemy de = dog.AddComponent<DogEnemy>();
        if (enemyLayer >= 0) dog.layer = enemyLayer;

        if (frames.Count > 0)
        {
            sr.sprite = frames[0];
            Bounds b = frames[0].bounds;
            col.radius = Mathf.Max(0.25f, Mathf.Min(b.size.x, b.size.y) * 0.35f);
            SerializedObject so = new SerializedObject(de);
            if (!FillDogLists(so, frames))
            {
                SerializedProperty fp = so.FindProperty("frames");
                fp.arraySize = frames.Count;
                for (int i = 0; i < frames.Count; i++) fp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            }
            so.ApplyModifiedProperties();
        }
        else
        {
            sr.sprite = white;
            sr.color = new Color(0.75f, 0.2f, 0.25f, 1f);
            dog.transform.localScale = new Vector3(1.2f, 0.8f, 1f);
            col.radius = 0.45f;
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(dog, DogPrefab);
        Object.DestroyImmediate(dog);

        // make sure the player's attacks can hit the Enemy layer
        string patched = "";
        if (enemyLayer >= 0)
        {
            patched = PatchPlayerEnemyLayer(enemyLayer);
        }

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Game Setup - step 3",
            "Dog prefab saved at " + DogPrefab + "\n" +
            (frames.Count > 0 ? "Used " + frames.Count + " sprites from your sheet as walk frames." :
                "No sliced sprite sheet was selected, so it uses a red placeholder block.\nSlice your sheet (Sprite Editor), select it in the Project window, and run this again after deleting Dog.prefab.") +
            "\n\n" + patched +
            "\nTip: open Dog.prefab and, in DogEnemy > Frames, delete any frames that aren't the walk animation. Adjust Circle Collider radius to fit.", "OK");
    }

    // Sheet layout (8 rows, top to bottom):
    //  1 attack left | 2 attack right | 3 walk up | 4 walk left | 5 attack up | 6 walk right | 7 walk down | 8 attack down
    // Row 7 is drawn neutral, neutral, right-leg, left-leg: it is re-ordered to neutral, right, neutral, left.
    private static bool FillDogLists(SerializedObject so, List<Sprite> sheet)
    {
        const int rows = 8;
        if (sheet.Count < rows || sheet.Count % rows != 0) return false;
        int cols = sheet.Count / rows;

        List<Sprite> sorted = new List<Sprite>(sheet);
        sorted.Sort((a, b) =>
        {
            float ay = Mathf.Round(a.rect.y), by = Mathf.Round(b.rect.y);
            if (ay != by) return by.CompareTo(ay);              // higher on the sheet first
            return a.rect.x.CompareTo(b.rect.x);
        });

        Sprite[][] row = new Sprite[rows][];
        for (int r = 0; r < rows; r++)
        {
            List<Sprite> chunk = sorted.GetRange(r * cols, cols);
            chunk.Sort((a, b) => a.rect.x.CompareTo(b.rect.x));
            row[r] = chunk.ToArray();
        }

        if (cols == 4)
        {
            Sprite[] d = row[6];
            row[6] = new Sprite[] { d[0], d[2], d[1], d[3] };
        }

        SetSprites(so, "attackLeft", row[0]);
        SetSprites(so, "attackRight", row[1]);
        SetSprites(so, "walkUp", row[2]);
        SetSprites(so, "walkLeft", row[3]);
        SetSprites(so, "attackUp", row[4]);
        SetSprites(so, "walkRight", row[5]);
        SetSprites(so, "walkDown", row[6]);
        SetSprites(so, "attackDown", row[7]);
        return true;
    }

    private static void SetSprites(SerializedObject so, string prop, Sprite[] list)
    {
        SerializedProperty p = so.FindProperty(prop);
        if (p == null) return;
        p.arraySize = list.Length;
        for (int i = 0; i < list.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
    }

    [MenuItem("Tools/Game Setup/Fill Dog Animations From Selected Sheet (select the sliced sheet)")]
    public static void FillDogAnimations()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(DogPrefab) == null)
        {
            EditorUtility.DisplayDialog("Game Setup", "There's no Dog.prefab yet. Run step 3 first.", "OK");
            return;
        }
        List<Sprite> sprites = new List<Sprite>();
        if (Selection.activeObject != null)
        {
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Sprite) sprites.Add((Sprite)o);
        }

        GameObject root = PrefabUtility.LoadPrefabContents(DogPrefab);
        DogEnemy de = root.GetComponent<DogEnemy>();
        bool ok = false;
        if (de != null && sprites.Count > 0)
        {
            SerializedObject so = new SerializedObject(de);
            ok = FillDogLists(so, sprites);
            so.ApplyModifiedProperties();
            if (ok)
            {
                SerializedProperty wd = so.FindProperty("walkDown");
                SpriteRenderer sr = root.GetComponent<SpriteRenderer>();
                if (sr != null && wd != null && wd.arraySize > 0) sr.sprite = (Sprite)wd.GetArrayElementAtIndex(0).objectReferenceValue;
            }
        }
        if (ok) PrefabUtility.SaveAsPrefabAsset(root, DogPrefab);
        PrefabUtility.UnloadPrefabContents(root);

        EditorUtility.DisplayDialog("Game Setup",
            ok ? "Dog.prefab updated: all 8 animation lists filled from your sheet.\n\nThe lists are on Dog Enemy in the prefab. You can still drag different sprites in by hand."
               : "Select your SLICED dog sheet in the Project window first. It needs a multiple of 8 sprites (8 rows).", "OK");
    }

    private static string PatchPlayerEnemyLayer(int enemyLayer)
    {
        string msg = "";
        // the prefab asset
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab) != null)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
            PlayerMovement pm = root.GetComponent<PlayerMovement>();
            if (pm != null)
            {
                SerializedObject so = new SerializedObject(pm);
                SerializedProperty p = so.FindProperty("enemyLayers");
                if (p != null)
                {
                    p.intValue |= (1 << enemyLayer);
                    so.ApplyModifiedProperties();
                    PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
                    msg = "Player 'Enemy Layers' now includes the Enemy layer.\n";
                }
            }
            PrefabUtility.UnloadPrefabContents(root);
        }
        // the player currently in the open scene
        PlayerMovement scenePm = Object.FindAnyObjectByType<PlayerMovement>();
        if (scenePm != null)
        {
            SerializedObject so2 = new SerializedObject(scenePm);
            SerializedProperty p2 = so2.FindProperty("enemyLayers");
            if (p2 != null && (p2.intValue & (1 << enemyLayer)) == 0)
            {
                p2.intValue |= (1 << enemyLayer);
                so2.ApplyModifiedProperties();
                msg = "Player 'Enemy Layers' now includes the Enemy layer.\n";
            }
        }
        return msg;
    }

    // ------------------------------------------------------------------------------------------------ 4

    [MenuItem("Tools/Game Setup/4 - Build Corridor, Arena and Town Scenes")]
    public static void BuildScenes()
    {
        if (!Prerequisites()) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(DogPrefab) == null)
        {
            EditorUtility.DisplayDialog("Game Setup", "Run step 3 (Create Dog Prefab) first.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(SceneDir);
        Sprite white = GetWhiteSprite();
        GameObject dogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DogPrefab);

        // ---------------------------------------------------------------- Corridor
        {
            Vector2 size = new Vector2(44f, 9f);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeRoom(size, new Color(0.28f, 0.22f, 0.2f, 1f), white);
            Spawn("default", new Vector3(-16f, 0f, 0f));
            Spawn("from_temple", new Vector3(-16f, 0f, 0f));
            Spawn("from_arena", new Vector3(16f, 0f, 0f));
            MakeDoor("Door_ToTemple", new Vector3(-21.2f, 0f, 0f), new Vector2(1.6f, 4f), SceneNames.Temple, "from_corridor", "", "", "BACK", white);
            MakeDoor("Door_ToArena", new Vector3(21.2f, 0f, 0f), new Vector2(1.6f, 4f), SceneNames.Arena, "from_corridor",
                Flags.CorridorCleared, "Something still lurks in here. Deal with it first.", "EXPLORE", white);
            Placeholders.MakeLabel(new GameObject("Sign_Temple").transform, "<< temple", new Vector3(-20f, 3.2f, 0f), 0.8f);
            Placeholders.MakeLabel(new GameObject("Sign_Arena").transform, "arena >>", new Vector3(20f, 3.2f, 0f), 0.8f);

            GameObject spawnerGO = new GameObject("EnemySpawner");
            EnemySpawner es = spawnerGO.AddComponent<EnemySpawner>();
            es.dogPrefab = dogPrefab;
            Transform[] pts = new Transform[4];
            Vector3[] spots = { new Vector3(-12f, 2f, 0f), new Vector3(-4f, -2f, 0f), new Vector3(4f, 2f, 0f), new Vector3(12f, -2f, 0f) };
            for (int i = 0; i < 4; i++)
            {
                GameObject sp = new GameObject("DogSpawn_" + (i + 1));
                sp.transform.SetParent(spawnerGO.transform, false);
                sp.transform.position = spots[i];
                pts[i] = sp.transform;
            }
            es.spawnPoints = pts;
            new GameObject("CorridorTutorial").AddComponent<CorridorTutorial>();

            Inst(PlayerPrefab, new Vector3(-16f, 0f, 0f));
            SetupCamera(size);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath(SceneNames.Corridor));
        }

        // ---------------------------------------------------------------- Arena
        {
            Vector2 size = new Vector2(34f, 24f);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeRoom(size, new Color(0.3f, 0.2f, 0.18f, 1f), white);
            Spawn("default", new Vector3(-14f, 0f, 0f));
            Spawn("from_corridor", new Vector3(-14f, 0f, 0f));
            Spawn("from_town", new Vector3(0f, 9f, 0f));
            MakeDoor("Door_ToCorridor", new Vector3(-16.2f, 0f, 0f), new Vector2(1.6f, 4f), SceneNames.Corridor, "from_arena", "", "", "BACK", white);
            MakeDoor("Door_ToTown", new Vector3(0f, 11.2f, 0f), new Vector2(4f, 1.6f), SceneNames.Town, "from_arena",
                Flags.NonaDefeated, "The way ahead is blocked by the Enkindled.", "EXPLORE", white);

            Inst(NonaPrefab, new Vector3(6f, 2f, 0f));
            new GameObject("ArenaDirector").AddComponent<ArenaDirector>();

            Inst(PlayerPrefab, new Vector3(-14f, 0f, 0f));
            SetupCamera(size);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath(SceneNames.Arena));
        }

        // ---------------------------------------------------------------- Town (dummy placeholders until you draw it)
        {
            Vector2 size = new Vector2(50f, 32f);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeRoom(size, new Color(0.34f, 0.27f, 0.2f, 1f), white);
            Spawn("default", new Vector3(0f, -13f, 0f));
            Spawn("from_arena", new Vector3(0f, -13f, 0f));
            MakeDoor("Door_ToArena", new Vector3(0f, -15.2f, 0f), new Vector2(4f, 1.6f), SceneNames.Arena, "from_town", "", "", "BACK", white);

            GameObject rowan = Placeholders.MakeActor("Rowan", new Vector3(-5f, 2f, 0f), new Vector2(1f, 1.6f), new Color(0.35f, 0.55f, 0.75f), "Rowan", white);
            rowan.AddComponent<NpcInteractable>().character = NpcInteractable.Npc.Rowan;

            GameObject sibs = new GameObject("Siblings");
            sibs.transform.position = new Vector3(9f, 4f, 0f);
            Placeholders.MakeActor("Ascleria", new Vector3(8.3f, 4f, 0f), new Vector2(1f, 1.6f), new Color(0.8f, 0.5f, 0.6f), "Ascleria", white, sibs.transform);
            Placeholders.MakeActor("Altus", new Vector3(9.7f, 4f, 0f), new Vector2(1f, 1.6f), new Color(0.6f, 0.7f, 0.5f), "Altus", white, sibs.transform);
            NpcInteractable sibNpc = sibs.AddComponent<NpcInteractable>();
            sibNpc.character = NpcInteractable.Npc.AscleriaAndAltus;

            AddTownProp("Notice Board", new Vector3(-12f, 7f, 0f), new Color(0.5f, 0.38f, 0.22f), new Vector2(2f, 1.4f), white,
                "A notice board. (Placeholder - replace with your own art and lore.)",
                "The papers are too weathered to read.");
            AddTownProp("Old Well", new Vector3(3f, 9f, 0f), new Color(0.45f, 0.45f, 0.5f), new Vector2(1.6f, 1.6f), white,
                "A well. (Placeholder - replace with your own art and lore.)",
                "The water far below is dark and still.");
            AddTownProp("Empty House", new Vector3(14f, -4f, 0f), new Color(0.4f, 0.3f, 0.3f), new Vector2(4f, 3f), white,
                "A house. (Placeholder - replace with your own art and lore.)",
                "Nobody has lived here for a long time.");

            new GameObject("TownDirector").AddComponent<TownDirector>();

            Inst(PlayerPrefab, new Vector3(0f, -13f, 0f));
            SetupCamera(size);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath(SceneNames.Town));
        }

        RegisterScenes(false);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Game Setup - step 4",
            "Built and saved Corridor, Arena and Town in " + SceneDir + " and added them to Build Settings.\n\n" +
            "Reopen your 'main' scene to continue. Everything in those rooms is placeholder blocks - swap in your art whenever you like, " +
            "just keep the doors, spawn points and Room walls (or re-draw them).", "OK");
    }

    private static void AddTownProp(string name, Vector3 pos, Color color, Vector2 size, Sprite white, params string[] lines)
    {
        GameObject prop = Placeholders.MakeActor(name, pos, size, color, name, white);
        LoreInteractable li = prop.AddComponent<LoreInteractable>();
        li.useCustomLines = true;
        li.customLines = lines;
    }

    // ------------------------------------------------------------------------------------------------ 5

    [MenuItem("Tools/Game Setup/5 - Register Scenes in Build Settings")]
    public static void RegisterScenesMenu() { RegisterScenes(true); }

    private static void RegisterScenes(bool showDialog)
    {
        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        string[] want = { SceneNames.Temple, SceneNames.Corridor, SceneNames.Arena, SceneNames.Town };
        System.Text.StringBuilder log = new System.Text.StringBuilder();

        foreach (string n in want)
        {
            bool found = false;
            foreach (EditorBuildSettingsScene s in list)
                if (Path.GetFileNameWithoutExtension(s.path) == n) { found = true; s.enabled = true; }
            if (found) continue;

            string[] guids = AssetDatabase.FindAssets(n + " t:Scene");
            string path = null;
            foreach (string g in guids)
            {
                string pth = AssetDatabase.GUIDToAssetPath(g);
                if (Path.GetFileNameWithoutExtension(pth) == n) { path = pth; break; }
            }
            if (path != null) { list.Add(new EditorBuildSettingsScene(path, true)); log.AppendLine("- added " + n); }
            else log.AppendLine("! scene '" + n + "' not found in the project");
        }

        bool cutsceneFirst = list.Count > 0;
        EditorBuildSettings.scenes = list.ToArray();
        if (showDialog)
            EditorUtility.DisplayDialog("Game Setup - step 5",
                (log.Length > 0 ? log.ToString() : "All four scenes were already in Build Settings.\n") +
                (cutsceneFirst ? "\nMake sure your intro cutscene scene is FIRST (index 0) in File > Build Profiles > Scene List." : ""), "OK");
    }

    // ------------------------------------------------------------------------------------------------ extras

    [MenuItem("Tools/Game Setup/Extras/Refresh Plant Sprites In Open Scene")]
    public static void RefreshPlantSprites()
    {
        GameAssets ga = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Resources/GameAssets.asset");
        if (ga == null || ga.deadPlant == null)
        {
            EditorUtility.DisplayDialog("Game Setup", "Drag your Dead Plant sprite into Assets/Resources/GameAssets first.", "OK");
            return;
        }
        int n = 0;
        foreach (PlantInteractable pl in Object.FindObjectsByType<PlantInteractable>())
        {
            if (pl.transform.Find("Vine_Dead") != null) continue;   // uses separate alive/dead objects
            SpriteRenderer sr = pl.GetComponent<SpriteRenderer>();
            if (sr == null) sr = Undo.AddComponent<SpriteRenderer>(pl.gameObject);
            Undo.RecordObject(sr, "Plant sprite");
            sr.sprite = ga.deadPlant;
            sr.color = Color.white;
            EditorUtility.SetDirty(sr);
            n++;
        }
        if (n > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Refreshed " + n + " plant sprite(s).");
    }

    [MenuItem("Tools/Game Setup/Extras/Set Up Vine With Separate Alive + Dead Objects (select the vine)")]
    public static void SetUpVineChildren()
    {
        GameObject sel = Selection.activeGameObject;
        if (sel == null) { EditorUtility.DisplayDialog("Game Setup", "Select your vine object in the Hierarchy first.", "OK"); return; }
        GameAssets ga = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Resources/GameAssets.asset");
        if (ga == null || ga.deadPlant == null || ga.alivePlant == null)
        {
            EditorUtility.DisplayDialog("Game Setup", "Fill in BOTH Alive Plant and Dead Plant on Assets/Resources/GameAssets first.", "OK");
            return;
        }

        PlantInteractable pl = sel.GetComponent<PlantInteractable>();
        if (pl == null) pl = Undo.AddComponent<PlantInteractable>(sel);

        int order = 0;
        SpriteRenderer own = sel.GetComponent<SpriteRenderer>();
        if (own != null) { order = own.sortingOrder; Undo.DestroyObjectImmediate(own); }

        // clear out any old children from a previous run
        Transform oldA = sel.transform.Find("Vine_Alive");
        Transform oldD = sel.transform.Find("Vine_Dead");
        if (oldA != null) Undo.DestroyObjectImmediate(oldA.gameObject);
        if (oldD != null) Undo.DestroyObjectImmediate(oldD.gameObject);

        GameObject dead = new GameObject("Vine_Dead");
        GameObject alive = new GameObject("Vine_Alive");
        foreach (GameObject g in new[] { dead, alive })
        {
            Undo.RegisterCreatedObjectUndo(g, "Vine visuals");
            g.transform.SetParent(sel.transform, false);
            g.transform.localPosition = Vector3.zero;
            g.transform.localScale = Vector3.one;
        }
        SpriteRenderer sd = dead.AddComponent<SpriteRenderer>();
        sd.sprite = ga.deadPlant;
        sd.sortingOrder = order;
        SpriteRenderer sa = alive.AddComponent<SpriteRenderer>();
        sa.sprite = ga.alivePlant;
        sa.sortingOrder = order;

        SerializedObject so = new SerializedObject(pl);
        so.FindProperty("aliveVisual").objectReferenceValue = alive;
        so.FindProperty("deadVisual").objectReferenceValue = dead;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = alive;
        EditorUtility.DisplayDialog("Game Setup",
            "Done. '" + sel.name + "' now has two children:\n  Vine_Dead  and  Vine_Alive\n\n" +
            "Size and place EACH one yourself (Scale / Position in the Inspector, or the Scale tool in the Scene view).\n" +
            "Tip: untick the little checkbox next to one child's name to hide it while you line up the other.\n" +
            "In the game, only the right one is shown. Leave the checkboxes however you like, the script handles it.", "OK");
    }

    // ---- room art ----------------------------------------------------------------------------

    [MenuItem("Tools/Game Setup/Extras/Use Selected Image As Room Art (select the image in Project)")]
    public static void UseAsRoomArt()
    {
        Sprite sprite = Selection.activeObject as Sprite;
        if (sprite == null && Selection.activeObject is Texture2D)
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(Selection.activeObject));
        if (sprite == null)
        {
            EditorUtility.DisplayDialog("Game Setup",
                "Click your room picture in the Project window first (its Texture Type must be 'Sprite (2D and UI)').", "OK");
            return;
        }

        GameObject art = GameObject.Find("RoomArt");
        if (art == null)
        {
            art = new GameObject("RoomArt");
            Undo.RegisterCreatedObjectUndo(art, "Room art");
        }
        SpriteRenderer sr = art.GetComponent<SpriteRenderer>();
        if (sr == null) sr = art.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -10;
        sr.color = Color.white;
        art.transform.position = Vector3.zero;

        // hide the plain placeholder floor
        GameObject floor = GameObject.Find("Floor");
        if (floor != null)
        {
            SpriteRenderer fsr = floor.GetComponent<SpriteRenderer>();
            if (fsr != null) fsr.enabled = false;
        }

        Selection.activeGameObject = art;
        FitRoomToArt();
        EditorUtility.DisplayDialog("Game Setup",
            "Room art placed at 0,0 (Order in Layer -10).\n\n" +
            "1. If it looks too big or small next to the player, change RoomArt's Scale.\n" +
            "2. Then run: Tools > Game Setup > Extras > Fit Walls + Camera To Room Art.\n" +
            "3. Move the doors (Door_...), the SpawnPoint_... objects and DogSpawn_... objects to where they belong on your art.\n" +
            "   (Spawn points should be a few steps INSIDE from the door, or an attack will carry you through the door.)", "OK");
    }

    [MenuItem("Tools/Game Setup/Extras/Fit Walls + Camera To Room Art")]
    public static void FitRoomToArt()
    {
        GameObject art = GameObject.Find("RoomArt");
        SpriteRenderer sr = art != null ? art.GetComponent<SpriteRenderer>() : null;
        if (sr == null || sr.sprite == null)
        {
            EditorUtility.DisplayDialog("Game Setup", "There's no 'RoomArt' object yet. Run 'Use Selected Image As Room Art' first.", "OK");
            return;
        }

        FitRoomToBounds(sr.bounds);
    }

    // Moves the 4 walls and the camera limits to a rectangle.
    public static void FitRoomToBounds(Bounds b)
    {
        float t = 3f;
        SetWall("Wall_Top", new Vector3(b.center.x, b.max.y + t * 0.5f, 0f), new Vector2(b.size.x + t * 2f, t));
        SetWall("Wall_Bottom", new Vector3(b.center.x, b.min.y - t * 0.5f, 0f), new Vector2(b.size.x + t * 2f, t));
        SetWall("Wall_Left", new Vector3(b.min.x - t * 0.5f, b.center.y, 0f), new Vector2(t, b.size.y));
        SetWall("Wall_Right", new Vector3(b.max.x + t * 0.5f, b.center.y, 0f), new Vector2(t, b.size.y));

        CameraMovement cm = Object.FindAnyObjectByType<CameraMovement>();
        if (cm != null)
        {
            Undo.RecordObject(cm, "Camera bounds");
            cm.useMapBounds = true;
            cm.mapMin = b.min;
            cm.mapMax = b.max;
            EditorUtility.SetDirty(cm);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Walls and camera fitted to the room art: " + b.min + " to " + b.max);
    }

    private static void SetWall(string name, Vector3 pos, Vector2 size)
    {
        GameObject w = GameObject.Find(name);
        if (w == null) return;
        Undo.RecordObject(w.transform, "Wall");
        w.transform.position = pos;
        w.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    private static void MakeNpc(NpcInteractable.Npc who)
    {
        if (Selection.gameObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("Game Setup", "Select the NPC's object in the Hierarchy first.", "OK");
            return;
        }
        foreach (GameObject go in Selection.gameObjects)
        {
            NpcInteractable n = go.GetComponent<NpcInteractable>();
            if (n == null) n = Undo.AddComponent<NpcInteractable>(go);
            n.character = who;
            n.promptLabel = "Talk";
            n.interactRange = 2.5f;
            EditorUtility.SetDirty(n);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("Tools/Game Setup/Extras/Town/Make Selected = Rowan (talk)")]
    public static void MakeRowan() { MakeNpc(NpcInteractable.Npc.Rowan); }

    [MenuItem("Tools/Game Setup/Extras/Town/Make Selected = Ascleria + Altus (talk)")]
    public static void MakeSiblings() { MakeNpc(NpcInteractable.Npc.AscleriaAndAltus); }

    [MenuItem("Tools/Game Setup/Extras/Town/Make Selected a Lore Object with Custom Lines")]
    public static void MakeCustomLore()
    {
        foreach (GameObject go in Selection.gameObjects)
        {
            LoreInteractable li = go.GetComponent<LoreInteractable>();
            if (li == null) li = Undo.AddComponent<LoreInteractable>(go);
            li.useCustomLines = true;
            if (li.customLines == null || li.customLines.Length == 0) li.customLines = new[] { "Type what Knowledge says here." };
            EditorUtility.SetDirty(li);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("Tools/Game Setup/Extras/Hide All Door Boxes In Open Scene")]
    public static void HideDoorBoxes()
    {
        int n = 0;
        foreach (SceneDoor d in Object.FindObjectsByType<SceneDoor>())
        {
            SpriteRenderer sr = d.GetComponent<SpriteRenderer>();
            if (sr == null || !sr.enabled) continue;
            Undo.RecordObject(sr, "Hide door");
            sr.enabled = false;
            n++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Hid " + n + " door box(es).");
    }

    // Scales the positions of everything in the room (doors, spawn points, people, props) toward the centre, then
    // fits the walls and camera to the smaller room. Sizes of your art are NOT changed.
    private static void ShrinkRoom(float f)
    {
        CameraMovement cm = Object.FindAnyObjectByType<CameraMovement>();
        if (cm == null) { EditorUtility.DisplayDialog("Game Setup", "No camera with CameraMovement in this scene.", "OK"); return; }

        Vector2 c = (cm.mapMin + cm.mapMax) * 0.5f;
        Vector2 half = (cm.mapMax - cm.mapMin) * 0.5f * f;

        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == "Room" || root.name == "GroundTiles" || root.name == "RoomArt") continue;
            if (root.GetComponentInChildren<PlayerMovement>() != null || root.GetComponent<CameraMovement>() != null) continue;
            if (root.GetComponent<Canvas>() != null) continue;
            Undo.RecordObject(root.transform, "Shrink room");
            Vector3 p = root.transform.position;
            root.transform.position = new Vector3(c.x + (p.x - c.x) * f, c.y + (p.y - c.y) * f, p.z);
        }

        GameObject floor = GameObject.Find("Floor");
        if (floor != null)
        {
            Undo.RecordObject(floor.transform, "Shrink floor");
            floor.transform.localScale = new Vector3(floor.transform.localScale.x * f, floor.transform.localScale.y * f, 1f);
        }

        FitRoomToBounds(new Bounds(new Vector3(c.x, c.y, 0f), new Vector3(half.x * 2f, half.y * 2f, 0f)));
        EditorUtility.DisplayDialog("Game Setup",
            "Room shrunk to " + Mathf.RoundToInt(f * 100f) + "% of its size.\n\nDoors, spawn points, people and props moved closer together. " +
            "Their pictures keep their size. If you used the Tile Filler, run it again for the new area.", "OK");
    }

    [MenuItem("Tools/Game Setup/Extras/Town/Shrink Room To 50%")]
    public static void ShrinkHalf() { ShrinkRoom(0.5f); }

    [MenuItem("Tools/Game Setup/Extras/Town/Shrink Room To 70%")]
    public static void ShrinkSeventy() { ShrinkRoom(0.7f); }

    [MenuItem("Tools/Game Setup/Extras/Make Selected a Plant")]
    public static void MakeSelectedPlant()
    {
        foreach (GameObject go in Selection.gameObjects)
        {
            if (go.GetComponent<SpriteRenderer>() == null) Undo.AddComponent<SpriteRenderer>(go);
            if (go.GetComponent<PlantInteractable>() == null) Undo.AddComponent<PlantInteractable>(go);
        }
    }

    private static void AddLore(LoreEntry e)
    {
        foreach (GameObject go in Selection.gameObjects)
        {
            LoreInteractable li = go.GetComponent<LoreInteractable>();
            if (li == null) li = Undo.AddComponent<LoreInteractable>(go);
            li.useCustomLines = false;
            li.entry = e;
            EditorUtility.SetDirty(li);
        }
    }

    [MenuItem("Tools/Game Setup/Extras/Make Selected a Lore Object/Painting (Regrowth)")] public static void L1() { AddLore(LoreEntry.PaintingRegrowth); }
    [MenuItem("Tools/Game Setup/Extras/Make Selected a Lore Object/Painting (Death)")] public static void L2() { AddLore(LoreEntry.PaintingDeath); }
    [MenuItem("Tools/Game Setup/Extras/Make Selected a Lore Object/Books (Medicine)")] public static void L3() { AddLore(LoreEntry.BooksMedicine); }
    [MenuItem("Tools/Game Setup/Extras/Make Selected a Lore Object/Books (Funerary Rites)")] public static void L4() { AddLore(LoreEntry.BooksFuneraryRites); }
    [MenuItem("Tools/Game Setup/Extras/Make Selected a Lore Object/Old Letter")] public static void L5() { AddLore(LoreEntry.OldLetter); }

    [MenuItem("Tools/Game Setup/Extras/Auto-Fill Camera Map Bounds")]
    public static void AutoFillCamera()
    {
        CameraMovement cm = Object.FindAnyObjectByType<CameraMovement>();
        if (cm == null) return;
        Undo.RecordObject(cm, "Auto-fill map bounds");
        cm.AutoFillMapBounds();
        EditorUtility.SetDirty(cm);
    }
}