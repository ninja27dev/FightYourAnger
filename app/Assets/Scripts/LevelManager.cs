using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MugshotMayhem
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        public int currentStage = 1; // 1 = Back Alley, 2 = Neon Rooftop, 3 = Rival's Fortress
        public int currentWave = 1;
        public int totalWaves = 4;

        public List<EnemyAI> activeEnemies = new List<EnemyAI>();

        [Header("Spawn Points")]
        public float leftSpawnX = -12.0f;
        public float rightSpawnX = 12.0f;

        [Header("Stage Environment Roots")]
        public GameObject stage1Env;
        public GameObject stage2Env;
        public GameObject stage3Env;

        private bool isSpawningWave = false;
        private bool stageCompleted = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            LoadStage(currentStage);
        }

        public void LoadStage(int stageNum)
        {
            StopAllCoroutines();
            isSpawningWave = false;

            // Destroy all previous enemies
            foreach (var e in activeEnemies)
            {
                if (e != null) Destroy(e.gameObject);
            }
            EnemyAI[] lingering = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include);
            foreach (var e in lingering)
            {
                if (e != null) Destroy(e.gameObject);
            }
            activeEnemies.Clear();

            // Destroy lingering health pickups on stage load
            HealthPickup[] lingeringPickups = Object.FindObjectsByType<HealthPickup>(FindObjectsInactive.Include);
            foreach (var hp in lingeringPickups)
            {
                if (hp != null) Destroy(hp.gameObject);
            }

            currentStage = stageNum;
            currentWave = 1;
            stageCompleted = false;

            // Toggle environments
            if (stage1Env != null) stage1Env.SetActive(currentStage == 1);
            if (stage2Env != null) stage2Env.SetActive(currentStage == 2);
            if (stage3Env != null) stage3Env.SetActive(currentStage == 3);

            if (currentStage == 1) totalWaves = 4; // 3 waves of thugs + mini-boss
            else if (currentStage == 2) totalWaves = 3; // 3 waves of ninjas
            else totalWaves = 1; // 3-phase Rival Boss fight

            // Reposition and respawn player
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.transform.position = new Vector3(-6.0f, 0f, 0f);
                PlayerController.Instance.Respawn();
            }

            if (UIManager.Instance != null)
            {
                string stageName = GetStageName(currentStage);
                UIManager.Instance.ShowStageBanner(stageName);
                UIManager.Instance.UpdateWaveDisplay(currentWave, totalWaves);
                if (UIManager.Instance.bossBarContainer != null)
                {
                    UIManager.Instance.bossBarContainer.SetActive(false);
                }
            }

            StartCoroutine(SpawnWaveRoutine());
        }

        public string GetStageName(int stage)
        {
            switch (stage)
            {
                case 1: return "Stage 1: Back Alley";
                case 2: return "Stage 2: Neon Rooftop";
                case 3: return "Stage 3: Rival's Fortress";
                default: return "Arena";
            }
        }

        private IEnumerator SpawnWaveRoutine()
        {
            isSpawningWave = true;
            while (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                yield return null;
            }

            yield return new WaitForSeconds(1.5f);

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateWaveDisplay(currentWave, totalWaves);
                if (currentStage == 3 || (currentStage == 1 && currentWave == 4))
                {
                    UIManager.Instance.ShowAnnouncement("WARNING: BOSS APPROACHING!");
                }
                else
                {
                    UIManager.Instance.ShowAnnouncement("WAVE " + currentWave);
                }
            }

            yield return new WaitForSeconds(1.0f);

            if (currentStage == 1)
            {
                if (currentWave < 4)
                {
                    int enemyCount = 2 + currentWave;
                    for (int i = 0; i < enemyCount; i++)
                    {
                        SpawnEnemy(EnemyType.Thug, (i % 2 == 0) ? leftSpawnX : rightSpawnX, Random.Range(-1.8f, 1.8f));
                        yield return new WaitForSeconds(0.4f);
                    }
                }
                else // Wave 4: Mini-boss wearing Rival Face!
                {
                    SpawnEnemy(EnemyType.MiniBoss, rightSpawnX, 0f);
                }
            }
            else if (currentStage == 2)
            {
                int enemyCount = 3 + currentWave;
                for (int i = 0; i < enemyCount; i++)
                {
                    SpawnEnemy(EnemyType.SpeedyNinja, (i % 2 == 0) ? leftSpawnX : rightSpawnX, Random.Range(-1.8f, 1.8f));
                    yield return new WaitForSeconds(0.35f);
                }
            }
            else if (currentStage == 3)
            {
                // Final Boss: "The Rival"
                SpawnEnemy(EnemyType.FinalBoss, rightSpawnX * 0.7f, 0f);
            }

            isSpawningWave = false;
        }

        public EnemyAI SpawnEnemy(EnemyType type, float xPos, float zPos)
        {
            GameObject enemyObj = new GameObject("Enemy_" + type);
            enemyObj.transform.position = new Vector3(xPos, 0f, zPos);

            // Add Collider & Physics
            CapsuleCollider col = enemyObj.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 1.0f, 0);
            col.radius = 0.45f;
            col.height = 2.0f;

            Rigidbody rb = enemyObj.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            VisualCharacter visual = enemyObj.AddComponent<VisualCharacter>();
            EnemyAI ai = enemyObj.AddComponent<EnemyAI>();
            ai.enemyType = type;

            // Damage scaling: level by level (currentStage) and wave by wave (currentWave)
            int playerRank = (ProgressionSystem.Instance != null) ? ProgressionSystem.Instance.currentLevel : 1;
            float rankBonus = (playerRank - 1) * 0.15f;
            float stageScaling = 1.0f + (currentStage - 1) * 0.30f + (currentWave - 1) * 0.15f + rankBonus;
            float diffMult = 1.0f;
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.Difficulty == GameDifficulty.Easy) diffMult = 0.8f;
                else if (GameManager.Instance.Difficulty == GameDifficulty.Hard) diffMult = 1.3f;
            }
            float totalDmgMult = stageScaling * diffMult;

            if (type == EnemyType.Thug)
            {
                ai.enemyName = "Alley Thug";
                ai.maxHealth = 45.0f;
                ai.moveSpeed = 3.5f;
                ai.attackDamage = Mathf.Round(10.0f * totalDmgMult);
                ai.attackRange = 1.6f;
            }
            else if (type == EnemyType.SpeedyNinja)
            {
                ai.enemyName = "Rooftop Ninja";
                ai.maxHealth = 60.0f;
                ai.moveSpeed = 5.2f;
                ai.attackDamage = Mathf.Round(14.0f * totalDmgMult);
                ai.attackRange = 1.7f;
            }
            else if (type == EnemyType.MiniBoss)
            {
                ai.enemyName = "Rival's Enforcer";
                ai.maxHealth = 110.0f;
                ai.currentHealth = 110.0f;
                ai.moveSpeed = 3.8f;
                ai.attackDamage = Mathf.Round(18.0f * totalDmgMult);
                ai.attackRange = 1.8f;
            }
            else if (type == EnemyType.FinalBoss)
            {
                ai.enemyName = FaceSystem.Instance ? FaceSystem.Instance.rivalConfig.characterName : "The Rival";
                ai.bossPhase = 1;
                ai.maxHealth = 90.0f;
                ai.currentHealth = 90.0f;
                ai.moveSpeed = 4.2f;
                ai.attackDamage = Mathf.Round(22.0f * totalDmgMult);
                ai.attackRange = 2.0f;
            }

            activeEnemies.Add(ai);
            return ai;
        }

        public void OnEnemyDefeated(EnemyAI enemy)
        {
            if (activeEnemies.Contains(enemy))
            {
                activeEnemies.Remove(enemy);
            }

            if (activeEnemies.Count == 0 && !isSpawningWave && !stageCompleted)
            {
                if (currentWave < totalWaves)
                {
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowWaveComplete(currentWave);
                    }
                    SpawnWaveHealthItems();
                    currentWave++;
                    StartCoroutine(SpawnWaveRoutine());
                }
                else
                {
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowWaveComplete(totalWaves);
                    }
                    SpawnWaveHealthItems();
                    StageCompleted();
                }
            }
        }

        public void SpawnWaveHealthItems()
        {
            // Spawn 1 to 2 health restore items within the playable arena area
            int itemCount = (currentWave >= 2) ? 2 : 1;
            for (int i = 0; i < itemCount; i++)
            {
                float posX = (itemCount == 1) ? 0f : (i == 0 ? -2.2f : 2.2f);
                posX += Random.Range(-0.8f, 0.8f);
                float posZ = Random.Range(-1.2f, 1.2f);
                SpawnHealthPickup(new Vector3(posX, 0.45f, posZ), 40f);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowAnnouncement("❤️ HEALTH RESTORE DROPPED! GRAB IT!", new Color(0.2f, 0.95f, 0.4f));
            }
        }

        public HealthPickup SpawnHealthPickup(Vector3 position, float healAmount = 40f)
        {
            return HealthPickup.Create(position, healAmount);
        }

        private void StageCompleted()
        {
            stageCompleted = true;

            if (SoundManager.Instance != null) SoundManager.Instance.PlayCheer();

            if (PlayerController.Instance != null && PlayerController.Instance.GetComponent<VisualCharacter>() != null)
            {
                PlayerController.Instance.GetComponent<VisualCharacter>().SetExpression(FaceExpression.Victory);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStageVictory(currentStage);
            }
        }
    }
}
