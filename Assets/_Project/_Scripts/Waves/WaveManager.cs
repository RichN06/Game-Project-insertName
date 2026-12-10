using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class WaveManager : MonoBehaviour
{
    // Information for an individual enemy spawn
    [System.Serializable]
    public class EnemySpawn
    {
        public GameObject enemyPrefab;
        public Transform spawnPoint;
    }

    // Information for an individual wave
    [System.Serializable]
    public class Wave
    {
        public EnemySpawn[] enemies;
    }

    [Header("Wave Settings")]
    public Wave[] waves;
    public float countdownTime = 5f;

    [Header("Progression Rewards")] // [ADDED]
    public CurioWaveDropper curioWaveDropper; // [ADDED]
    public NexusTreeUI nexusTreeUI; // [ADDED]
    public int baseFragmentsPerWave = 2; // [ADDED]
    public int bonusFragmentsPerWaveIndex = 1; // [ADDED]

    [Header("GameObject References")]
    public GameObject waveStarter;
    [SerializeField] private ProgressionMenuToggle progressionMenuToggle;

    [Header("UI References")]
    public TMP_Text countdownText;
    public TMP_Text waveText;
    public TMP_Text enemiesRemainingText;

    private int currentWave = 0;
    private bool waveActive = false;
    private bool enemiesSpawned = false;

    private List<GameObject> activeEnemies =
        new List<GameObject>();

    private void Start()
    {
        if (curioWaveDropper == null) // [ADDED]
        {
            curioWaveDropper = FindFirstObjectByType<CurioWaveDropper>(); // [ADDED]
        }

        if (nexusTreeUI == null) // [ADDED]
        {
            nexusTreeUI = FindFirstObjectByType<NexusTreeUI>(); // [ADDED]
        }

        countdownText.gameObject.SetActive(false);
        enemiesRemainingText.gameObject.SetActive(false);

        waveText.text = "Wave 1";
        waveStarter.SetActive(true);
    }

    private void Update()
    {
        if (waveActive && enemiesSpawned)
        {
            // Remove destroyed enemies from the list
            activeEnemies.RemoveAll(enemy => enemy == null);

            enemiesRemainingText.text =
                "Enemies Remaining: " + activeEnemies.Count;

            // Check whether all enemies have been defeated
            if (activeEnemies.Count == 0)
            {
                CompleteWave();
            }
        }
    }

    public void StartWave()
    {
        // Prevent multiple waves from starting
        if (waveActive || currentWave >= waves.Length)
        {
            return;
        }

        waveActive = true;
        enemiesSpawned = false;

        waveStarter.SetActive(false);

        StartCoroutine(WaveCountdown());
    }

    private IEnumerator WaveCountdown()
    {
        countdownText.gameObject.SetActive(true);

        float timer = countdownTime;

        while (timer > 0)
        {
            countdownText.text =
                Mathf.CeilToInt(timer).ToString();

            timer -= Time.deltaTime;

            yield return null;
        }

        countdownText.gameObject.SetActive(false);

        SpawnEnemies();
    }

    private void SpawnEnemies()
    {
        activeEnemies.Clear();

        foreach (EnemySpawn enemy in waves[currentWave].enemies)
        {
            GameObject spawnedEnemy = Instantiate(
                enemy.enemyPrefab,
                enemy.spawnPoint.position,
                enemy.spawnPoint.rotation
            );

            activeEnemies.Add(spawnedEnemy);
        }

        enemiesSpawned = true;

        enemiesRemainingText.gameObject.SetActive(true);

        enemiesRemainingText.text =
            "Enemies Remaining: " + activeEnemies.Count;
    }

    private void CompleteWave()
    {
        int completedWaveIndex = currentWave; // [ADDED]

        waveActive = false;
        enemiesSpawned = false;

        enemiesRemainingText.gameObject.SetActive(false);

        AwardWaveRewards(completedWaveIndex); // [ADDED]

        currentWave++;

        // Check if there are more waves
        if (currentWave < waves.Length)
        {
            waveText.text = "Wave " + (currentWave + 1);

            // Allow the player to start the next wave
            waveStarter.SetActive(true);
        }
        else
        {
            // Hide the wave text
            waveText.gameObject.SetActive(false);

            // Display the Arena Cleared screen
            if (progressionMenuToggle != null)
            {
                progressionMenuToggle.ShowVictory();
            }
            else
            {
                Debug.LogWarning("ProgressionMenuToggle is not assigned!");
            }
        }
    }

    // [ADDED] Gives the player curios and nexus fragments on completion of a wave
    private void AwardWaveRewards(int completedWaveIndex) 
    {
        if (curioWaveDropper != null) 
        {
            curioWaveDropper.TryRollWaveDrop();
        }

        if (nexusTreeUI != null)
        {
            int fragmentReward = Mathf.Max( 
                0,
                baseFragmentsPerWave + (completedWaveIndex * bonusFragmentsPerWaveIndex)
            );

            if (fragmentReward > 0) 
            {
                nexusTreeUI.AddNexusFragments(fragmentReward); 
            }
        }
    }
}