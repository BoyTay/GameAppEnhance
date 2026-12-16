using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ZombieWaveSystem : MonoBehaviour
{
    public GameObject[] zombiePrefabs;
    public Transform[] spawnPoints;
    public float timeBetweenWaves = 10f;

    [SerializeField] private float waveTimer = 0f;
    private int waveNumber = 1;
    public int zombiesPerWave = 4;

    [Header("Scattered spawning")]
    [Tooltip("Zombies appear at random places on the walkable ground this far from the player.")]
    [SerializeField, Min(1f)] private float minSpawnDistance = 18f;
    [SerializeField, Min(1f)] private float maxSpawnDistance = 45f;
    [Tooltip("Two zombies of the same wave never appear closer than this.")]
    [SerializeField, Min(0f)] private float minSpacing = 6f;
    [Tooltip("Spawn points must be at about the player's height (keeps zombies off rooftops).")]
    [SerializeField, Min(0.5f)] private float maxHeightDifference = 3f;

    private const int TriesPerZombie = 25;
    private readonly List<Vector3> usedThisWave = new List<Vector3>();
    private NavMeshPath path;
    private Transform player;

    void Update()
    {

        if(waveNumber == 10)
            return;
        waveTimer += Time.deltaTime;
        if(waveTimer >= timeBetweenWaves)
        {
            StartNewWave();
        }
    }

    void StartNewWave()
    {
        waveTimer = 0f;
        zombiesPerWave += 2;
        usedThisWave.Clear();

        for (int i = 0; i < zombiesPerWave; i++)
        {
            GameObject randomZombiePrefab = zombiePrefabs[Random.Range(0, zombiePrefabs.Length)];
            Vector3 spawnPosition;
            Quaternion spawnRotation;
            if (!TryFindScatteredPosition(out spawnPosition))
            {
                // Fallback: the old behaviour, near one of the fixed spawn points.
                Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
                spawnPosition = spawnPoint.position + Random.insideUnitSphere * 4f;
                spawnPosition.y = spawnPoint.position.y;
            }

            usedThisWave.Add(spawnPosition);
            spawnRotation = FacePlayer(spawnPosition);
            Instantiate(randomZombiePrefab, spawnPosition, spawnRotation);
        }
        waveNumber++;
    }

    private bool TryFindScatteredPosition(out Vector3 position)
    {
        position = Vector3.zero;
        if (player == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject == null)
            {
                return false;
            }

            player = playerObject.transform;
        }

        if (path == null)
        {
            path = new NavMeshPath();
        }

        Vector3 centre = player.position;
        float maxDistance = Mathf.Max(minSpawnDistance + 1f, maxSpawnDistance);
        for (int attempt = 0; attempt < TriesPerZombie; attempt++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            float distance = Random.Range(minSpawnDistance, maxDistance);
            Vector3 guess = centre + new Vector3(direction.x, 0f, direction.y) * distance;

            NavMeshHit hit;
            if (!NavMesh.SamplePosition(guess, out hit, 4f, NavMesh.AllAreas))
            {
                continue;
            }

            Vector3 candidate = hit.position;
            if (Mathf.Abs(candidate.y - centre.y) > maxHeightDifference)
            {
                continue;
            }

            if (Vector3.Distance(candidate, centre) < minSpawnDistance * 0.8f || TooCloseToOthers(candidate))
            {
                continue;
            }

            // Only places the zombie can actually walk from to reach the player.
            if (!NavMesh.CalculatePath(candidate, centre, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            position = candidate;
            return true;
        }

        return false;
    }

    private bool TooCloseToOthers(Vector3 candidate)
    {
        float spacingSqr = minSpacing * minSpacing;
        foreach (Vector3 used in usedThisWave)
        {
            if ((used - candidate).sqrMagnitude < spacingSqr)
            {
                return true;
            }
        }

        return false;
    }

    private Quaternion FacePlayer(Vector3 from)
    {
        if (player == null)
        {
            return Quaternion.identity;
        }

        Vector3 toPlayer = player.position - from;
        toPlayer.y = 0f;
        return toPlayer.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toPlayer) : Quaternion.identity;
    }
}
