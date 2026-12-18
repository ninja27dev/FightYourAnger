using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MugshotMayhem
{
    public enum GameDifficulty
    {
        Easy,
        Normal,
        Hard
    }

    public enum GameState
    {
        MainMenu,
        FaceCustomizer,
        Upgrades,
        Playing,
        Paused,
        GameOver,
        StageVictory,
        GameComplete,
        Settings
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public GameDifficulty Difficulty { get; private set; } = GameDifficulty.Normal;

        public bool IsPaused => (CurrentState == GameState.Paused);

        private float gameTime = 0f;
        private bool tutorialShown = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                CheckCommandLineArgs();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void CheckCommandLineArgs()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            string selfTestPath = null;
            string screenshotPath = null;

            for (int i = 0; i < args.Length; i++)
            {
                if (string.IsNullOrEmpty(args[i])) continue;
                string a = args[i].Trim();

                if (a.StartsWith("--self-test=", System.StringComparison.OrdinalIgnoreCase))
                {
                    selfTestPath = a.Substring("--self-test=".Length).Trim('\"', '\'');
                }
                else if (a.StartsWith("-self-test=", System.StringComparison.OrdinalIgnoreCase))
                {
                    selfTestPath = a.Substring("-self-test=".Length).Trim('\"', '\'');
                }
                else if ((a.Equals("--self-test", System.StringComparison.OrdinalIgnoreCase) ||
                          a.Equals("-self-test", System.StringComparison.OrdinalIgnoreCase)) && i + 1 < args.Length)
                {
                    selfTestPath = args[++i].Trim('\"', '\'');
                }
                else if (a.StartsWith("--screenshot=", System.StringComparison.OrdinalIgnoreCase))
                {
                    screenshotPath = a.Substring("--screenshot=".Length).Trim('\"', '\'');
                }
                else if (a.StartsWith("-screenshot=", System.StringComparison.OrdinalIgnoreCase))
                {
                    screenshotPath = a.Substring("-screenshot=".Length).Trim('\"', '\'');
                }
                else if (a.StartsWith("/screenshot=", System.StringComparison.OrdinalIgnoreCase))
                {
                    screenshotPath = a.Substring("/screenshot=".Length).Trim('\"', '\'');
                }
                else if ((a.Equals("--screenshot", System.StringComparison.OrdinalIgnoreCase) ||
                          a.Equals("-screenshot", System.StringComparison.OrdinalIgnoreCase) ||
                          a.Equals("/screenshot", System.StringComparison.OrdinalIgnoreCase)) && i + 1 < args.Length)
                {
                    screenshotPath = args[++i].Trim('\"', '\'');
                }
            }

            if (!string.IsNullOrEmpty(selfTestPath) || !string.IsNullOrEmpty(screenshotPath))
            {
                SelfTestRunner runner = gameObject.AddComponent<SelfTestRunner>();
                runner.outputPath = selfTestPath;
                runner.screenshotPath = screenshotPath;
                runner.isScreenshotOnly = string.IsNullOrEmpty(selfTestPath) && !string.IsNullOrEmpty(screenshotPath);
            }
        }

        private void Start()
        {
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
            {
                gameTime += Time.deltaTime;
                if (!tutorialShown && gameTime > 1.5f && gameTime < 60f)
                {
                    tutorialShown = true;
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowTutorialBanner("TUTORIAL: A/D to Move, W/S for Depth Lanes, J for Punch, K for Heavy Hook, Shift to Dash, L to Block!");
                    }
                }

                // Pause toggle
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                {
                    TogglePause();
                }
            }
        }

        public void SetState(GameState newState)
        {
            CurrentState = newState;
            if (newState == GameState.Paused)
            {
                Time.timeScale = 0f;
            }
            else if (newState == GameState.Playing)
            {
                Time.timeScale = 1f;
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.OnGameStateChanged(newState);
            }
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }

        public void SetDifficulty(GameDifficulty diff)
        {
            Difficulty = diff;
        }

        public void OnPlayerDefeated()
        {
            SetState(GameState.GameOver);
        }

        public void OnStageVictory(int stage)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateVictoryMessage(stage);
            }

            if (stage >= 3)
            {
                SetState(GameState.GameComplete);
            }
            else
            {
                SetState(GameState.StageVictory);
            }
        }

        public void RestartCurrentStage()
        {
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.LoadStage(LevelManager.Instance.currentStage);
            }
        }

        public void NextStage()
        {
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            if (LevelManager.Instance != null)
            {
                int next = LevelManager.Instance.currentStage >= 3 ? 1 : LevelManager.Instance.currentStage + 1;
                LevelManager.Instance.LoadStage(next);
            }
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            SetState(GameState.MainMenu);
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.StopAllCoroutines();
                EnemyAI[] lingering = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include);
                foreach (var e in lingering)
                {
                    if (e != null) Destroy(e.gameObject);
                }
                LevelManager.Instance.activeEnemies.Clear();

                HealthPickup[] lingeringPickups = Object.FindObjectsByType<HealthPickup>(FindObjectsInactive.Include);
                foreach (var hp in lingeringPickups)
                {
                    if (hp != null) Destroy(hp.gameObject);
                }
            }
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.Respawn();
            }
        }

        public void CaptureAndShareScreenshot()
        {
            string filename = "FightYourAnger_Victory_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
            string path = System.IO.Path.Combine(Application.persistentDataPath, filename);
            ScreenCapture.CaptureScreenshot(path);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowAnnouncement("SCREENSHOT SAVED TO GALLERY!");
            }
        }
    }
}
