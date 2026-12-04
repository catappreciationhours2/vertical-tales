using System.Collections;
using UnityEngine;

// Runs the Nona fight room (put ONE in the Arena scene).
//   - Nona is already in the arena (NonaBoss). If she was beaten before, she is removed and never comes back.
//   - When she falls: a short pause, Rowan walks in and the first Rowan conversation plays, then he leads you to town.
//   - The door to the Town is locked until Nona is defeated (the door itself checks the NonaDefeated flag).
public class ArenaDirector : MonoBehaviour
{
    [SerializeField] private NonaBoss nona;
    [Tooltip("The door to the town (Rowan walks toward it). Found automatically if empty.")]
    [SerializeField] private SceneDoor townDoor;

    private IEnumerator Start()
    {
        if (nona == null) nona = FindAnyObjectByType<NonaBoss>();
        if (townDoor == null)
        {
            foreach (SceneDoor d in FindObjectsByType<SceneDoor>())
                if (d.targetScene == SceneNames.Town) townDoor = d;
        }

        if (GameState.Has(Flags.NonaDefeated))
        {
            if (nona != null) Destroy(nona.gameObject);
            yield break;
        }

        if (nona != null) nona.onDefeated.AddListener(OnNonaDefeated);

        yield return new WaitForSeconds(1.8f);
        GameUI.Hint("Nona the Enkindled. When she flashes RED she is about to swing: dash out of the way, then hit her while she recovers.");
        yield return new WaitForSeconds(7f);
        GameUI.ClearHint();
    }

    private Vector3 defeatPos;

    private void OnNonaDefeated()
    {
        defeatPos = nona != null ? nona.transform.position : Vector3.zero;
        GameUI.ClearHint();
        StartCoroutine(AfterTheFight());
    }

    private IEnumerator AfterTheFight()
    {
        yield return new WaitForSeconds(2.2f);

        Vector3 nonaPos = defeatPos;
        PlayerMovement pm = PlayerMovement.Instance;
        Vector3 playerPos = pm != null ? pm.transform.position : nonaPos;

        // Rowan arrives from the town gate and walks right up to you
        Vector3 startPos = townDoor != null ? townDoor.transform.position + new Vector3(0f, -1.2f, 0f) : playerPos + new Vector3(0f, 8f, 0f);
        Vector3 away = (startPos - playerPos);
        if (away.sqrMagnitude < 0.01f) away = Vector3.up;
        Vector3 stop = playerPos + away.normalized * 2.4f;

        GameAssets ga = GameAssets.Instance;
        GameObject rowan;
        Sprite first = FirstWalkSprite(ga);
        if (first == null) first = ga.rowanArenaSprite;
        if (first != null)
            rowan = Placeholders.MakeActor("Rowan", startPos, Vector2.one * ga.rowanArenaScale, Color.white, "", first);
        else
            rowan = Placeholders.MakeActor("Rowan", startPos, new Vector2(0.9f, 1.5f), new Color(0.85f, 0.55f, 0.2f), "ROWAN");
        foreach (SpriteRenderer rsr in rowan.GetComponentsInChildren<SpriteRenderer>()) rsr.sortingOrder = 5;

        GameState.InDialogue = true;       // keep the player still while he approaches
        SpriteRenderer body = rowan.GetComponentInChildren<SpriteRenderer>();
        yield return Walk(rowan.transform, startPos, stop, Mathf.Clamp(Vector3.Distance(startPos, stop) / 3f, 1.5f, 6f), body);
        FaceToward(body, playerPos - rowan.transform.position);   // he stops and looks at you

        if (!GameState.Has(Flags.RowanFirstMeeting))
        {
            GameState.Set(Flags.RowanFirstMeeting);
            GameState.InDialogue = true;
            yield return Conversations.RowanFirstMeeting();
        }
        GameState.InDialogue = false;

        GameUI.Notify("Follow Rowan to the town gates.", 4f);

        // he heads for the town door
        Vector3 gate = townDoor != null ? townDoor.transform.position : stop + Vector3.up * 8f;
        Vector3 from = rowan.transform.position;
        yield return Walk(rowan.transform, from, gate, 5f, body);

        // fade him out as he reaches the gates
        SpriteRenderer[] srs = rowan.GetComponentsInChildren<SpriteRenderer>();
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            foreach (SpriteRenderer sr in srs)
                sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - t / 0.6f);
            yield return null;
        }
        Destroy(rowan);
    }

    private static Sprite FirstWalkSprite(GameAssets ga)
    {
        Sprite[][] all = { ga.rowanWalkDown, ga.rowanWalkUp, ga.rowanWalkLeft, ga.rowanWalkRight };
        foreach (Sprite[] set in all) if (set != null && set.Length > 0 && set[0] != null) return set[0];
        return null;
    }

    // dir: 0 up, 1 down, 2 left, 3 right
    private static Sprite[] WalkSet(GameAssets ga, int dir)
    {
        Sprite[][] sets = { ga.rowanWalkUp, ga.rowanWalkDown, ga.rowanWalkLeft, ga.rowanWalkRight };
        if (sets[dir] != null && sets[dir].Length > 0) return sets[dir];
        foreach (Sprite[] s in sets) if (s != null && s.Length > 0) return s;     // any direction that has frames
        return null;
    }

    private static int DirOf(Vector3 v)
    {
        if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) return v.x < 0f ? 2 : 3;
        return v.y > 0f ? 0 : 1;
    }

    private static void FaceToward(SpriteRenderer sr, Vector3 dir)
    {
        if (sr == null) return;
        Sprite[] set = WalkSet(GameAssets.Instance, DirOf(dir));
        if (set != null && set[0] != null) sr.sprite = set[0];
    }

    private IEnumerator Walk(Transform who, Vector3 from, Vector3 to, float seconds, SpriteRenderer body = null)
    {
        GameAssets ga = GameAssets.Instance;
        Vector3 delta = to - from;
        Sprite[] set = body != null ? WalkSet(ga, DirOf(delta)) : null;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            who.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            if (set != null)
            {
                int idx = (int)(t * ga.rowanWalkFps) % set.Length;
                if (set[idx] != null) body.sprite = set[idx];
            }
            yield return null;
        }
        who.position = to;
        FaceToward(body, delta);
    }
}