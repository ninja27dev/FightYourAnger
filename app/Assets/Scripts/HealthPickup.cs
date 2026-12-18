using UnityEngine;

namespace MugshotMayhem
{
    public class HealthPickup : MonoBehaviour
    {
        public float healAmount = 40f;
        private float initialY;
        private float bobTimer;
        private bool collected = false;

        private void Start()
        {
            initialY = transform.position.y;
            bobTimer = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (collected) return;

            // Gentle floating bob
            float yOffset = Mathf.Sin((Time.time * 4f) + bobTimer) * 0.10f;
            Vector3 pos = transform.position;
            pos.y = initialY + yOffset;
            transform.position = pos;

            // Smooth 3D rotation
            transform.Rotate(Vector3.up, 65f * Time.deltaTime, Space.World);

            // Proximity pickup detection (100% reliable)
            if (PlayerController.Instance != null && !PlayerController.Instance.IsDead)
            {
                float dist = Vector3.Distance(transform.position, PlayerController.Instance.transform.position);
                if (dist <= 1.45f)
                {
                    Collect();
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected) return;
            if (other.GetComponent<PlayerController>() != null || other.CompareTag("Player") ||
                (PlayerController.Instance != null && other.transform.IsChildOf(PlayerController.Instance.transform)))
            {
                Collect();
            }
        }

        public void Collect()
        {
            if (collected) return;
            collected = true;

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.Heal(healAmount);
            }

            if (ComicPopups.Instance != null)
            {
                ComicPopups.Instance.SpawnComicText(transform.position + Vector3.up * 0.6f, $"+{Mathf.RoundToInt(healAmount)} HP!", new Color(0.2f, 0.95f, 0.35f));
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayCheer();
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowAnnouncement("❤️ HEALTH RESTORED! +" + Mathf.RoundToInt(healAmount) + " HP", new Color(0.2f, 0.95f, 0.35f));
            }

            if (ProgressionSystem.Instance != null)
            {
                ProgressionSystem.Instance.AddCoins(5);
            }

            Destroy(gameObject);
        }

        public static HealthPickup Create(Vector3 position, float healAmount = 40f)
        {
            GameObject itemObj = new GameObject("HealthPickup_Medkit");
            itemObj.transform.position = new Vector3(position.x, 0.45f, position.z);

            // Trigger collider for physics interaction
            SphereCollider col = itemObj.AddComponent<SphereCollider>();
            col.radius = 0.9f;
            col.isTrigger = true;

            // HealthPickup component
            HealthPickup pickup = itemObj.AddComponent<HealthPickup>();
            pickup.healAmount = healAmount;

            // Visual container
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(itemObj.transform, false);

            Shader spriteShader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            Shader stdShader = Shader.Find("Standard") ?? spriteShader;

            // 1. Red Medkit Case (Cube)
            GameObject caseObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            caseObj.name = "MedkitCase";
            caseObj.transform.SetParent(visual.transform, false);
            caseObj.transform.localScale = new Vector3(0.65f, 0.42f, 0.32f);
            caseObj.transform.localPosition = Vector3.zero;
            Object.Destroy(caseObj.GetComponent<Collider>());

            Renderer caseRen = caseObj.GetComponent<Renderer>();
            Material caseMat = new Material(stdShader);
            caseMat.color = new Color(0.92f, 0.15f, 0.15f); // Bright emergency red
            caseRen.material = caseMat;

            // 2. White Cross Horizontal Bar
            GameObject crossH = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crossH.name = "CrossH";
            crossH.transform.SetParent(visual.transform, false);
            crossH.transform.localScale = new Vector3(0.42f, 0.14f, 0.35f);
            crossH.transform.localPosition = Vector3.zero;
            Object.Destroy(crossH.GetComponent<Collider>());

            Renderer hRen = crossH.GetComponent<Renderer>();
            Material hMat = new Material(stdShader);
            hMat.color = Color.white;
            hRen.material = hMat;

            // 3. White Cross Vertical Bar
            GameObject crossV = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crossV.name = "CrossV";
            crossV.transform.SetParent(visual.transform, false);
            crossV.transform.localScale = new Vector3(0.14f, 0.36f, 0.35f);
            crossV.transform.localPosition = Vector3.zero;
            Object.Destroy(crossV.GetComponent<Collider>());

            Renderer vRen = crossV.GetComponent<Renderer>();
            Material vMat = new Material(stdShader);
            vMat.color = Color.white;
            vRen.material = vMat;

            // 4. Subtle green glowing light
            GameObject lightObj = new GameObject("PickupGlow");
            lightObj.transform.SetParent(itemObj.transform, false);
            lightObj.transform.localPosition = new Vector3(0, 0.25f, 0);
            Light pLight = lightObj.AddComponent<Light>();
            pLight.type = LightType.Point;
            pLight.color = new Color(0.3f, 1.0f, 0.45f);
            pLight.range = 3.0f;
            pLight.intensity = 1.4f;

            return pickup;
        }
    }
}
