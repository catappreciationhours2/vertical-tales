using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Base class for anything you walk up to and press the Interact key (Space) on.
// The closest one in range shows a "[SPACE] Examine" prompt. Write a subclass and override Run().
public abstract class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();

    [Tooltip("Text after the key, e.g. 'Examine' shows as [SPACE] Examine")]
    public string promptLabel = "Examine";
    [Tooltip("How close the player has to be (world units).")]
    public float interactRange = 2f;

    private bool busy;

    public bool IsBusy { get { return busy; } }
    public virtual bool CanInteract { get { return !busy; } }
    public string PromptText { get { return KeyBindings.Tag(GameAction.Interact) + " " + promptLabel; } }

    protected virtual void OnEnable() { All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    public void Interact()
    {
        if (busy) return;
        StartCoroutine(RunWrapper());
    }

    private IEnumerator RunWrapper()
    {
        busy = true;
        GameState.InDialogue = true;       // freeze the player right away
        yield return Run();
        yield return GameUI.Close();       // always closes the box and un-freezes the player
        busy = false;
    }

    // How far the player is from this object. Big objects (like the temple vine) override this to measure to their edge.
    public virtual float DistanceTo(Vector2 point)
    {
        return Vector2.Distance(point, transform.position);
    }

    protected abstract IEnumerator Run();

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.4f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}
