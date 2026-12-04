using UnityEngine;

// A doorway between rooms. Walk into it and the screen fades to black, the next scene loads and fades back in.
// Works both ways: put one in each room (e.g. Corridor has a door to the Temple AND a door to the Arena).
//   Required Flag: the door stays shut until this progress flag is set (leave empty = always open).
//   While the door is usable and you are close, an "EXPLORE" arrow bounces at the bottom of the screen and
//   sinks off the bottom edge as you reach the door.
[RequireComponent(typeof(BoxCollider2D))]
public class SceneDoor : MonoBehaviour
{
    public string targetScene = "Corridor";
    [Tooltip("Which Scene Spawn Point (by id) in the target scene the player appears at.")]
    public string targetSpawnId = "default";

    [Header("Locking")]
    [Tooltip("Door is locked until this flag is set (see Flags.cs). Empty = never locked.")]
    public string requiredFlag = "";
    public string lockedMessage = "The way is blocked.";

    [Header("Indicator")]
    public bool showPrompt = true;
    public string promptText = "EXPLORE";
    public float promptDistance = 8f;
    public float sinkDistance = 1.5f;

    private float nextLockedMessage;

    public bool IsUnlocked
    {
        get { return string.IsNullOrEmpty(requiredFlag) || GameState.Has(requiredFlag); }
    }

    private void Reset()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(4f, 1.5f);
    }

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnDisable()
    {
        GameUI.ClearExitPrompt(this);
    }

    private void Update()
    {
        PlayerMovement pm = PlayerMovement.Instance;
        if (!showPrompt || pm == null || !IsUnlocked)
        {
            GameUI.ClearExitPrompt(this);
            return;
        }

        float d = Vector2.Distance(pm.transform.position, transform.position);
        if (d > promptDistance)
        {
            GameUI.ClearExitPrompt(this);
            return;
        }

        float strength = Mathf.Clamp01((promptDistance - d) / 2.5f);
        float slide = 1f - Mathf.Clamp01((d - sinkDistance) / 3f);
        GameUI.SetExitPrompt(this, promptText, strength, slide);
    }

    private void OnTriggerEnter2D(Collider2D other) { TryUse(other); }
    private void OnTriggerStay2D(Collider2D other) { TryUse(other); }

    private void TryUse(Collider2D other)
    {
        if (GameState.Transitioning) return;
        if (other.GetComponentInParent<PlayerMovement>() == null) return;

        if (!IsUnlocked)
        {
            if (Time.time >= nextLockedMessage)
            {
                nextLockedMessage = Time.time + 3f;
                GameUI.Notify(lockedMessage);
            }
            return;
        }

        GameUI.ClearExitPrompt(this);
        GameUI.GoToScene(targetScene, targetSpawnId);
    }

    private void OnDrawGizmos()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col == null) return;
        Gizmos.color = IsUnlockedInEditor() ? new Color(0.3f, 0.8f, 1f, 0.9f) : new Color(1f, 0.4f, 0.3f, 0.9f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(col.offset, col.size);
    }

    private bool IsUnlockedInEditor()
    {
        return string.IsNullOrEmpty(requiredFlag) || (Application.isPlaying && GameState.Has(requiredFlag));
    }
}
