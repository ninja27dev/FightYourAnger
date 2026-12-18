using System.Collections;
using UnityEngine;

namespace MugshotMayhem
{
    public class CombatSystem : MonoBehaviour
    {
        public static CombatSystem Instance { get; private set; }

        [Header("Combo System")]
        public int currentCombo = 0;
        public float comboResetTimer = 0f;
        public const float COMBO_TIMEOUT = 2.2f;

        [Header("Hit Stop")]
        private bool isHitStopping = false;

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

        private void Update()
        {
            if (currentCombo > 0)
            {
                comboResetTimer -= Time.deltaTime;
                if (comboResetTimer <= 0f)
                {
                    ResetCombo();
                }
            }
        }

        public void RegisterPlayerHit(EnemyAI enemy, float damage, bool isHeavy, bool isSpecial)
        {
            if (enemy == null || enemy.IsDead) return;

            currentCombo++;
            comboResetTimer = COMBO_TIMEOUT;

            // Update UI combo display
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateCombo(currentCombo);
            }

            // Gain special meter
            if (PlayerController.Instance != null)
            {
                float meterGain = isHeavy ? 20f : 12f;
                if (PlayerController.Instance.characterLevel == 3) meterGain *= 1.5f; // Legend perk
                PlayerController.Instance.AddSpecialMeter(meterGain);
            }

            // Sound
            if (SoundManager.Instance != null)
            {
                if (isHeavy || isSpecial) SoundManager.Instance.PlayHeavyHit();
                else SoundManager.Instance.PlayPunch();
            }

            // Visual Comic Text Popups
            string popupWord = null;
            if (isSpecial) popupWord = "KAPOW!";
            else if (isHeavy) popupWord = "WHAM!";
            else if (currentCombo >= 5) popupWord = "MEGA BONK!";
            else popupWord = (currentCombo % 2 == 0) ? "POW!" : "BONK!";

            if (ComicPopups.Instance != null)
            {
                ComicPopups.Instance.SpawnComicText(enemy.transform.position, popupWord);
            }

            // Hit stop & screen shake
            float stopDuration = isSpecial ? 0.22f : (isHeavy ? 0.12f : 0.05f);
            DoHitStop(stopDuration);

            float shakeMagnitude = isSpecial ? 0.5f : (isHeavy ? 0.35f : 0.18f);
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.TriggerShake(shakeMagnitude, 0.2f);
                if (isHeavy || isSpecial) CameraFollow.Instance.TriggerHitZoom();
            }

            // Apply damage to enemy
            enemy.TakeDamage(damage, (enemy.transform.position.x - PlayerController.Instance.transform.position.x) > 0 ? 1f : -1f, isHeavy, isSpecial);
        }

        public void RegisterEnemyHit(PlayerController player, float damage, float knockbackDir)
        {
            if (player == null || player.IsDead) return;

            // Apply difficulty scaling
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.Difficulty == GameDifficulty.Easy) damage *= 0.75f;
                else if (GameManager.Instance.Difficulty == GameDifficulty.Hard) damage *= 1.35f;
            }

            // Check if player is blocking
            if (player.IsBlocking)
            {
                damage *= 0.25f; // 75% damage reduction (chip damage)
                if (ComicPopups.Instance != null)
                {
                    ComicPopups.Instance.SpawnComicText(player.transform.position, "BLOCKED!", Color.cyan);
                }
                if (SoundManager.Instance != null) SoundManager.Instance.PlayBonk();
                player.TakeDamage(damage, knockbackDir * 0.25f);
                return;
            }

            // Interrupt player combo
            ResetCombo();

            if (SoundManager.Instance != null) SoundManager.Instance.PlayPunch();
            if (ComicPopups.Instance != null)
            {
                ComicPopups.Instance.SpawnComicText(player.transform.position, "OOF!", Color.red);
            }

            DoHitStop(0.08f);
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.TriggerShake(0.25f, 0.15f);
            }

            player.TakeDamage(damage, knockbackDir);
        }

        public void ResetCombo()
        {
            currentCombo = 0;
            comboResetTimer = 0f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateCombo(0);
            }
        }

        public void DoHitStop(float duration)
        {
            if (!isHitStopping)
            {
                StartCoroutine(HitStopRoutine(duration));
            }
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            isHitStopping = true;
            float prevScale = Time.timeScale;
            Time.timeScale = 0.02f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = prevScale;
            isHitStopping = false;
        }
    }
}
