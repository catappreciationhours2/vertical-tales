using System.Collections;
using UnityEngine;

// A townsperson you can talk to. Pick which conversation from the design doc they have.
// The first talk plays the full conversation; after that they only say a short line.
public class NpcInteractable : Interactable
{
    public enum Npc { Rowan, AscleriaAndAltus }
    public Npc character = Npc.Rowan;

    private void Reset()
    {
        promptLabel = "Talk";
    }

    protected override IEnumerator Run()
    {
        if (character == Npc.Rowan)
        {
            if (!GameState.Has(Flags.RowanSecondTalk))
            {
                GameState.Set(Flags.RowanSecondTalk);
                yield return Conversations.RowanSecondTalk();
            }
            else yield return Conversations.RowanRepeat();
        }
        else
        {
            if (!GameState.Has("SiblingsTalk"))
            {
                GameState.Set("SiblingsTalk");
                yield return Conversations.SiblingsTalk();
            }
            else yield return Conversations.SiblingsRepeat();
        }
    }
}
