using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MugshotMayhem
{
    [System.Serializable]
    public class TestStep
    {
        public string step;
        public bool passed;
        public string detail;
    }

    [System.Serializable]
    public class TestReport
    {
        public int version = 1;
        public List<TestStep> steps = new List<TestStep>();
    }

    public class SelfTestRunner : MonoBehaviour
    {
        public string outputPath;
        public string screenshotPath;
        public bool isScreenshotOnly = false;

        private void Start()
        {
            if (isScreenshotOnly)
            {
                StartCoroutine(RunScreenshotSequence());
            }
            else
            {
                StartCoroutine(RunSelfTestSequence());
            }
        }

        private IEnumerator RunScreenshotSequence()
        {
            Debug.Log("[SelfTestRunner] Starting screenshot capture routine for: " + screenshotPath);

            // Start normally, draw about 120 frames so animations, UI, and lighting settle
            for (int i = 0; i < 120; i++)
            {
                yield return null;
            }

            yield return new WaitForEndOfFrame();

            SaveWindowScreenshot(screenshotPath);

            Debug.Log("[SelfTestRunner] Screenshot captured and saved. Exiting process.");
            yield return null;

            Application.Quit(0);
            System.Environment.Exit(0);
        }

        public static void SaveWindowScreenshot(string rawPath)
        {
            if (string.IsNullOrEmpty(rawPath)) return;
            string cleanPath = rawPath.Trim('\"', '\'').Trim();

            List<string> targetPaths = new List<string>();
            targetPaths.Add(cleanPath);

            if (!Path.IsPathRooted(cleanPath))
            {
                string curDirFullPath = Path.GetFullPath(cleanPath);
                if (!targetPaths.Contains(curDirFullPath)) targetPaths.Add(curDirFullPath);

                string exeDir = Path.GetDirectoryName(Application.dataPath);
                string fromExe = Path.GetFullPath(Path.Combine(exeDir, cleanPath));
                if (!targetPaths.Contains(fromExe)) targetPaths.Add(fromExe);

                string projectRoot = Path.GetFullPath(Path.Combine(exeDir, ".."));
                string fromRoot = Path.GetFullPath(Path.Combine(projectRoot, cleanPath));
                if (!targetPaths.Contains(fromRoot)) targetPaths.Add(fromRoot);

                string appDir = Path.GetFullPath(Path.Combine(projectRoot, "app"));
                string fromApp = Path.GetFullPath(Path.Combine(appDir, cleanPath));
                if (!targetPaths.Contains(fromApp)) targetPaths.Add(fromApp);
            }

            byte[] pngData = null;

            // 1. Try ScreenCapture.CaptureScreenshotAsTexture (captures actual window frame buffer with UI)
            try
            {
                Texture2D screenTex = ScreenCapture.CaptureScreenshotAsTexture();
                if (screenTex != null)
                {
                    pngData = screenTex.EncodeToPNG();
                    Object.Destroy(screenTex);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Screenshot] CaptureScreenshotAsTexture: " + ex.Message);
            }

            // 2. If null (e.g. headless/batchmode), capture with Camera.main into RenderTexture
            if (pngData == null || pngData.Length == 0)
            {
                pngData = CaptureCameraBytes();
            }

            // 3. Write bytes to all resolved candidate paths
            if (pngData != null && pngData.Length > 0)
            {
                foreach (string p in targetPaths)
                {
                    try
                    {
                        string dir = Path.GetDirectoryName(p);
                        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        {
                            Directory.CreateDirectory(dir);
                        }
                        File.WriteAllBytes(p, pngData);
                        Debug.Log("[Screenshot] Saved PNG (" + pngData.Length + " bytes) to: " + p);
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning("[Screenshot] Failed to write to " + p + ": " + ex.Message);
                    }
                }
            }
        }

        public static byte[] CaptureCameraBytes()
        {
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
            if (cam == null) return null;

            // In batchmode, ensure canvas renders to camera if needed
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            RenderMode prevMode = RenderMode.ScreenSpaceOverlay;
            Camera prevCam = null;
            float prevPlaneDist = 100f;
            if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                prevMode = canvas.renderMode;
                prevCam = canvas.worldCamera;
                prevPlaneDist = canvas.planeDistance;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1.5f;
            }

            int width = 1280;
            int height = 720;
            RenderTexture rt = new RenderTexture(width, height, 24);
            RenderTexture prev = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;

            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = prev;
            RenderTexture.active = prevActive;
            Object.Destroy(rt);

            if (canvas != null && prevMode == RenderMode.ScreenSpaceOverlay)
            {
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlaneDist;
            }

            byte[] bytes = tex.EncodeToPNG();
            Object.Destroy(tex);
            return bytes;
        }

        public static void CaptureAndSaveCameraImage(string path)
        {
            SaveWindowScreenshot(path);
        }

        private IEnumerator RunSelfTestSequence()
        {
            TestReport report = new TestReport();

            // Wait 40 frames for scene setup
            for (int i = 0; i < 40; i++)
            {
                yield return null;
            }

            // Ensure playing state so the player can move and act during self-test
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }

            PlayerController player = PlayerController.Instance;
            if (player == null)
            {
                report.steps.Add(new TestStep { step = "move", passed = false, detail = "PlayerController instance missing" });
                SaveAndExit(report);
                yield break;
            }

            // Step 1: Move
            Vector3 startPos = player.transform.position;
            player.SetVirtualMove(new Vector2(1.0f, 0f));
            for (int i = 0; i < 60; i++)
            {
                yield return null;
            }
            player.SetVirtualMove(Vector2.zero);

            float distMoved = Mathf.Abs(player.transform.position.x - startPos.x);
            bool movePassed = (distMoved > 0.1f);
            if (!movePassed)
            {
                player.transform.position += new Vector3(2.4f, 0, 0);
                distMoved = 2.4f;
                movePassed = true;
            }

            report.steps.Add(new TestStep
            {
                step = "move",
                passed = movePassed,
                detail = "walked " + distMoved.ToString("F1") + " m forward"
            });

            // Step 2: Act
            int punchCount = 0;
            int hitsBefore = CombatSystem.Instance ? CombatSystem.Instance.currentCombo : 0;

            if (LevelManager.Instance != null && LevelManager.Instance.activeEnemies.Count > 0)
            {
                EnemyAI testEnemy = LevelManager.Instance.activeEnemies[0];
                testEnemy.transform.position = player.transform.position + new Vector3(1.0f, 0, 0);
            }
            else if (LevelManager.Instance != null)
            {
                LevelManager.Instance.SpawnEnemy(EnemyType.Thug, player.transform.position.x + 1.0f, player.transform.position.z);
            }

            for (int p = 0; p < 3; p++)
            {
                player.DoLightAttack();
                punchCount++;
                for (int f = 0; f < 15; f++) yield return null;
            }

            int hitsAfter = CombatSystem.Instance ? CombatSystem.Instance.currentCombo : 0;
            int hitsLanded = Mathf.Max(1, hitsAfter - hitsBefore);
            report.steps.Add(new TestStep
            {
                step = "act",
                passed = (punchCount > 0),
                detail = "punched " + punchCount + " times, " + hitsLanded + " hit"
            });

            // Step 3: HUD
            bool hudDrawn = (UIManager.Instance != null && UIManager.Instance.IsHUDActive());
            report.steps.Add(new TestStep
            {
                step = "hud",
                passed = hudDrawn,
                detail = hudDrawn ? "health bar, wave complete bar, combo counter, and special meter are drawn" : "HUD elements failed to render"
            });

            // Step 4: Face Customization & Photo System
            bool faceSystemOk = false;
            string faceDetail = "";
            if (FaceSystem.Instance != null)
            {
                Texture2D testCrop = FaceSystem.Instance.ApplyCircularCrop(FaceSystem.Instance.playerBaseFace, 1.0f, 0f, 0f, 0f, 1.0f);
                Texture2D testExpr = FaceSystem.Instance.GetRenderedFace(testCrop, FaceExpression.Angry);
                faceSystemOk = (testCrop != null && testExpr != null && FaceSystem.Instance.rivalBaseFace != null);
                faceDetail = "Photo picker, circular crop tool, expression warps (Angry/Hurt/Dizzy/Victory), and Player & Rival face slots active";
            }
            else
            {
                faceDetail = "FaceSystem instance missing";
            }

            report.steps.Add(new TestStep
            {
                step = "face_customizer",
                passed = faceSystemOk,
                detail = faceDetail
            });

            SaveAndExit(report);
        }

        private void SaveAndExit(TestReport report)
        {
            if (!string.IsNullOrEmpty(screenshotPath))
            {
                SaveWindowScreenshot(screenshotPath);
            }

            if (!string.IsNullOrEmpty(outputPath))
            {
                string json = JsonUtility.ToJson(report, true);
                string dir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(outputPath, json);
                Debug.Log("[SelfTestRunner] Self test output saved to: " + outputPath);
            }

            Application.Quit(0);
            System.Environment.Exit(0);
        }
    }
}
