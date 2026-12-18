using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MugshotMayhem
{
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Progression Level")]
        public int characterLevel = 1; // 1 = Rookie, 2 = Fighter, 3 = Legend

        [Header("Movement Settings")]
        public float walkSpeed = 6.0f;
        public float depthSpeed = 4.0f;
        public float dashSpeed = 14.0f;
        public float dashDuration = 0.25f;
        public float dashCooldown = 0.8f;
        public float jumpForce = 11.0f;
        public float gravity = -28.0f;

        [Header("Arena Limits")]
        public float minX = -18.0f;
        public float maxX = 18.0f;
        public float minZ = -2.0f;
        public float maxZ = 2.0f;

        [Header("Combat Stats")]
        public float currentHealth;
        public float maxHealth = 100.0f;
        public float specialMeter = 0.0f;
        public const float MAX_SPECIAL_METER = 100.0f;

        [Header("State Flags")]
        public bool IsGrounded { get; private set; } = true;
        public bool IsAttacking { get; private set; } = false;
        public bool IsBlocking { get; private set; } = false;
        public bool IsDashing { get; private set; } = false;
        public bool IsDead { get; private set; } = false;
        public bool IsInvulnerable { get; private set; } = false;

        private float verticalVelocity = 0f;
        private float dashTimer = 0f;
        private float dashCooldownTimer = 0f;
        private int comboStep = 0;
        private float comboWindowTimer = 0f;
        private float attackCooldownTimer = 0f;

        private Vector2 virtualMoveInput = Vector2.zero;
        private float facingDirection = 1.0f; // 1 = right, -1 = left

        private VisualCharacter visualPuppet;
        private CharacterController controller;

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
            controller = GetComponent<CharacterController>();
            visualPuppet = GetComponent<VisualCharacter>();

            RefreshProgressionLevel();
            currentHealth = maxHealth;

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdatePlayerHealth(currentHealth, maxHealth);
                UIManager.Instance.UpdateSpecialMeter(specialMeter, MAX_SPECIAL_METER);
            }
        }

        public void RefreshProgressionLevel()
        {
            if (ProgressionSystem.Instance != null)
            {
                characterLevel = ProgressionSystem.Instance.currentLevel;
                maxHealth = ProgressionSystem.Instance.GetMaxHP();
            }
            else
            {
                characterLevel = 1;
                maxHealth = 100f;
            }

            if (visualPuppet != null)
            {
                visualPuppet.SetupCharacter(true, false, characterLevel);
            }
        }

        private void Update()
        {
            if (IsDead || GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing) return;

            HandleTimers();
            HandleInput();
            HandleMovement();
        }

        private void HandleTimers()
        {
            if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;
            if (attackCooldownTimer > 0f) attackCooldownTimer -= Time.deltaTime;

            if (comboWindowTimer > 0f)
            {
                comboWindowTimer -= Time.deltaTime;
                if (comboWindowTimer <= 0f)
                {
                    comboStep = 0;
                }
            }

            if (IsDashing)
            {
                dashTimer -= Time.deltaTime;
                if (dashTimer <= 0f)
                {
                    IsDashing = false;
                    IsInvulnerable = false;
                }
            }
        }

        private void HandleInput()
        {
            // Keyboard Controls
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            // Combine with virtual stick if active
            if (virtualMoveInput.sqrMagnitude > 0.05f)
            {
                h = virtualMoveInput.x;
                v = virtualMoveInput.y;
            }

            // Facing direction
            if (h > 0.1f) facingDirection = 1.0f;
            else if (h < -0.1f) facingDirection = -1.0f;

            transform.localScale = new Vector3(facingDirection, 1f, 1f);

            // Jump
            if (Input.GetKeyDown(KeyCode.Space) && IsGrounded && !IsAttacking && !IsBlocking)
            {
                Jump();
            }

            bool mousePunch = Input.GetMouseButtonDown(0);
            bool mouseHeavy = Input.GetMouseButtonDown(1);
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                mousePunch = false;
                mouseHeavy = false;
            }

            // Light Attack
            if ((Input.GetKeyDown(KeyCode.J) || mousePunch) && !IsAttacking && !IsBlocking)
            {
                DoLightAttack();
            }

            // Heavy Attack
            if ((Input.GetKeyDown(KeyCode.K) || mouseHeavy) && !IsAttacking && !IsBlocking)
            {
                DoHeavyAttack();
            }

            // Block (Level 2+)
            if (characterLevel >= 2)
            {
                if (Input.GetKey(KeyCode.L) || Input.GetKey(KeyCode.C))
                {
                    IsBlocking = true;
                }
                else if (Input.GetKeyUp(KeyCode.L) || Input.GetKeyUp(KeyCode.C))
                {
                    IsBlocking = false;
                }

                // Dash (Level 2+)
                if (Input.GetKeyDown(KeyCode.LeftShift) && dashCooldownTimer <= 0f && !IsDashing)
                {
                    DoDash();
                }

                // Special Move (Level 2+)
                if ((Input.GetKeyDown(KeyCode.U) || Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.E)) && specialMeter >= MAX_SPECIAL_METER && !IsAttacking)
                {
                    DoSpecialAttack();
                }
            }
        }

        private void HandleMovement()
        {
            Vector3 move = Vector3.zero;

            if (IsDashing)
            {
                move = new Vector3(facingDirection * dashSpeed, 0, 0);
            }
            else if (!IsAttacking && !IsBlocking)
            {
                float h = Input.GetAxisRaw("Horizontal");
                float v = Input.GetAxisRaw("Vertical");
                if (virtualMoveInput.sqrMagnitude > 0.05f)
                {
                    h = virtualMoveInput.x;
                    v = virtualMoveInput.y;
                }

                move = new Vector3(h * walkSpeed, 0, v * depthSpeed);

                bool isMoving = (Mathf.Abs(h) > 0.1f || Mathf.Abs(v) > 0.1f);
                if (visualPuppet != null) visualPuppet.AnimateWalk(isMoving);
            }
            else
            {
                if (visualPuppet != null) visualPuppet.AnimateWalk(false);
            }

            // Gravity & Vertical Movement ALWAYS apply, even while punching or blocking!
            if (!IsGrounded)
            {
                verticalVelocity += gravity * Time.deltaTime;
            }
            move.y = verticalVelocity;

            if (controller != null && controller.enabled)
            {
                controller.Move(move * Time.deltaTime);
                IsGrounded = controller.isGrounded;
                if (IsGrounded && verticalVelocity < 0f) verticalVelocity = -1f;
                if (transform.position.y < 0f)
                {
                    transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                    verticalVelocity = 0f;
                    IsGrounded = true;
                }
            }
            else
            {
                transform.position += move * Time.deltaTime;
                if (transform.position.y <= 0f)
                {
                    transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                    verticalVelocity = 0f;
                    IsGrounded = true;
                }
                else
                {
                    IsGrounded = false;
                }
            }

            // Clamp inside Arena bounds
            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
            if (pos.y < 0f) { pos.y = 0f; verticalVelocity = 0f; IsGrounded = true; }
            transform.position = pos;
        }

        public void Jump()
        {
            verticalVelocity = jumpForce;
            IsGrounded = false;
            if (SoundManager.Instance != null) SoundManager.Instance.PlayWhoosh();
        }

        public void DoLightAttack()
        {
            if (attackCooldownTimer > 0f) return;

            IsAttacking = true;
            attackCooldownTimer = 0.22f;

            comboStep++;
            if (characterLevel == 1)
            {
                if (comboStep > 2) comboStep = 1;
            }
            else
            {
                if (comboStep > 3) comboStep = 1;
            }

            comboWindowTimer = 0.65f;

            if (visualPuppet != null)
            {
                visualPuppet.TriggerPunch(comboStep % 2 == 1 ? 1 : 2);
            }

            if (SoundManager.Instance != null) SoundManager.Instance.PlayWhoosh();

            float damage = (comboStep == 3) ? 20.0f : (10.0f + comboStep * 2.0f);
            ExecuteHitScan(damage, false, false, 1.8f);

            StartCoroutine(ResetAttackState(0.20f));
        }

        public void DoHeavyAttack()
        {
            if (attackCooldownTimer > 0f) return;

            IsAttacking = true;
            attackCooldownTimer = 0.5f;

            if (visualPuppet != null)
            {
                visualPuppet.TriggerPunch(3); // Kick / heavy
            }

            if (SoundManager.Instance != null) SoundManager.Instance.PlayWhoosh();

            ExecuteHitScan(28.0f, true, false, 2.2f);

            StartCoroutine(ResetAttackState(0.40f));
        }

        public void DoDash()
        {
            IsDashing = true;
            IsInvulnerable = true;
            dashTimer = dashDuration;
            dashCooldownTimer = dashCooldown;

            if (SoundManager.Instance != null) SoundManager.Instance.PlayWhoosh();
            if (ComicPopups.Instance != null)
            {
                ComicPopups.Instance.SpawnComicText(transform.position, "SWOOSH!", Color.yellow);
            }
        }

        public void DoSpecialAttack()
        {
            specialMeter = 0f;
            if (UIManager.Instance != null) UIManager.Instance.UpdateSpecialMeter(specialMeter, MAX_SPECIAL_METER);

            IsAttacking = true;
            attackCooldownTimer = 1.0f;

            if (characterLevel == 3) // Legend Finisher!
            {
                StartCoroutine(ExecuteLegendFinisher());
            }
            else // Fighter Special Flurry
            {
                StartCoroutine(ExecuteSpecialFlurry());
            }
        }

        private IEnumerator ExecuteSpecialFlurry()
        {
            if (visualPuppet != null) visualPuppet.SetExpression(FaceExpression.Angry);

            for (int i = 0; i < 5; i++)
            {
                if (visualPuppet != null) visualPuppet.TriggerPunch((i % 2) + 1);
                ExecuteHitScan(15.0f, false, true, 1.8f);
                yield return new WaitForSeconds(0.08f);
            }

            ExecuteHitScan(35.0f, true, true, 2.0f);
            IsAttacking = false;
            if (visualPuppet != null) visualPuppet.ResetGlovePositions();
        }

        private IEnumerator ExecuteLegendFinisher()
        {
            if (visualPuppet != null) visualPuppet.SetExpression(FaceExpression.Victory);

            if (CameraFollow.Instance != null) CameraFollow.Instance.TriggerHitZoom();

            if (ComicPopups.Instance != null)
            {
                ComicPopups.Instance.SpawnComicText(transform.position, "MEGATON CRUSHER!!", new Color(1f, 0.84f, 0f));
            }

            yield return new WaitForSeconds(0.15f);

            // Megaton jump & slam
            for (int i = 0; i < 3; i++)
            {
                if (visualPuppet != null) visualPuppet.TriggerPunch(i + 1);
                yield return new WaitForSeconds(0.06f);
            }

            ExecuteHitScan(120.0f, true, true, 2.8f);

            IsAttacking = false;
            if (visualPuppet != null) visualPuppet.ResetGlovePositions();
        }

        private void ExecuteHitScan(float damage, bool isHeavy, bool isSpecial, float range)
        {
            HashSet<EnemyAI> hitEnemies = new HashSet<EnemyAI>();

            // 1. Direct proximity check against active enemies in LevelManager
            if (LevelManager.Instance != null && LevelManager.Instance.activeEnemies != null)
            {
                for (int i = LevelManager.Instance.activeEnemies.Count - 1; i >= 0; i--)
                {
                    EnemyAI enemy = LevelManager.Instance.activeEnemies[i];
                    if (enemy == null || enemy.IsDead) continue;

                    float dx = (enemy.transform.position.x - transform.position.x) * facingDirection;
                    float dz = Mathf.Abs(enemy.transform.position.z - transform.position.z);
                    float dy = Mathf.Abs(enemy.transform.position.y - transform.position.y);

                    if (dx >= -0.5f && dx <= (range + 0.35f) && dz <= 1.8f && dy <= 2.5f)
                    {
                        hitEnemies.Add(enemy);
                        CombatSystem.Instance.RegisterPlayerHit(enemy, damage, isHeavy, isSpecial);
                    }
                }
            }

            // 2. Physics sphere overlap check for any additional enemy colliders
            Vector3 hitCenter = transform.position + new Vector3(facingDirection * (range * 0.5f), 0.9f, 0);
            Collider[] colliders = Physics.OverlapSphere(hitCenter, range * 0.9f);

            foreach (var col in colliders)
            {
                EnemyAI enemy = col.GetComponent<EnemyAI>() ?? col.GetComponentInParent<EnemyAI>();
                if (enemy != null && !enemy.IsDead && !hitEnemies.Contains(enemy))
                {
                    if (Mathf.Abs(enemy.transform.position.z - transform.position.z) <= 1.8f)
                    {
                        hitEnemies.Add(enemy);
                        CombatSystem.Instance.RegisterPlayerHit(enemy, damage, isHeavy, isSpecial);
                    }
                }
            }
        }

        private IEnumerator ResetAttackState(float delay)
        {
            yield return new WaitForSeconds(delay);
            IsAttacking = false;
            if (visualPuppet != null) visualPuppet.ResetGlovePositions();
        }

        public void TakeDamage(float amount, float knockbackDir)
        {
            if (IsDead || IsInvulnerable) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdatePlayerHealth(currentHealth, maxHealth);
            }

            if (visualPuppet != null)
            {
                visualPuppet.SetExpression(FaceExpression.Hurt);
            }

            // Horizontal Knockback ONLY (keep player grounded, never lift into air)
            transform.position += new Vector3(knockbackDir * 0.4f, 0f, 0f);
            if (transform.position.y < 0f)
            {
                transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                verticalVelocity = 0f;
                IsGrounded = true;
            }

            if (currentHealth <= 0f)
            {
                Die();
            }
            else
            {
                StartCoroutine(RecoverFromHit());
            }
        }

        private IEnumerator RecoverFromHit()
        {
            yield return new WaitForSeconds(0.35f);
            if (!IsDead && visualPuppet != null)
            {
                visualPuppet.SetExpression(FaceExpression.Normal);
            }
        }

        private void Die()
        {
            IsDead = true;
            if (visualPuppet != null)
            {
                visualPuppet.SetExpression(FaceExpression.Dizzy);
            }

            if (ComicPopups.Instance != null)
            {
                ComicPopups.Instance.SpawnComicText(transform.position, "KNOCKOUT!", Color.red);
                ComicPopups.Instance.SpawnDefeatPoof(transform.position);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPlayerDefeated();
            }
        }

        public void AddSpecialMeter(float amount)
        {
            specialMeter = Mathf.Min(MAX_SPECIAL_METER, specialMeter + amount);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateSpecialMeter(specialMeter, MAX_SPECIAL_METER);
            }
        }

        public void Respawn()
        {
            IsDead = false;
            IsAttacking = false;
            IsBlocking = false;
            IsDashing = false;
            IsInvulnerable = false;
            verticalVelocity = 0f;
            currentHealth = maxHealth;

            if (visualPuppet != null)
            {
                visualPuppet.ResetGlovePositions();
                visualPuppet.SetExpression(FaceExpression.Normal);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdatePlayerHealth(currentHealth, maxHealth);
                UIManager.Instance.UpdateSpecialMeter(specialMeter, MAX_SPECIAL_METER);
            }
        }

        public void Heal(float amount)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdatePlayerHealth(currentHealth, maxHealth);
            }
        }

        // Mobile touch controls interface
        public void SetVirtualMove(Vector2 input) { virtualMoveInput = input; }
        public void SetVirtualBlock(bool blocking) { IsBlocking = blocking; }
    }
}
