using System.Collections;
using UnityEngine;

// The guided tutorial in the abandoned temple (put ONE of these in the `main` scene).
//   1. move   2. switch characters (twice)   3. dash
//   4. withered plants: Mycena saves one, Osseon kills another (the world reacts to who you are)
//   5. tutorial done -> the way out opens and an "EXPLORE" arrow appears near the exit.
// It only runs once per playthrough.
public class TempleTutorial : MonoBehaviour
{
    [Tooltip("Tick to see the tutorial again even if it was already completed (for testing).")]
    [SerializeField] private bool replayEvenIfCompleted = false;

    private int switches;
    private bool dashed;
    private int plantChanges;

    private void OnSwitched(int index) { switches++; }
    private void OnDashed() { dashed = true; }
    private bool sawSaved, sawKilled;
    private void OnPlantChanged()
    {
        plantChanges++;
        if (PlantInteractable.LastChangedTo == PlantInteractable.PlantState.Saved) sawSaved = true;
        if (PlantInteractable.LastChangedTo == PlantInteractable.PlantState.Killed) sawKilled = true;
        RefreshHighlights();
    }

    private Transform PlayerTransform
    {
        get { return PlayerMovement.Instance != null ? PlayerMovement.Instance.transform : null; }
    }

    private IEnumerator Start()
    {
        if (GameState.Has(Flags.TempleTutorialDone) && !replayEvenIfCompleted) yield break;

        GameState.NamesRevealed = true;
        yield return new WaitForSeconds(1.8f);   // let the scene fade in first

        yield return GameUI.Say(Who.Knowledge, "The temple is quiet. Wander a little, little ones. See what your bodies remember.");
        yield return GameUI.Close();

        // ---- 1. movement
        GameUI.Hint("Move with " + MoveKeysText() + ".");
        float travelled = 0f;
        Vector3 last = PlayerTransform != null ? PlayerTransform.position : Vector3.zero;
        while (travelled < 4f)
        {
            if (PlayerTransform != null)
            {
                travelled += Vector3.Distance(last, PlayerTransform.position);
                last = PlayerTransform.position;
            }
            yield return null;
        }

        // ---- 2. switching
        GameUI.Hint("Press " + KeyBindings.Tag(GameAction.Switch) + " to switch between Osseon and Mycena. Try it twice. Each of you has your own health bar.");
        switches = 0;
        GameEvents.CharacterSwitched += OnSwitched;
        while (switches < 2) yield return null;
        GameEvents.CharacterSwitched -= OnSwitched;

        // ---- 3. dash
        GameUI.Hint("Press " + KeyBindings.Tag(GameAction.Dash) + " to dash. While you dash, nothing can hurt you.");
        dashed = false;
        GameEvents.PlayerDashed += OnDashed;
        while (!dashed) yield return null;
        GameEvents.PlayerDashed -= OnDashed;

        // ---- 4. plants
        PlantInteractable[] plants = FindObjectsByType<PlantInteractable>();
        if (plants.Length == 0)
        {
            Debug.LogWarning("TempleTutorial: no PlantInteractable objects in this scene, skipping the plant lesson.");
        }
        else
        {
            plantChanges = 0;
            PlantInteractable.Changed += OnPlantChanged;
            RefreshHighlights();

            sawSaved = false;
            sawKilled = false;
            GameUI.Hint("The vine that spreads across this temple is withering. Walk up to it and press " + KeyBindings.Tag(GameAction.Interact) + ". Mycena can bring life back. Osseon can end it.");
            while (plantChanges < 1) yield return null;

            GameUI.Hint("The world answers to who you are. Touch the vine again and try the OTHER choice.");
            while (!(sawSaved && sawKilled)) yield return null;

            PlantInteractable.Changed -= OnPlantChanged;
            foreach (PlantInteractable p in plants) p.SetHighlight(false);
        }

        // ---- 5. done
        GameUI.ClearHint();
        yield return new WaitForSeconds(0.6f);
        yield return GameUI.Say(Who.Knowledge, "Life and death. Two hands of the same cycle. That is all you need to know, for now.");
        yield return GameUI.Close();

        GameState.Set(Flags.TempleTutorialDone);
        GameUI.Notify("Tutorial complete!", 3f);
        GameUI.Hint("The way out is open. Follow the arrow to the steps at the bottom of the temple.");
        yield return new WaitForSeconds(8f);
        GameUI.ClearHint();
    }

    private void OnDestroy()
    {
        GameEvents.CharacterSwitched -= OnSwitched;
        GameEvents.PlayerDashed -= OnDashed;
        PlantInteractable.Changed -= OnPlantChanged;
    }

    // marker above plants that are still withered
    private void RefreshHighlights()
    {
        foreach (Interactable it in Interactable.All)
        {
            PlantInteractable p = it as PlantInteractable;
            if (p != null) p.SetHighlight(!(sawSaved && sawKilled));
        }
    }

    private static string MoveKeysText()
    {
        return KeyBindings.KeyLabel(KeyBindings.Get(GameAction.MoveUp)) + " " +
               KeyBindings.KeyLabel(KeyBindings.Get(GameAction.MoveLeft)) + " " +
               KeyBindings.KeyLabel(KeyBindings.Get(GameAction.MoveDown)) + " " +
               KeyBindings.KeyLabel(KeyBindings.Get(GameAction.MoveRight)) + " (or the arrow keys)";
    }
}
