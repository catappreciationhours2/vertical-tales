using UnityEngine;

// Follows the player. Replaces your existing CameraMovement.cs (Target / Smoothing keep working).
//
// MAP BOUNDS: set Map Min / Map Max to the corners of your map (world units). The camera lets you walk all the way
// to the map edge, and the screen-border art covers the area OUTSIDE the map instead of hiding part of it.
// Border Inset X / Y = how much of the screen (per side, as a fraction) your border art covers. Tune until the map edge
// touches the inside edge of your border. Right-click the component header > "Auto-Fill Map Bounds From Scene" to guess the corners.
public class CameraMovement : MonoBehaviour
{
    public Transform target;
    [Tooltip("0-1. How quickly the camera catches up. Higher = snappier. 0 = no smoothing at all.")]
    public float smoothing = 0.1f;

    [Header("Map bounds")]
    public bool useMapBounds = true;
    public Vector2 mapMin = new Vector2(-20f, -20f);
    public Vector2 mapMax = new Vector2(20f, 20f);
    [Tooltip("Fraction of the screen WIDTH covered by the border art on each side (0.05 = 5%).")]
    [Range(0f, 0.3f)] public float borderInsetX = 0.05f;
    [Tooltip("Fraction of the screen HEIGHT covered by the border art on top / bottom.")]
    [Range(0f, 0.3f)] public float borderInsetY = 0.07f;

    [Header("Keep the player inside the map")]
    [Tooltip("The player can't walk past Map Min / Map Max. Turn off if a door sits outside the map box.")]
    public bool keepPlayerInside = true;
    [Tooltip("How far inside the map edge the player's centre must stay.")]
    public float playerMargin = 0.4f;

    [Header("Old clamp (only used if 'Use Map Bounds' is off)")]
    public Vector2 maxPos;
    public Vector2 minPos;

    private Camera cam;
    private Vector3 smoothedPos;
    private bool snapped;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
    }

    void LateUpdate()
    {
        if (target == null)
        {
            PlayerMovement pm = PlayerMovement.Instance;
            if (pm != null) target = pm.transform;
            if (target == null) return;
        }

        if (useMapBounds && keepPlayerInside && !GameState.Transitioning) KeepInside(target);

        Vector3 desired = new Vector3(target.position.x, target.position.y, transform.position.z);
        desired = useMapBounds ? ClampToMap(desired) : ClampOld(desired);

        if (!snapped || smoothing <= 0f)
        {
            smoothedPos = desired;      // first frame in a room: start exactly on the player
            snapped = true;
        }
        else
        {
            smoothedPos = Vector3.Lerp(smoothedPos, desired, smoothing);
        }

        Vector2 shake = HitFeedback.ShakeOffset;
        transform.position = smoothedPos + new Vector3(shake.x, shake.y, 0f);
    }

    private void KeepInside(Transform t)
    {
        Vector2 pos = t.position;
        Vector2 clamped = new Vector2(
            Mathf.Clamp(pos.x, mapMin.x + playerMargin, mapMax.x - playerMargin),
            Mathf.Clamp(pos.y, mapMin.y + playerMargin, mapMax.y - playerMargin));
        if ((clamped - pos).sqrMagnitude < 0.00001f) return;

        Rigidbody2D rb = t.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = clamped;
            Vector2 v = rb.linearVelocity;
            if (clamped.x != pos.x) v.x = 0f;
            if (clamped.y != pos.y) v.y = 0f;
            rb.linearVelocity = v;
        }
        t.position = new Vector3(clamped.x, clamped.y, t.position.z);
    }

    private Vector3 ClampOld(Vector3 p)
    {
        p.x = Mathf.Clamp(p.x, minPos.x, maxPos.x);
        p.y = Mathf.Clamp(p.y, minPos.y, maxPos.y);
        return p;
    }

    private Vector3 ClampToMap(Vector3 p)
    {
        if (cam == null || !cam.orthographic) return p;

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        float insetW = halfW * 2f * borderInsetX;
        float insetH = halfH * 2f * borderInsetY;

        // The camera may go past the map edge by exactly the thickness of the border, so the map edge ends
        // up right at the inside edge of the border.
        float minX = mapMin.x + halfW - insetW;
        float maxX = mapMax.x - halfW + insetW;
        float minY = mapMin.y + halfH - insetH;
        float maxY = mapMax.y - halfH + insetH;

        p.x = minX > maxX ? (mapMin.x + mapMax.x) * 0.5f : Mathf.Clamp(p.x, minX, maxX);
        p.y = minY > maxY ? (mapMin.y + mapMax.y) * 0.5f : Mathf.Clamp(p.y, minY, maxY);
        return p;
    }

    // Right-click this component's header in the Inspector to run it.
    [ContextMenu("Auto-Fill Map Bounds From Scene")]
    public void AutoFillMapBounds()
    {
        bool any = false;
        Bounds b = new Bounds();
        Renderer[] all = FindObjectsByType<Renderer>();
        foreach (Renderer r in all)
        {
            if (r.GetComponentInParent<PlayerMovement>() != null) continue;
            if (r.GetComponentInParent<WorldHealthBar>() != null) continue;
            if (r.GetComponentInParent<PlantInteractable>() != null) continue;   // the vine isn't the map
            if (r.GetComponentInParent<SceneDoor>() != null) continue;
            SpriteRenderer spr = r as SpriteRenderer;
            if (spr != null && (spr.sprite == null || spr.color.a < 0.05f)) continue;

            bool big = r.bounds.size.x >= 6f && r.bounds.size.y >= 6f;
            bool isTilemap = r.GetType().Name == "TilemapRenderer";
            if (!isTilemap && !big) continue;

            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }

        if (!any)
        {
            Debug.LogWarning("CameraMovement: couldn't find any tilemap or large sprite. Set Map Min / Map Max by hand.");
            return;
        }

        mapMin = b.min;
        mapMax = b.max;
        Debug.Log("CameraMovement: map bounds set to " + mapMin + " -> " + mapMax + ". Adjust by hand if the edges look wrong.");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 c = new Vector3((mapMin.x + mapMax.x) * 0.5f, (mapMin.y + mapMax.y) * 0.5f, 0f);
        Vector3 s = new Vector3(mapMax.x - mapMin.x, mapMax.y - mapMin.y, 0f);
        Gizmos.DrawWireCube(c, s);
    }
}
