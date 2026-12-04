using System;
using System.Collections;
using UnityEngine;

// The combat tutorial in the corridor (put ONE of these in the Corridor scene, next to an EnemySpawner).
//
//   First visit:
//     1. hit a dog with E               2. dash + attack = MOMENTUM hit (bonus damage, shown in orange)
//     3. switch to Mycena: bigger numbers, but...   4. ...she can't land the finishing blow
//     5. switch back to Osseon to finish it         6. collect the essence with Osseon
//     7. Osseon is "worn out": he goes DOWN, Mycena takes over, and he can't come back until healed
//        -> press H to spend essence and heal him
//     8. a few more dogs, one at a time. Clearing them unlocks the way to the Arena.
//   Later visits: dogs simply appear one at a time again. Doors work any time.
public class CorridorTutorial : MonoBehaviour
{
    [SerializeField] private EnemySpawner spawner;
    [Tooltip("How many dogs come after the tutorial dog.")]
    [SerializeField] private int extraDogs = 3;
    [Tooltip("How many dogs appear when you come back to the corridor later.")]
    [SerializeField] private int revisitDogs = 3;
    [Tooltip("Health of the tutorial dog. It can't die until the lesson says so.")]
    [SerializeField] private int tutorialDogHealth = 60;

    private int hits;
    private int momentumHits;
    private bool mycenaBlocked;
    private bool waveDone;

    private void OnHit(bool momentum) { hits++; if (momentum) momentumHits++; }
    private void OnBlocked() { mycenaBlocked = true; }

    private IEnumerator Start()
    {
        if (spawner == null) spawner = FindAnyObjectByType<EnemySpawner>();
        if (spawner == null)
        {
            Debug.LogError("CorridorTutorial: no EnemySpawner in the scene.");
            yield break;
        }

        yield return new WaitForSeconds(1.8f);   // scene fade-in

        if (GameState.Has(Flags.CorridorCleared))
        {
            GameUI.Notify("Something stirs in the corridor again...", 3f);
            spawner.BeginWave(revisitDogs, null);
            yield break;
        }

        yield return Lesson();
    }

    private void OnDestroy()
    {
        GameEvents.EnemyHitLanded -= OnHit;
        GameEvents.MycenaBlockedFinisher -= OnBlocked;
    }

    private IEnumerator Lesson()
    {
        yield return GameUI.Say(Who.Knowledge, "Something moves ahead. The creatures out here are already half-dead, and very, very hungry.");
        yield return GameUI.Close();

        GameEvents.EnemyHitLanded += OnHit;
        GameEvents.MycenaBlockedFinisher += OnBlocked;

        DogEnemy dog = spawner.SpawnOne(tutorialDogHealth, true);
        if (dog == null) yield break;

        // 1. basic attack
        GameUI.Hint("Attack with " + KeyBindings.Tag(GameAction.Attack) + ". The creature's health shows above it, and every hit shows its damage.");
        hits = 0;
        while (hits < 1) yield return null;

        // 2. momentum
        GameUI.Hint("Dash " + KeyBindings.Tag(GameAction.Dash) + " and then attack " + KeyBindings.Tag(GameAction.Attack) + " right away. Momentum hits do bonus damage!");
        momentumHits = 0;
        while (momentumHits < 1) yield return null;

        // 3. Mycena hits harder
        if (GameState.ActiveCharacter != GameState.Mycena)
        {
            GameUI.Hint("Press " + KeyBindings.Tag(GameAction.Switch) + " to switch to Mycena. She hits much harder. Watch the numbers.");
            while (GameState.ActiveCharacter != GameState.Mycena) yield return null;
        }

        // 4. ...but can't finish
        GameUI.Hint("Keep hitting it with Mycena until it is nearly dead.");
        mycenaBlocked = false;
        while (!mycenaBlocked) yield return null;

        // 5. Osseon finishes
        dog.protectedFromKill = false;
        GameUI.Hint("Mycena can't land the final blow! Press " + KeyBindings.Tag(GameAction.Switch) + " to switch back to Osseon and finish it.");
        while (dog != null && !dog.IsDead) yield return null;
        GameUI.ClearHint();
        yield return new WaitForSeconds(0.8f);

        GameEvents.EnemyHitLanded -= OnHit;
        GameEvents.MycenaBlockedFinisher -= OnBlocked;

        // 6. essence
        if (GameState.Essence < 1)
        {
            GameUI.Hint("It left essence behind. Walk over the glowing orb as Osseon to collect it.");
            while (GameState.Essence < 1) yield return null;
        }
        GameUI.ClearHint();
        yield return new WaitForSeconds(0.6f);

        // 7. Osseon goes down
        yield return GameUI.Say(Who.Knowledge, "Bodies tire. When one of you falls, the other must carry on.");
        yield return GameUI.Close();

        if (GameState.Essence < 1) GameState.Essence = 1;     // make sure there is something to heal with
        if (PlayerHealth.Instance != null) PlayerHealth.Instance.Down(GameState.Osseon);
        yield return new WaitForSeconds(0.5f);

        GameUI.Hint("Osseon is down and can't return until he recovers. Press " + KeyBindings.Tag(GameAction.Heal) + " to spend your essence and heal him.");
        while (GameState.Downed[GameState.Osseon]) yield return null;
        GameUI.ClearHint();
        yield return new WaitForSeconds(0.5f);

        yield return GameUI.Say(Who.Knowledge, "If one of you falls, the other fights on. If you both fall, it is over.");
        yield return GameUI.Close();

        // 8. the rest of the dogs, one at a time
        GameUI.Hint("More are coming. Fight them one at a time.");
        waveDone = false;
        spawner.BeginWave(extraDogs, () => { waveDone = true; });
        while (!waveDone) yield return null;

        GameState.Set(Flags.CorridorCleared);
        GameUI.ClearHint();
        GameUI.Notify("The corridor is clear. The way forward is open.", 4f);
    }
}
