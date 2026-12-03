using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SpawnManager : MonoBehaviour
{
    [SerializeField] private List<Wave> waves = new List<Wave>();
    [SerializeField] private bool autoStart = true;
    [SerializeField, TextArea(3,10)] private string tText; 
    [SerializeField] private bool updateWaveText = true;
    [SerializeField] private GameObject enemyParent;
    private PlayerController player;
    private TutorialHandler tutorialHandler;
    private bool started;

    private readonly List<EnemyBehavior> alive = new List<EnemyBehavior>();

    [SerializeField] private UnityEngine.Events.UnityEvent onAllWavesDefeated;

    void Start()
    {
        player = GameObject.Find("Player").GetComponent<PlayerController>();
        tutorialHandler = GameObject.Find("TutorialHandler").GetComponent<TutorialHandler>();
        if (autoStart)
        {
            StartWaves();
        }
    }

    public void StartWaves()
    {
        if (started) return;
        started = true;
        StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        for (int i = 0; i < waves.Count; i++)
        {
            Wave wave = waves[i];

            if(updateWaveText)
            {
                player.UpdateAlertText("Wave: " + (i+1).ToString() + "/" + waves.Count.ToString());
            }

            foreach (EnemySpawn spawn in wave.spawns)
            {
                Spawn(spawn);
            }

            bool isLastWave = i == waves.Count - 1;

            if (wave.waitUntilCleared && !isLastWave)
            {
                yield return WaitUntilCleared();
                yield return new WaitForSeconds(wave.delay);
            }
            else if (!wave.waitUntilCleared && !isLastWave)
            {
                yield return new WaitForSeconds(wave.delay);
            }
        }

        yield return WaitUntilCleared();
        yield return new WaitForSeconds(2);
        
        Debug.Log("All waves defeated!");
        onAllWavesDefeated?.Invoke();
    }

    public void DisplayText()
    {
        if(tText != null)
        {
            tutorialHandler.goToNextScene = true;
            tutorialHandler.DisplayTutorial(tText);
        }
    }

    private IEnumerator WaitUntilCleared()
    {
        yield return new WaitUntil(() =>{alive.RemoveAll(e => e == null); return alive.Count == 0;});
    }

    private EnemyBehavior Spawn(EnemySpawn spawn)
    {
        // Treat spawn.position as local to enemyParent if there is one, otherwise world
        Vector3 pos = enemyParent != null
            ? enemyParent.transform.TransformPoint(spawn.position)
            : spawn.position;

        if (spawn.snapToNavMesh)
        {
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                pos = hit.position;
            }
            else
            {
                Debug.LogWarning($"No NavMesh within range of {pos} for {spawn.prefab.name}. " +
                                "Check the position or that the NavMesh is baked.", this);
            }
        }

        Transform parent = enemyParent != null ? enemyParent.transform : null;
        EnemyBehavior enemy = Instantiate(spawn.prefab, pos, spawn.rotation, parent);

        if (spawn.dataOverride != null)
        {
            enemy.SetUp(new Enemy(spawn.dataOverride));
        }

        enemy.aggroOnSpawn = spawn.aggroOnSpawn;

        alive.Add(enemy);
        return enemy;
    }
}


[System.Serializable]
public class Wave
{
    public string name;
    public bool waitUntilCleared = true;
    public float delay;
    public List<EnemySpawn> spawns = new List<EnemySpawn>();
}

[System.Serializable]
public class EnemySpawn
{
    public EnemyBehavior prefab;
    public EnemyBase dataOverride;
    public Vector3 position;
    public Quaternion rotation;
    public bool snapToNavMesh = true;
    public bool aggroOnSpawn = true; 
}
