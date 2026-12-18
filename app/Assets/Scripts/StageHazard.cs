using System.Collections;
using UnityEngine;

namespace MugshotMayhem
{
    public enum HazardType
    {
        FallingAC,
        SteamVent,
        NeonWireZap
    }

    public class StageHazard : MonoBehaviour
    {
        public HazardType hazardType = HazardType.FallingAC;
        public float damage = 15.0f;
        public float triggerInterval = 5.0f;
        public GameObject warningIndicator;

        private float timer = 0f;
        private bool isTriggering = false;

        private void Start()
        {
            timer = Random.Range(1.0f, triggerInterval);
            if (warningIndicator != null) warningIndicator.SetActive(false);
        }

        private void Update()
        {
            if (GameManager.Instance.IsPaused || isTriggering) return;

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                StartCoroutine(TriggerHazardSequence());
            }
        }

        private IEnumerator TriggerHazardSequence()
        {
            isTriggering = true;

            // 1. Show warning indicator / blinking comic text
            if (warningIndicator != null) warningIndicator.SetActive(true);
            if (ComicPopups.Instance != null)
            {
                ComicPopups.Instance.SpawnComicText(transform.position + Vector3.up * 1.5f, "LOOK OUT!", Color.yellow);
            }

            yield return new WaitForSeconds(1.2f);

            // 2. Trigger hazard
            if (hazardType == HazardType.FallingAC)
            {
                if (SoundManager.Instance != null) SoundManager.Instance.PlayBonk();
                if (CameraFollow.Instance != null) CameraFollow.Instance.TriggerShake(0.3f, 0.2f);
            }
            else if (hazardType == HazardType.SteamVent)
            {
                if (SoundManager.Instance != null) SoundManager.Instance.PlayWhoosh();
            }

            // Check hit in zone
            Collider[] hits = Physics.OverlapSphere(transform.position, 1.4f);
            foreach (var col in hits)
            {
                PlayerController player = col.GetComponent<PlayerController>();
                if (player != null && !player.IsInvulnerable)
                {
                    player.TakeDamage(damage, (player.transform.position.x - transform.position.x > 0) ? 1f : -1f);
                }

                EnemyAI enemy = col.GetComponent<EnemyAI>();
                if (enemy != null && !enemy.IsDead)
                {
                    enemy.TakeDamage(damage, (enemy.transform.position.x - transform.position.x > 0) ? 1f : -1f, true, false);
                }
            }

            if (warningIndicator != null) warningIndicator.SetActive(false);

            yield return new WaitForSeconds(0.5f);
            timer = triggerInterval;
            isTriggering = false;
        }
    }
}
