using System;
using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------------------------
// Shared, static game data that survives scene changes (health of each character, flags, etc.).
// Nothing here needs to be attached to anything.
// ---------------------------------------------------------------------------------------------

public static class SceneNames
{
    public const string Temple = "main";        // your existing game scene
    public const string Corridor = "Corridor";
    public const string Arena = "Arena";
    public const string Town = "Town";
}

// Story / progress flags. Doors and directors check these.
public static class Flags
{
    public const string TempleTutorialDone = "TempleTutorialDone";
    public const string PlantSeen = "PlantSeen";
    public const string CorridorCleared = "CorridorCleared";
    public const string NonaDefeated = "NonaDefeated";
    public const string RowanFirstMeeting = "RowanFirstMeeting";
    public const string TownArrivalTalk = "TownArrivalTalk";
    public const string RowanSecondTalk = "RowanSecondTalk";
}

// Who is speaking in a dialogue box.
public enum Who { Knowledge, Osseon, Mycena, Rowan, Ascleria, Altus, Narration }

public static class GameState
{
    public const int Osseon = 0;
    public const int Mycena = 1;

    // Each character has their OWN health pool.
    public static int[] MaxHP = { 100, 100 };
    public static int[] HP = { 100, 100 };
    public static bool[] Downed = { false, false };

    public static bool HealthInitialised;   // true once PlayerHealth has set the starting health
    public static int Essence;              // collected by Osseon, spent by Mycena's heal
    public static int ActiveCharacter;      // 0 = Osseon, 1 = Mycena (kept between scenes)
    public static bool NamesRevealed;       // dialogue boxes show "???" until this is true
    public static string SpawnId = "";      // which SceneSpawnPoint the player appears at

    public static bool Paused;
    public static bool InDialogue;
    public static bool Transitioning;
    public static bool InputBlocked { get { return Paused || InDialogue || Transitioning; } }

    private static readonly HashSet<string> flags = new HashSet<string>();

    public static bool Has(string flag) { return flags.Contains(flag); }
    public static void Set(string flag) { flags.Add(flag); }
    public static void Clear(string flag) { flags.Remove(flag); }

    public static string CharacterName(int index, bool ignoreReveal = false)
    {
        if (!NamesRevealed && !ignoreReveal) return "???";
        return index == Osseon ? "Osseon" : "Mycena";
    }

    public static void RestoreAllHealth()
    {
        for (int i = 0; i < 2; i++) { HP[i] = MaxHP[i]; Downed[i] = false; }
        ActiveCharacter = Osseon;
    }

    // Start of a brand-new run (called by the intro cutscene and by "Restart Game").
    public static void ResetAll()
    {
        MaxHP[0] = 100; MaxHP[1] = 100;
        HP[0] = 100; HP[1] = 100;
        Downed[0] = false; Downed[1] = false;
        HealthInitialised = false;
        Essence = 0;
        ActiveCharacter = Osseon;
        NamesRevealed = false;
        SpawnId = "";
        Paused = false;
        InDialogue = false;
        Transitioning = false;
        flags.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void OnLoad() { ResetAll(); }
}

// Simple global events so scripts don't need references to each other.
public static class GameEvents
{
    public static Action<int> CharacterSwitched;     // new active character index
    public static Action<int> CharacterDowned;       // index
    public static Action<int> CharacterRevived;      // index
    public static Action<bool> EnemyHitLanded;       // true = it was a momentum (dash) hit
    public static Action MycenaBlockedFinisher;      // Mycena tried to land the last hit and couldn't
    public static Action EnemyKilled;
    public static Action PlayerDashed;
    public static Action EssenceCollected;
    public static Action PlayerHealed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void OnLoad()
    {
        CharacterSwitched = null; CharacterDowned = null; CharacterRevived = null; EnemyHitLanded = null;
        MycenaBlockedFinisher = null; EnemyKilled = null; PlayerDashed = null; EssenceCollected = null; PlayerHealed = null;
    }
}
