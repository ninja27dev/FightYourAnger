using System.Collections;
using UnityEngine;

namespace MugshotMayhem
{
    public enum EnemyType
    {
        Thug,
        SpeedyNinja,
        MiniBoss,
        FinalBoss
    }

    public enum EnemyState
    {
        Idle,
        Patrol,
        Approach,
        Telegraph,
        Attack,
        Retreat,
        HitStun,
        KnockedOut
    }

    public class EnemyAI : MonoBehaviour
    {
        [Header("Enemy Identity")]
        public EnemyType enemyType = EnemyType.Thug;
        public int bossPhase = 1; // 1, 2, 3 for FinalBoss
        public string enemyName = "Alley Thug";

        [Header("Stats")]
        public float maxHealth = 45.0f;
        public float currentHealth;
        public float moveSpeed = 3.5f;
        public float attackDamage = 8.0f;
        public float telegraphDuration = 0.65f;
        public float attackRange = 1.3f;
        public float attackCooldown = 1.4f;

        [Header("State")]
        public EnemyState currentState = EnemyState.Idle;
        public bool IsDead { get; private set; } = false;

        private float stateTimer = 0f;
        private float cooldownTimer = 0f;
        private float facingDirection = -1.0f;

        private VisualCharacter visualPuppet;
        private Rigidbody rb;

        private void Start()
        {
            currentHealth = maxHealth;
            visualPuppet = GetComponent<VisualCharacter>();
            rb = GetComponent<Rigidbody>();

            bool isBoss = (enemyType == EnemyType.MiniBoss || enemyType == EnemyType.FinalBoss);
            if (visualPuppet != null)
            {
                visualPuppet.SetupCharacter(false, isBoss, 1);
            }

            if (isBoss && UIManager.Instance != null)
            {
                string title = (enemyType == EnemyType.FinalBoss) ? $"{enemyName} - Phase 1 of 3" : enemyName;
                UIManager.Instance.ShowBossHealth(title, currentHealth, maxHealth);
            }
        }

        private void Update()
        {
            if (IsDead || GameManager.Instance.IsPaused) return;

            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

            switch (currentState)
            {
                case EnemyState.Idle:
                case EnemyState.Patrol:
                    HandlePatrol();
                    break;
                case EnemyState.Approach:
                    HandleApproach();
                    break;
                case EnemyState.Telegraph:
                    HandleTelegraph();
                    break;
                case EnemyState.Attack:
                    // Handled in coroutine
                    break;
                case EnemyState.Retreat:
                    HandleRetreat();
                    break;
                case EnemyState.HitStun:
                    // Handled in coroutine
                    break;
            }
        }

        private void HandlePatrol()
        {
            if (PlayerController.Instance == null || PlayerController.Instance.IsDead) return;

            float distToPlayer = Vector3.Distance(transform.position, PlayerController.Instance.transform.position);
            if (distToPlayer < 14.0f)
            {
                currentState = EnemyState.Approach;
            }
        }

        private void HandleApproach()
        {
            if (PlayerController.Instance == null || PlayerController.Instance.IsDead)
            {
                currentState = EnemyState.Idle;
                return;
            }

            Vector3 targetPos = PlayerController.Instance.transform.position;
            float distX = targetPos.x - transform.position.x;
            float distZ = targetPos.z - transform.position.z;

            facingDirection = (distX > 0) ? 1.0f : -1.0f;
            transform.localScale = new Vector3(facingDirection, 1f, 1f);

            // Check if in attack range
            float rangeCheck = attackRange;
            if (enemyType == EnemyType.FinalBoss) rangeCheck = 2.2f;
            else if (enemyType == EnemyType.MiniBoss) rangeCheck = 1.8f;

            if (Mathf.Abs(distX) <= rangeCheck && Mathf.Abs(distZ) <= 1.0f)
            {
                if (cooldownTimer <= 0f)
                {
                    StartTelegraph();
                    return;
                }
            }

            // Move towards player
            Vector3 moveDir = new Vector3(Mathf.Sign(distX) * 0.8f, 0, Mathf.Sign(distZ) * 0.6f).normalized;
            transform.position += moveDir * moveSpeed * Time.deltaTime;

            if (visualPuppet != null) visualPuppet.AnimateWalk(true);
        }

        private void StartTelegraph()
        {
            currentState = EnemyState.Telegraph;
            stateTimer = (enemyType == EnemyType.FinalBoss) ? 0.45f : 0.40f;

            if (visualPuppet != null)
            {
                visualPuppet.AnimateWalk(false);
                visualPuppet.SetExpression(FaceExpression.Angry);
            }

            // Telegraph comic exclamation
            if (ComicPopups.Instance != null)
            {
                ComicPopups.Instance.SpawnComicText(transform.position + Vector3.up * 1.5f, "!", Color.yellow);
            }
        }

        private void HandleTelegraph()
        {
            stateTimer -= Time.deltaTime;

            if (PlayerController.Instance != null)
            {
                float distX = PlayerController.Instance.transform.position.x - transform.position.x;
                facingDirection = (distX > 0) ? 1.0f : -1.0f;
                transform.localScale = new Vector3(facingDirection, 1f, 1f);
            }

            // Telegraph slight shake/wobble
            float wobble = Mathf.Sin(Time.time * 40f) * 0.05f;
            transform.position += new Vector3(0, wobble * Time.deltaTime, 0);

            if (stateTimer <= 0f)
            {
                StartCoroutine(ExecuteAttack());
            }
        }

        private IEnumerator ExecuteAttack()
        {
            currentState = EnemyState.Attack;

            if (visualPuppet != null)
            {
                int punchType = (enemyType == EnemyType.FinalBoss && bossPhase == 3) ? 3 : Random.Range(1, 3);
                visualPuppet.TriggerPunch(punchType);
            }

            // Punch lunge forward into attack
            transform.position += new Vector3(facingDirection * 0.35f, 0, 0);

            if (SoundManager.Instance != null) SoundManager.Instance.PlayWhoosh();

            yield return new WaitForSeconds(0.10f);

            // Check hit against player
            if (PlayerController.Instance != null && !PlayerController.Instance.IsDead)
            {
                float dx = Mathf.Abs(PlayerController.Instance.transform.position.x - transform.position.x);
                float dz = Mathf.Abs(PlayerController.Instance.transform.position.z - transform.position.z);
                float dy = Mathf.Abs(PlayerController.Instance.transform.position.y - transform.position.y);

                float reachX = attackRange + (enemyType == EnemyType.FinalBoss ? 1.6f : (enemyType == EnemyType.MiniBoss ? 1.2f : 0.9f));
                float reachZ = (enemyType == EnemyType.FinalBoss ? 1.8f : 1.3f);

                if (dx <= reachX && dz <= reachZ && dy <= 2.0f)
                {
                    float knockDir = (PlayerController.Instance.transform.position.x - transform.position.x > 0) ? 1f : -1f;
                    CombatSystem.Instance.RegisterEnemyHit(PlayerController.Instance, attackDamage, knockDir);
                }
            }

            yield return new WaitForSeconds(0.25f);

            cooldownTimer = attackCooldown;
            currentState = EnemyState.Retreat;
            stateTimer = 0.8f;
        }

        private void HandleRetreat()
        {
            stateTimer -= Time.deltaTime;

            if (PlayerController.Instance != null)
            {
                // Step back slightly
                float retreatDir = (transform.position.x > PlayerController.Instance.transform.position.x) ? 1.0f : -1.0f;
                transform.position += new Vector3(retreatDir * (moveSpeed * 0.6f) * Time.deltaTime, 0, 0);
            }

            if (stateTimer <= 0f)
            {
                currentState = EnemyState.Approach;
                if (visualPuppet != null) visualPuppet.SetExpression(FaceExpression.Normal);
            }
        }

        public void TakeDamage(float damage, float knockbackDir, bool isHeavy, bool isSpecial)
        {
            if (IsDead) return;

            currentHealth = Mathf.Max(0f, currentHealth - damage);

            bool isBoss = (enemyType == EnemyType.MiniBoss || enemyType == EnemyType.FinalBoss);
            if (isBoss && UIManager.Instance != null)
            {
                UIManager.Instance.UpdateBossHealth(currentHealth, maxHealth);
            }

            if (visualPuppet != null)
            {
                visualPuppet.SetExpression(FaceExpression.Hurt);
            }

            // Knockback impulse
            float force = isSpecial ? 2.5f : (isHeavy ? 1.6f : 0.8f);
            transform.position += new Vector3(knockbackDir * force, 0.2f, 0);

            if (currentHealth <= 0f)
            {
                if (enemyType == EnemyType.FinalBoss && bossPhase < 3)
                {
                    AdvanceBossPhase();
                }
                else
                {
                    Die(knockbackDir);
                }
            }
            else
            {
                StartCoroutine(HitStunRoutine(isHeavy ? 0.35f : 0.2f));
            }
        }

        private void AdvanceBossPhase()
        {
            bossPhase++;

            int playerRank = (ProgressionSystem.Instance != null) ? ProgressionSystem.Instance.currentLevel : 1;
            float rankBonus = (playerRank - 1) * 0.15f;
            float stageScaling = 1.0f;
            if (LevelManager.Instance != null)
            {
                stageScaling = 1.0f + (LevelManager.Instance.currentStage - 1) * 0.30f + rankBonus;
            }
            float diffMult = 1.0f;
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.Difficulty == GameDifficulty.Easy) diffMult = 0.8f;
                else if (GameManager.Instance.Difficulty == GameDifficulty.Hard) diffMult = 1.3f;
            }
            float totalDmgMult = stageScaling * diffMult;

            if (bossPhase == 2)
            {
                maxHealth = 110f;
                currentHealth = maxHealth;
                moveSpeed = 5.0f;
                attackDamage = Mathf.Round(28f * totalDmgMult);
                attackCooldown = 0.9f;
                telegraphDuration = 0.40f;
                if (ComicPopups.Instance != null)
                {
                    ComicPopups.Instance.SpawnComicText(transform.position, "PHASE 2: SPEED RUSH!", Color.red);
                }
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowAnnouncement("RIVAL ENTERED PHASE 2! ATTACK DAMAGE UP!");
                }
                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.SpawnHealthPickup(new Vector3(Random.Range(-2.2f, 2.2f), 0.45f, Random.Range(-1.0f, 1.0f)), 40f);
                }
            }
            else if (bossPhase == 3)
            {
                maxHealth = 130f;
                currentHealth = maxHealth;
                moveSpeed = 4.6f;
                attackDamage = Mathf.Round(38f * totalDmgMult);
                attackCooldown = 1.0f;
                telegraphDuration = 0.50f;
                transform.localScale = transform.localScale * 1.25f; // Giant enraged caricature!
                if (ComicPopups.Instance != null)
                {
                    ComicPopups.Instance.SpawnComicText(transform.position, "PHASE 3: ENRAGED!", new Color(1f, 0.2f, 0.8f));
                }
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowAnnouncement("RIVAL FINAL STAND (PHASE 3)! MAXIMUM DAMAGE!");
                }
                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.SpawnHealthPickup(new Vector3(Random.Range(-2.2f, 2.2f), 0.45f, Random.Range(-1.0f, 1.0f)), 40f);
                }
            }

            if (UIManager.Instance != null)
            {
                string phaseTitle = $"{enemyName} - Phase {bossPhase} of 3";
                UIManager.Instance.ShowBossHealth(phaseTitle, currentHealth, maxHealth);
            }
        }

        private IEnumerator HitStunRoutine(float duration)
        {
            currentState = EnemyState.HitStun;
            yield return new WaitForSeconds(duration);
            if (!IsDead)
            {
                currentState = EnemyState.Approach;
                if (visualPuppet != null) visualPuppet.SetExpression(FaceExpression.Normal);
            }
        }

        private void Die(float knockbackDir)
        {
            IsDead = true;
            currentState = EnemyState.KnockedOut;

            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            if (visualPuppet != null)
            {
                visualPuppet.SetExpression(FaceExpression.Dizzy);
            }

            // Comedic defeat effect
            if (ComicPopups.Instance != null)
            {
                ComicPopups.Instance.SpawnDefeatPoof(transform.position);
                ComicPopups.Instance.SpawnComicText(transform.position, "KNOCKOUT!", Color.red);
            }

            if (enemyType == EnemyType.FinalBoss && UIManager.Instance != null)
            {
                UIManager.Instance.ShowAnnouncement("FINAL BOSS KNOCKED OUT!!");
            }

            // Drop Coins & XP
            int coinReward = (enemyType == EnemyType.FinalBoss) ? 300 : (enemyType == EnemyType.MiniBoss ? 100 : 20);
            int xpReward = (enemyType == EnemyType.FinalBoss) ? 500 : (enemyType == EnemyType.MiniBoss ? 150 : 30);
            if (ProgressionSystem.Instance != null)
            {
                ProgressionSystem.Instance.AddCoins(coinReward);
                ProgressionSystem.Instance.AddXP(xpReward);
            }

            // Notify LevelManager
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.OnEnemyDefeated(this);
            }

            // Dramatic comedic fly-off arc
            StartCoroutine(ComedicFlyOff(knockbackDir));
        }

        private IEnumerator ComedicFlyOff(float dir)
        {
            float elapsed = 0f;
            float duration = 1.2f;
            Vector3 start = transform.position;

            bool isBoss = (enemyType == EnemyType.MiniBoss || enemyType == EnemyType.FinalBoss);
            if (isBoss)
            {
                // Slow motion final blow!
                Time.timeScale = 0.15f;
                yield return new WaitForSecondsRealtime(1.2f);
                Time.timeScale = 1.0f;
            }

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                // Parabolic spinning arc off screen
                transform.position = start + new Vector3(dir * t * 18f, Mathf.Sin(t * Mathf.PI) * 7f, 0);
                transform.Rotate(0, 0, dir * 720f * Time.deltaTime);
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
