using System;
using System.Collections;
using UnityEngine;

// Spawns dogs ONE AT A TIME (never more than one alive). Used in the corridor.
//   BeginWave(count, onFinished) spawns `count` dogs in a row; the next one only appears after the last one is defeated.
// Dogs appear at the spawn point that is farthest from the player, with a little puff of smoke.
public class EnemySpawner : MonoBehaviour
{
    [Tooltip("The Dog prefab (made by Tools > Game Setup).")]
    public GameObject dogPrefab;
    [Tooltip("Where dogs can appear.")]
    public Transform[] spawnPoints;
    public float delayBetweenDogs = 1.0f;
    [Tooltip("Dogs appear at a spawn point between these distances from the player, so they always show up on screen and come for you.")]
    public float minSpawnDistance = 5f;
    public float maxSpawnDistance = 11f;

    private DogEnemy current;
    private Coroutine routine;

    public bool Running { get { return routine != null; } }
    public DogEnemy Current { get { return current; } }

    public DogEnemy SpawnOne(int health = -1, bool protectFromKill = false)
    {
        if (dogPrefab == null)
        {
            Debug.LogError("EnemySpawner: no Dog Prefab assigned.");
            return null;
        }

        Vector3 pos = PickSpawnPoint();
        GameObject go = Instantiate(dogPrefab, pos, Quaternion.identity);
        DogEnemy dog = go.GetComponent<DogEnemy>();
        if (dog == null)
        {
            Debug.LogError("EnemySpawner: the Dog Prefab has no DogEnemy script on it.");
            Destroy(go);
            return null;
        }

        if (health > 0) dog.SetMaxHealth(health);
        dog.protectedFromKill = protectFromKill;
        dog.Wake();
        SparkBit.Burst(pos, new Color(0.55f, 0.4f, 0.65f), 12);
        current = dog;
        return dog;
    }

    public void BeginWave(int count, Action onFinished)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(WaveRoutine(count, onFinished));
    }

    private IEnumerator WaveRoutine(int count, Action onFinished)
    {
        for (int i = 0; i < count; i++)
        {
            yield return new WaitForSeconds(delayBetweenDogs);
            SpawnOne();
            while (current != null) yield return null;    // wait until this dog is gone
        }
        routine = null;
        if (onFinished != null) onFinished();
    }

    private Vector3 PickSpawnPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0) return transform.position;

        PlayerMovement pm = PlayerMovement.Instance;
        if (pm == null) return spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)].position;

        // prefer a random point that is a sensible distance away (on screen, but not on top of you)
        System.Collections.Generic.List<Transform> good = new System.Collections.Generic.List<Transform>();
        Transform nearest = null;
        float nearestDist = float.MaxValue;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null) continue;
            float d = Vector2.Distance(spawnPoints[i].position, pm.transform.position);
            if (d >= minSpawnDistance && d <= maxSpawnDistance) good.Add(spawnPoints[i]);
            if (d < nearestDist) { nearestDist = d; nearest = spawnPoints[i]; }
        }
        if (good.Count > 0) return good[UnityEngine.Random.Range(0, good.Count)].position;
        return nearest != null ? nearest.position : transform.position;
    }

    private void OnDrawGizmos()
    {
        if (spawnPoints == null) return;
        Gizmos.color = new Color(0.8f, 0.3f, 1f, 0.9f);
        foreach (Transform t in spawnPoints)
            if (t != null) Gizmos.DrawWireSphere(t.position, 0.4f);
    }
}
