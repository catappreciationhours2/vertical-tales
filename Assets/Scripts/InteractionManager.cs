using UnityEngine;

// Picks the closest Interactable in range, shows its prompt and triggers it with the Interact key.
// Creates itself automatically.
public class InteractionManager : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        GameObject go = new GameObject("InteractionManager");
        DontDestroyOnLoad(go);
        go.AddComponent<InteractionManager>();
    }

    private void Update()
    {
        PlayerMovement pm = PlayerMovement.Instance;
        Interactable best = null;

        if (pm != null && !GameState.InputBlocked)
        {
            float bestDist = float.MaxValue;
            for (int i = 0; i < Interactable.All.Count; i++)
            {
                Interactable it = Interactable.All[i];
                if (it == null || !it.CanInteract) continue;

                float d = it.DistanceTo(pm.transform.position);
                if (d <= it.interactRange && d < bestDist)
                {
                    bestDist = d;
                    best = it;
                }
            }
        }

        GameUI.SetInteractPrompt(best != null ? best.PromptText : null);

        if (best != null && Input.GetKeyDown(KeyBindings.Get(GameAction.Interact)))
            best.Interact();
    }
}
