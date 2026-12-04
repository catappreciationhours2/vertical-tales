using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// EDITOR TOOL - must live in a folder called "Editor" inside Assets.
// Menu: Tools > Game Setup > Tile Filler
// Covers a whole room with your ground tiles (picked at random so it doesn't look repeated).
public class TileFillerWindow : EditorWindow
{
    private readonly List<Sprite> tiles = new List<Sprite>();
    private float tileWidth = 0f;           // world units; 0 = the picture's own size
    private Vector2 areaMin = new Vector2(-17f, -12f);
    private Vector2 areaMax = new Vector2(17f, 12f);
    private float extra = 2f;               // tiles reach this far past the area so no edge shows
    private bool randomFlip = true;
    private int sortingOrder = -10;
    private bool moveWalls = true;
    private Vector2 scroll;

    [MenuItem("Tools/Game Setup/Tile Filler (cover a room with ground tiles)")]
    public static void Open()
    {
        TileFillerWindow w = GetWindow<TileFillerWindow>("Tile Filler");
        w.minSize = new Vector2(420f, 460f);
        w.UseSelection();
        w.UseCameraBounds();
    }

    private void UseSelection()
    {
        List<Sprite> found = new List<Sprite>();
        foreach (Object o in Selection.objects)
        {
            Sprite s = o as Sprite;
            if (s == null && o is Texture2D) s = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(o));
            if (s != null && !found.Contains(s)) found.Add(s);
        }
        if (found.Count > 0) { tiles.Clear(); tiles.AddRange(found); }
    }

    private void UseCameraBounds()
    {
        CameraMovement cm = Object.FindAnyObjectByType<CameraMovement>();
        if (cm != null) { areaMin = cm.mapMin; areaMax = cm.mapMax; }
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "1. Click your tile pictures in the Project window (Ctrl/Cmd-click to pick several), then press 'Use selected pictures'.\n" +
            "2. Check the area and tile size, then press Fill.", MessageType.None);

        if (GUILayout.Button("Use selected pictures (" + tiles.Count + " now)")) UseSelection();
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Height(70));
        for (int i = 0; i < tiles.Count; i++)
            tiles[i] = (Sprite)EditorGUILayout.ObjectField(tiles[i], typeof(Sprite), false);
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Area to cover (world units)", EditorStyles.boldLabel);
        areaMin = EditorGUILayout.Vector2Field("Bottom-left (min)", areaMin);
        areaMax = EditorGUILayout.Vector2Field("Top-right (max)", areaMax);
        if (GUILayout.Button("Take the area from this scene's camera limits")) UseCameraBounds();
        extra = EditorGUILayout.FloatField(new GUIContent("Overshoot", "Tiles go this far past the area."), extra);

        EditorGUILayout.Space(4);
        tileWidth = EditorGUILayout.FloatField(new GUIContent("Tile width (world units)", "0 = use each picture's own size. Smaller = more tiles, finer grass."), tileWidth);
        randomFlip = EditorGUILayout.Toggle(new GUIContent("Random mirror", "Mirrors some tiles so the pattern repeats less."), randomFlip);
        sortingOrder = EditorGUILayout.IntField(new GUIContent("Order in Layer", "Keep it below the player (the player is usually 0)."), sortingOrder);
        moveWalls = EditorGUILayout.Toggle(new GUIContent("Also move walls + camera to the area", "Use this if you made the area bigger or smaller than the room."), moveWalls);

        EditorGUILayout.Space(6);
        GUI.enabled = tiles.Count > 0;
        if (GUILayout.Button("Fill", GUILayout.Height(30))) Fill();
        GUI.enabled = true;
        if (GUILayout.Button("Remove the tiles I made")) Clear();

        EditorGUILayout.HelpBox("If you make the area bigger, move the doors and spawn points to the new edges afterwards.", MessageType.Info);
    }

    private static void Clear()
    {
        GameObject old = GameObject.Find("GroundTiles");
        if (old != null) Undo.DestroyObjectImmediate(old);
    }

    private void Fill()
    {
        List<Sprite> valid = new List<Sprite>();
        foreach (Sprite s in tiles) if (s != null) valid.Add(s);
        if (valid.Count == 0) return;

        Clear();

        // hide the plain placeholder floor
        GameObject floor = GameObject.Find("Floor");
        if (floor != null)
        {
            SpriteRenderer fsr = floor.GetComponent<SpriteRenderer>();
            if (fsr != null) fsr.enabled = false;
        }

        GameObject root = new GameObject("GroundTiles");
        Undo.RegisterCreatedObjectUndo(root, "Fill tiles");

        Vector2 min = areaMin - Vector2.one * extra;
        Vector2 max = areaMax + Vector2.one * extra;

        int count = 0;
        // one tile size for the whole room so the grid lines up
        Vector2 first = valid[0].bounds.size;
        float w = tileWidth > 0f ? tileWidth : first.x;
        float h = tileWidth > 0f ? tileWidth * (first.y / first.x) : first.y;
        if (w < 0.1f || h < 0.1f) { Debug.LogError("Tile Filler: tile size is too small."); return; }

        for (float y = min.y; y < max.y; y += h)
        {
            for (float x = min.x; x < max.x; x += w)
            {
                Sprite s = valid[Random.Range(0, valid.Count)];
                GameObject t = new GameObject("Tile");
                t.transform.SetParent(root.transform, false);
                t.transform.position = new Vector3(x + w * 0.5f, y + h * 0.5f, 0f);

                Vector2 size = s.bounds.size;
                t.transform.localScale = new Vector3(w / size.x * 1.002f, h / size.y * 1.002f, 1f);   // tiny overlap hides seams

                SpriteRenderer sr = t.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                sr.sortingOrder = sortingOrder;
                if (randomFlip)
                {
                    sr.flipX = Random.value > 0.5f;
                    sr.flipY = Random.value > 0.5f;
                }
                count++;
            }
        }

        if (moveWalls)
        {
            Vector2 c = (areaMin + areaMax) * 0.5f;
            GameSetupTools.FitRoomToBounds(new Bounds(new Vector3(c.x, c.y, 0f), new Vector3(areaMax.x - areaMin.x, areaMax.y - areaMin.y, 0f)));
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Tile Filler: placed " + count + " tiles.");
    }
}