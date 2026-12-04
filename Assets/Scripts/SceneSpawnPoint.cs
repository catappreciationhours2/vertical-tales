using UnityEngine;

// A spot where the player appears when entering a room.
//   id = "" or "default"  -> where you start when nothing else is specified
//   id = "from_corridor"  -> where you appear when you came in through a door that targets "from_corridor"
// Put these in each scene (the setup tool creates them for you).
public class SceneSpawnPoint : MonoBehaviour
{
    [Tooltip("Doors name this id as their 'Target Spawn Id'. Leave as 'default' for the normal start position.")]
    public string spawnId = "default";

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.5f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, 0.45f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.down * 0.7f);
    }

    // Called by PlayerMovement at start-up.
    public static void PlacePlayer(Transform player, Rigidbody2D body)
    {
        SceneSpawnPoint[] all = FindObjectsByType<SceneSpawnPoint>();
        if (all.Length == 0) return;

        string wanted = string.IsNullOrEmpty(GameState.SpawnId) ? "default" : GameState.SpawnId;

        SceneSpawnPoint pick = null;
        for (int i = 0; i < all.Length; i++)
            if (all[i].spawnId == wanted) { pick = all[i]; break; }

        // nothing matched: fall back to "default", and if there is none either, leave the player where the scene put them
        if (pick == null)
            for (int i = 0; i < all.Length; i++)
                if (all[i].spawnId == "default") { pick = all[i]; break; }
        if (pick == null) return;

        player.position = pick.transform.position;
        if (body != null)
        {
            body.position = pick.transform.position;
            body.linearVelocity = Vector2.zero;
        }
    }
}
