using System.Collections;
using UnityEngine;

// Runs the town scene (put ONE in the Town scene).
// On the first arrival Mycena and Osseon talk (from the design doc), then you are free to explore:
// talk to Rowan, the siblings, and examine things. Nothing else happens here yet.
public class TownDirector : MonoBehaviour
{
    private void ApplyNpcSprites()
    {
        GameAssets ga = GameAssets.Instance;
        PlaceNpc("Rowan", ga.townRowanSprite, ga);
        PlaceNpc("Ascleria", ga.townAscleriaSprite, ga);
        PlaceNpc("Altus", ga.townAltusSprite, ga);
    }

    private static void PlaceNpc(string objectName, Sprite sprite, GameAssets ga)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null) return;

        Transform label = go.transform.Find("Label");
        if (label != null) label.gameObject.SetActive(ga.townNameLabels);

        if (sprite == null) return;
        Transform body = go.transform.Find("Body");
        SpriteRenderer sr = body != null ? body.GetComponent<SpriteRenderer>() : go.GetComponent<SpriteRenderer>();
        if (sr == null) return;

        sr.sprite = sprite;
        sr.color = Color.white;
        sr.sortingOrder = 0;
        sr.transform.localScale = Vector3.one * ga.townNpcScale;
        if (label != null)
            label.localPosition = new Vector3(0f, sprite.bounds.max.y * ga.townNpcScale + 0.3f, 0f);
    }

    private IEnumerator Start()
    {
        ApplyNpcSprites();
        if (GameState.Has(Flags.TownArrivalTalk)) yield break;

        yield return new WaitForSeconds(1.8f);   // scene fade-in
        GameState.Set(Flags.TownArrivalTalk);
        GameState.InDialogue = true;
        yield return Conversations.TownArrival();

        GameUI.Hint("Explore the town. Walk up to people and things and press " + KeyBindings.Tag(GameAction.Interact) + ".");
        yield return new WaitForSeconds(9f);
        GameUI.ClearHint();
    }
}