using UnityEngine;

namespace MugshotMayhem
{
    public class VisualCharacter : MonoBehaviour
    {
        [Header("Character Identity")]
        public bool isPlayer = false;
        public bool isBoss = false;
        public int characterLevel = 1; // 1 = Rookie, 2 = Fighter, 3 = Legend

        [Header("Renderers")]
        public GameObject headQuad;
        public Renderer headRenderer;
        public Renderer torsoRenderer;
        public Renderer leftGloveRenderer;
        public Renderer rightGloveRenderer;
        public Renderer leftFootRenderer;
        public Renderer rightFootRenderer;
        public GameObject shadowBlob;
        public GameObject goldenAuraObj;

        private Material headMat;
        private Material torsoMat;
        private Material gloveMat;
        private Material pantsMat;

        private FaceExpression currentExpression = FaceExpression.Normal;
        private Texture2D baseFaceTexture;

        // Punch / animation transforms
        private Vector3 leftGloveRestPos = new Vector3(-0.35f, 0.9f, -0.1f);
        private Vector3 rightGloveRestPos = new Vector3(0.35f, 0.9f, -0.1f);
        private Vector3 leftFootRestPos = new Vector3(-0.2f, 0.2f, 0f);
        private Vector3 rightFootRestPos = new Vector3(0.2f, 0.2f, 0f);

        private float walkCycle = 0f;
        private float punchProgress = 0f;
        private int punchArm = 0; // 0 = none, 1 = left, 2 = right, 3 = kick

        public void SetupCharacter(bool player, bool boss, int level)
        {
            isPlayer = player;
            isBoss = boss;
            characterLevel = level;

            BuildVisualHierarchy();
            ApplyOutfitColors();
            UpdateFaceTexture();
        }

        private void BuildVisualHierarchy()
        {
            // Clear existing children if any
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader == null) spriteShader = Shader.Find("Unlit/Texture");

            // 1. Shadow Blob
            shadowBlob = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadowBlob.name = "Shadow";
            shadowBlob.transform.SetParent(transform);
            shadowBlob.transform.localPosition = new Vector3(0, 0.02f, 0);
            shadowBlob.transform.localRotation = Quaternion.Euler(90, 0, 0);
            shadowBlob.transform.localScale = new Vector3(1.1f, 0.6f, 1f);
            Destroy(shadowBlob.GetComponent<Collider>());
            Material shadowMat = new Material(spriteShader);
            shadowMat.color = new Color(0, 0, 0, 0.35f);
            shadowBlob.GetComponent<MeshRenderer>().material = shadowMat;

            // 2. Torso (Capsule/Cube)
            GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Cube);
            torso.name = "Torso";
            torso.transform.SetParent(transform);
            torso.transform.localPosition = new Vector3(0, 0.9f, 0);
            torso.transform.localScale = new Vector3(0.6f, 0.75f, 0.35f);
            Destroy(torso.GetComponent<Collider>());
            torsoMat = new Material(Shader.Find("Standard") ?? spriteShader);
            torsoRenderer = torso.GetComponent<MeshRenderer>();
            torsoRenderer.material = torsoMat;

            // 3. Head Quad (Face Display)
            headQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            headQuad.name = "HeadFace";
            headQuad.transform.SetParent(transform);
            headQuad.transform.localPosition = new Vector3(0, 1.6f, -0.05f);
            headQuad.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
            Destroy(headQuad.GetComponent<Collider>());
            headMat = new Material(spriteShader);
            headRenderer = headQuad.GetComponent<MeshRenderer>();
            headRenderer.material = headMat;

            // 4. Gloves (Left & Right)
            GameObject leftGlove = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leftGlove.name = "LeftGlove";
            leftGlove.transform.SetParent(transform);
            leftGlove.transform.localPosition = leftGloveRestPos;
            leftGlove.transform.localScale = Vector3.one * 0.32f;
            Destroy(leftGlove.GetComponent<Collider>());
            gloveMat = new Material(Shader.Find("Standard") ?? spriteShader);
            leftGloveRenderer = leftGlove.GetComponent<MeshRenderer>();
            leftGloveRenderer.material = gloveMat;

            GameObject rightGlove = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rightGlove.name = "RightGlove";
            rightGlove.transform.SetParent(transform);
            rightGlove.transform.localPosition = rightGloveRestPos;
            rightGlove.transform.localScale = Vector3.one * 0.32f;
            Destroy(rightGlove.GetComponent<Collider>());
            rightGloveRenderer = rightGlove.GetComponent<MeshRenderer>();
            rightGloveRenderer.material = gloveMat;

            // 5. Feet (Left & Right)
            GameObject leftFoot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftFoot.name = "LeftFoot";
            leftFoot.transform.SetParent(transform);
            leftFoot.transform.localPosition = leftFootRestPos;
            leftFoot.transform.localScale = new Vector3(0.22f, 0.35f, 0.35f);
            Destroy(leftFoot.GetComponent<Collider>());
            pantsMat = new Material(Shader.Find("Standard") ?? spriteShader);
            leftFootRenderer = leftFoot.GetComponent<MeshRenderer>();
            leftFootRenderer.material = pantsMat;

            GameObject rightFoot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightFoot.name = "RightFoot";
            rightFoot.transform.SetParent(transform);
            rightFoot.transform.localPosition = rightFootRestPos;
            rightFoot.transform.localScale = new Vector3(0.22f, 0.35f, 0.35f);
            Destroy(rightFoot.GetComponent<Collider>());
            rightFootRenderer = rightFoot.GetComponent<MeshRenderer>();
            rightFootRenderer.material = pantsMat;

            // 6. Golden Aura for Legend Rank
            goldenAuraObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            goldenAuraObj.name = "GoldenAura";
            goldenAuraObj.transform.SetParent(transform);
            goldenAuraObj.transform.localPosition = new Vector3(0, 1.1f, 0.15f);
            goldenAuraObj.transform.localScale = new Vector3(1.8f, 2.4f, 1f);
            Destroy(goldenAuraObj.GetComponent<Collider>());
            Material auraMat = new Material(spriteShader);
            auraMat.color = new Color(1f, 0.85f, 0.1f, 0.45f);
            goldenAuraObj.GetComponent<MeshRenderer>().material = auraMat;
            goldenAuraObj.SetActive(false);
        }

        public void ApplyOutfitColors()
        {
            if (isPlayer)
            {
                if (characterLevel == 1) // Rookie: Classic white tank & blue shorts
                {
                    torsoMat.color = new Color(0.95f, 0.95f, 0.95f);
                    pantsMat.color = new Color(0.15f, 0.35f, 0.85f);
                    gloveMat.color = new Color(0.85f, 0.2f, 0.2f);
                    if (goldenAuraObj != null) goldenAuraObj.SetActive(false);
                }
                else if (characterLevel == 2) // Fighter: Red & black combat gear
                {
                    torsoMat.color = new Color(0.85f, 0.1f, 0.1f);
                    pantsMat.color = new Color(0.12f, 0.12f, 0.12f);
                    gloveMat.color = new Color(0.95f, 0.5f, 0.1f);
                    if (goldenAuraObj != null) goldenAuraObj.SetActive(false);
                }
                else // Legend: Brilliant gold outfit & radiant aura!
                {
                    torsoMat.color = new Color(1.0f, 0.82f, 0.1f);
                    pantsMat.color = new Color(0.9f, 0.72f, 0.05f);
                    gloveMat.color = new Color(1.0f, 0.92f, 0.4f);
                    if (goldenAuraObj != null) goldenAuraObj.SetActive(true);
                }
            }
            else if (isBoss)
            {
                // Boss outfit: Royal purple & crimson
                torsoMat.color = new Color(0.45f, 0.08f, 0.55f);
                pantsMat.color = new Color(0.2f, 0.05f, 0.25f);
                gloveMat.color = new Color(0.75f, 0.15f, 0.15f);
                if (goldenAuraObj != null) goldenAuraObj.SetActive(false);
            }
            else
            {
                // Regular thugs: Green / Grey street style
                torsoMat.color = new Color(0.3f, 0.5f, 0.35f);
                pantsMat.color = new Color(0.25f, 0.25f, 0.3f);
                gloveMat.color = new Color(0.6f, 0.4f, 0.2f);
                if (goldenAuraObj != null) goldenAuraObj.SetActive(false);
            }
        }

        public void UpdateFaceTexture()
        {
            if (FaceSystem.Instance == null) return;

            if (isPlayer)
            {
                baseFaceTexture = FaceSystem.Instance.playerBaseFace;
            }
            else if (isBoss)
            {
                baseFaceTexture = FaceSystem.Instance.rivalBaseFace;
            }
            else
            {
                if (baseFaceTexture == null)
                {
                    baseFaceTexture = FaceSystem.Instance.GenerateProceduralCaricature(Random.Range(2, 5), new Color(0.85f, 0.7f, 0.55f), "Thug");
                }
            }

            ApplyExpression(currentExpression);
        }

        public void SetExpression(FaceExpression expr)
        {
            if (currentExpression == expr) return;
            currentExpression = expr;
            ApplyExpression(expr);
        }

        private void ApplyExpression(FaceExpression expr)
        {
            if (baseFaceTexture == null || FaceSystem.Instance == null) return;

            Texture2D rendered = FaceSystem.Instance.GetRenderedFace(baseFaceTexture, expr);
            if (headMat != null && rendered != null)
            {
                headMat.mainTexture = rendered;
            }
        }

        public void AnimateWalk(bool isMoving)
        {
            if (isMoving)
            {
                walkCycle += Time.deltaTime * 12f;
                float legAngle = Mathf.Sin(walkCycle) * 0.15f;
                if (leftFootRenderer != null) leftFootRenderer.transform.localPosition = leftFootRestPos + new Vector3(0, Mathf.Abs(legAngle), legAngle);
                if (rightFootRenderer != null) rightFootRenderer.transform.localPosition = rightFootRestPos + new Vector3(0, Mathf.Abs(-legAngle), -legAngle);

                // Torso subtle bobbing
                float bob = Mathf.Abs(Mathf.Sin(walkCycle)) * 0.05f;
                if (torsoRenderer != null) torsoRenderer.transform.localPosition = new Vector3(0, 0.9f + bob, 0);
            }
            else
            {
                walkCycle = 0f;
                if (leftFootRenderer != null) leftFootRenderer.transform.localPosition = leftFootRestPos;
                if (rightFootRenderer != null) rightFootRenderer.transform.localPosition = rightFootRestPos;
                if (torsoRenderer != null) torsoRenderer.transform.localPosition = new Vector3(0, 0.9f, 0);
            }
        }

        public void TriggerPunch(int arm)
        {
            punchArm = arm;
            punchProgress = 0f;
            SetExpression(FaceExpression.Angry);
        }

        public void ResetGlovePositions()
        {
            punchArm = 0;
            punchProgress = 0f;
            if (leftGloveRenderer != null) leftGloveRenderer.transform.localPosition = leftGloveRestPos;
            if (rightGloveRenderer != null) rightGloveRenderer.transform.localPosition = rightGloveRestPos;
            SetExpression(FaceExpression.Normal);
        }

        private void Update()
        {
            // Animate active punch
            if (punchArm > 0)
            {
                punchProgress += Time.deltaTime * 10f;
                float extend = Mathf.Sin(Mathf.Clamp01(punchProgress) * Mathf.PI) * 0.75f;

                if (punchArm == 1 && leftGloveRenderer != null) // Left punch
                {
                    leftGloveRenderer.transform.localPosition = leftGloveRestPos + new Vector3(0.1f, 0, -extend);
                }
                else if (punchArm == 2 && rightGloveRenderer != null) // Right punch
                {
                    rightGloveRenderer.transform.localPosition = rightGloveRestPos + new Vector3(-0.1f, 0, -extend);
                }
                else if (punchArm == 3 && rightFootRenderer != null) // Kick
                {
                    rightFootRenderer.transform.localPosition = rightFootRestPos + new Vector3(0, 0.4f, -extend);
                }

                if (punchProgress >= 1.0f)
                {
                    ResetGlovePositions();
                }
            }

            // Animate aura pulsing for Legend rank
            if (goldenAuraObj != null && goldenAuraObj.activeSelf)
            {
                float pulse = 1.0f + Mathf.Sin(Time.time * 6f) * 0.08f;
                goldenAuraObj.transform.localScale = new Vector3(1.8f * pulse, 2.4f * pulse, 1f);
                goldenAuraObj.transform.Rotate(0, 0, 45f * Time.deltaTime);
            }
        }
    }
}
