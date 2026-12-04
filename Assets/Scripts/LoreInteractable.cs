using System.Collections;
using UnityEngine;

// A paintings / books / letter style lore object. Walk up, press Interact, Knowledge reads out the description.
// Pick a ready-made entry from the design doc, or choose Custom and type your own lines.
public class LoreInteractable : Interactable
{
    public bool useCustomLines;
    public LoreEntry entry = LoreEntry.PaintingRegrowth;
    [TextArea(2, 5)] public string[] customLines;

    private void Reset()
    {
        promptLabel = "Examine";
    }

    protected override IEnumerator Run()
    {
        string[] lines = useCustomLines ? customLines : Conversations.LoreLines(entry);
        if (lines == null) yield break;
        for (int i = 0; i < lines.Length; i++)
            yield return GameUI.Say(Who.Knowledge, lines[i]);
    }
}
