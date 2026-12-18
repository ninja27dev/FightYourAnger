using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace MugshotMayhem
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Screens")]
        public GameObject mainMenuPanel;
        public GameObject hudPanel;
        public GameObject faceCustomizerPanel;
        public GameObject upgradesPanel;
        public GameObject settingsPanel;
        public GameObject pausePanel;
        public GameObject victoryPanel;
        public GameObject gameOverPanel;
        public GameObject touchControlsPanel;

        [Header("HUD Elements")]
        public Image playerHealthBar;
        public Text playerHPText;
        public Image specialMeterBar;
        public Image waveProgressBar;
        public Text comboCounterText;
        public Text stageWaveText;
        public RawImage playerFacePortrait;
        public GameObject bossBarContainer;
        public Image bossHealthBar;
        public Text bossNameText;
        public RawImage bossFacePortrait;
        public Text announcementBanner;
        public Text tutorialBanner;

        [Header("Customizer UI Elements")]
        public Slider scaleSlider;
        public Slider rotateSlider;
        public Slider offsetXSlider;
        public Slider offsetYSlider;
        public Slider brightnessSlider;
        public RawImage facePreviewImage;
        public GameObject safetyDisclaimerModal;
        public Text safetyNoticeText;
        public Text customizerSlotTitle;
        public InputField photoPathInputField;
        public Text photoStatusText;
        public Button btnUploadPhoto;
        public Button btnLoadPath;
        public Button btnSamplePhoto;
        public Button btnCropPhoto;
        private bool customizingRival = false;

        [Header("Music Options")]
        public Button hudMusicToggleBtn;
        public Text hudMusicBtnText;
        public Button settingsMusicToggleBtn;
        public Text settingsMusicBtnText;
        public Button pauseMusicToggleBtn;
        public Text pauseMusicBtnText;

        [Header("Victory UI Elements")]
        public Text victoryTitleText;
        public Text victorySubtitleText;
        public Text victoryRewardText;
        public Text nextStageButtonText;

        [Header("Upgrades UI Elements")]
        public Text currentLevelText;
        public Text currentCoinsText;
        public Text upgradePreviewTitle;
        public Text upgradeAbilitiesList;
        public Button upgradeButton;
        public Text upgradeButtonText;

        [Header("Settings UI Elements")]
        public Dropdown difficultyDropdown;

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
            BindAllButtons();
            UpdatePlayerPortrait();
            UpdateMusicButtons();
            if (bossBarContainer != null) bossBarContainer.SetActive(false);
            if (tutorialBanner != null) tutorialBanner.gameObject.SetActive(false);
            if (announcementBanner != null) announcementBanner.gameObject.SetActive(false);
            if (safetyDisclaimerModal != null) safetyDisclaimerModal.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.MainMenu);
            }
            else
            {
                OnGameStateChanged(GameState.MainMenu);
            }
        }

        public void BindAllButtons()
        {
            Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include);
            foreach (var b in buttons)
            {
                b.onClick.RemoveAllListeners();
                string n = b.gameObject.name;

                if (n == "Btn_Play") b.onClick.AddListener(OnPlayClicked);
                else if (n == "Btn_Resume") b.onClick.AddListener(OnResumeClicked);
                else if (n == "Btn_Restart" || n == "Btn_Retry") b.onClick.AddListener(OnRestartClicked);
                else if (n == "Btn_Menu" || n == "Btn_OverMenu" || n == "Btn_VicMenu" || n == "Btn_CloseUpg" || n == "Btn_CloseSet") b.onClick.AddListener(OnMainMenuClicked);
                else if (n == "Btn_NextStage") b.onClick.AddListener(OnNextStageClicked);
                else if (n == "Btn_SharePic") b.onClick.AddListener(OnShareVictoryClicked);
                else if (n == "Btn_CustPlayer") b.onClick.AddListener(() => OpenCustomizer(false));
                else if (n == "Btn_CustRival") b.onClick.AddListener(() => OpenCustomizer(true));
                else if (n == "Btn_Upgrades") b.onClick.AddListener(OpenUpgrades);
                else if (n == "Btn_Settings") b.onClick.AddListener(OnOpenSettingsClicked);
                else if (n == "Btn_Upgrade") b.onClick.AddListener(OnUpgradeClicked);
                else if (n == "Btn_SaveFace") b.onClick.AddListener(SaveCustomFace);
                else if (n == "Btn_RemoveFace") b.onClick.AddListener(RemoveReportFace);
                else if (n == "Btn_CloseCust") b.onClick.AddListener(CloseCustomizer);
                else if (n == "Btn_DismissNotice") b.onClick.AddListener(DismissSafetyNotice);
                else if (n == "Btn_Easy") b.onClick.AddListener(() => OnDifficultyChanged(0));
                else if (n == "Btn_Normal") b.onClick.AddListener(() => OnDifficultyChanged(1));
                else if (n == "Btn_Hard") b.onClick.AddListener(() => OnDifficultyChanged(2));
                else if (n == "Btn_PauseHUD") b.onClick.AddListener(() => GameManager.Instance.TogglePause());
                else if (n == "Btn_MusicHUD" || n == "Btn_SettingsMusic" || n == "Btn_PauseMusic") b.onClick.AddListener(ToggleMusic);
                else if (n == "Btn_Quit" || n == "Btn_PauseQuit" || n == "Btn_VicQuit" || n == "Btn_OverQuit") b.onClick.AddListener(OnQuitClicked);
                else if (n == "Btn_UploadPhoto") b.onClick.AddListener(OnUploadPhotoClicked);
                else if (n == "Btn_CropPhoto") b.onClick.AddListener(OnCropPhotoClicked);
                else if (n == "Btn_CenterCrop") b.onClick.AddListener(OnCenterCropClicked);
                else if (n == "Btn_ZoomIn") b.onClick.AddListener(OnZoomInClicked);
                else if (n == "Btn_ZoomOut") b.onClick.AddListener(OnZoomOutClicked);
                else if (n == "Btn_LoadPath") b.onClick.AddListener(OnLoadPathClicked);
                else if (n == "Btn_SamplePhoto") b.onClick.AddListener(OnCycleSamplePhotoClicked);
            }

            InputField[] inputs = Object.FindObjectsByType<InputField>(FindObjectsInactive.Include);
            foreach (var inp in inputs)
            {
                if (inp.gameObject.name == "InputField_PhotoPath")
                {
                    photoPathInputField = inp;
                    inp.onEndEdit.RemoveAllListeners();
                    inp.onEndEdit.AddListener((v) => OnLoadPathClicked());
                }
            }

            Slider[] sliders = Object.FindObjectsByType<Slider>(FindObjectsInactive.Include);
            foreach (var s in sliders)
            {
                s.onValueChanged.RemoveAllListeners();
                s.onValueChanged.AddListener((v) => OnCustomizerSliderChanged());
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null) return;

            if (GameManager.Instance.CurrentState == GameState.GameOver)
            {
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                {
                    OnRestartClicked();
                }
                else if (Input.GetKeyDown(KeyCode.Escape))
                {
                    OnMainMenuClicked();
                }
            }
            else if (GameManager.Instance.CurrentState == GameState.MainMenu)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Q))
                {
                    OnQuitClicked();
                }
            }

            // Quick Music Toggle key (M)
            if (Input.GetKeyDown(KeyCode.M))
            {
                if (photoPathInputField == null || !photoPathInputField.isFocused)
                {
                    ToggleMusic();
                }
            }
        }

        public bool IsHUDActive()
        {
            return (hudPanel != null && hudPanel.activeSelf);
        }

        public void UpdatePlayerHealth(float current, float max)
        {
            float ratio = Mathf.Clamp01(current / Mathf.Max(1f, max));
            if (playerHealthBar != null)
            {
                playerHealthBar.fillAmount = ratio;
                RectTransform rt = playerHealthBar.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                // User requested: ONLY PUT COLOURS GREEN IN HEALTH BAR
                playerHealthBar.color = new Color(0.2f, 0.88f, 0.28f);
            }

            if (playerHPText != null)
            {
                playerHPText.text = Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max) + " HP";
            }
        }

        public void UpdateSpecialMeter(float current, float max)
        {
            float ratio = Mathf.Clamp01(current / Mathf.Max(1f, max));
            if (specialMeterBar != null)
            {
                specialMeterBar.fillAmount = ratio;
                RectTransform rt = specialMeterBar.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                specialMeterBar.color = (ratio >= 0.99f) ? new Color(1f, 0.85f, 0.1f) : new Color(0.2f, 0.6f, 1f);
            }
        }

        public void UpdateCombo(int combo)
        {
            if (comboCounterText != null)
            {
                if (combo > 1)
                {
                    comboCounterText.gameObject.SetActive(true);
                    comboCounterText.text = combo + "x COMBO!";
                    comboCounterText.transform.localScale = Vector3.one * 1.3f;
                    StartCoroutine(PopComboText());
                }
                else
                {
                    comboCounterText.gameObject.SetActive(false);
                }
            }
        }

        private IEnumerator PopComboText()
        {
            float elapsed = 0f;
            while (elapsed < 0.2f)
            {
                elapsed += Time.deltaTime;
                if (comboCounterText != null)
                {
                    comboCounterText.transform.localScale = Vector3.Lerp(Vector3.one * 1.3f, Vector3.one, elapsed / 0.2f);
                }
                yield return null;
            }
        }

        public void UpdatePlayerPortrait()
        {
            if (playerFacePortrait != null && FaceSystem.Instance != null)
            {
                playerFacePortrait.texture = FaceSystem.Instance.playerBaseFace;
                playerFacePortrait.color = Color.white;
            }
        }

        public void UpdateBossPortrait()
        {
            if (bossFacePortrait != null && FaceSystem.Instance != null)
            {
                bossFacePortrait.texture = FaceSystem.Instance.rivalBaseFace;
                bossFacePortrait.color = Color.white;
            }
        }

        public void ShowBossHealth(string bossName, float current, float max)
        {
            if (bossBarContainer != null) bossBarContainer.SetActive(true);
            if (bossNameText != null) bossNameText.text = bossName;
            UpdateBossHealth(current, max);
            if (bossFacePortrait != null && FaceSystem.Instance != null)
            {
                bossFacePortrait.texture = FaceSystem.Instance.rivalBaseFace;
            }
        }

        public void UpdateBossHealth(float current, float max)
        {
            float ratio = Mathf.Clamp01(current / Mathf.Max(1f, max));
            if (bossHealthBar != null)
            {
                bossHealthBar.fillAmount = ratio;
                RectTransform rt = bossHealthBar.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                bossHealthBar.color = new Color(0.92f, 0.15f, 0.15f);
            }
            if (current <= 0f && bossBarContainer != null)
            {
                bossBarContainer.SetActive(false);
            }
        }

        public void UpdateWaveDisplay(int wave, int total)
        {
            if (stageWaveText != null)
            {
                string stagePrefix = LevelManager.Instance != null ? "Stage " + LevelManager.Instance.currentStage + " - " : "";
                stageWaveText.text = stagePrefix + "Wave " + wave + " / " + total;
            }

            if (waveProgressBar != null)
            {
                float ratio = Mathf.Clamp01((float)wave / Mathf.Max(1f, total));
                waveProgressBar.fillAmount = ratio;
                RectTransform rt = waveProgressBar.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                waveProgressBar.color = new Color(1.0f, 0.88f, 0.12f); // Vibrant Yellow
            }
        }

        public void ShowWaveComplete(int completedWave)
        {
            if (waveProgressBar != null)
            {
                waveProgressBar.color = new Color(1.0f, 0.88f, 0.12f);
            }
            ShowAnnouncement("★ WAVE " + completedWave + " COMPLETE! ★", new Color(1.0f, 0.88f, 0.12f));
        }

        public void ShowStageBanner(string stageName)
        {
            ShowAnnouncement(stageName, new Color(0.15f, 0.85f, 1.0f));
        }

        public void ShowAnnouncement(string text, Color? bannerColor = null)
        {
            if (announcementBanner != null)
            {
                announcementBanner.gameObject.SetActive(true);
                announcementBanner.text = text;
                announcementBanner.color = bannerColor ?? new Color(0.15f, 0.85f, 1.0f);
                StartCoroutine(HideAnnouncementAfter(2.5f));
            }
        }

        private IEnumerator HideAnnouncementAfter(float duration)
        {
            yield return new WaitForSeconds(duration);
            if (announcementBanner != null) announcementBanner.gameObject.SetActive(false);
        }

        public void ShowTutorialBanner(string tip)
        {
            if (tutorialBanner != null)
            {
                tutorialBanner.gameObject.SetActive(true);
                tutorialBanner.text = tip;
                StartCoroutine(HideTutorialAfter(6.0f));
            }
        }

        private IEnumerator HideTutorialAfter(float duration)
        {
            yield return new WaitForSeconds(duration);
            if (tutorialBanner != null) tutorialBanner.gameObject.SetActive(false);
        }

        public void OnGameStateChanged(GameState state)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(state == GameState.MainMenu);
            if (hudPanel != null) hudPanel.SetActive(state == GameState.Playing);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (victoryPanel != null)
            {
                bool isVic = (state == GameState.StageVictory || state == GameState.GameComplete);
                victoryPanel.SetActive(isVic);
                if (isVic && LevelManager.Instance != null)
                {
                    UpdateVictoryMessage(LevelManager.Instance.currentStage);
                }
            }
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);
            if (faceCustomizerPanel != null) faceCustomizerPanel.SetActive(state == GameState.FaceCustomizer);
            if (upgradesPanel != null) upgradesPanel.SetActive(state == GameState.Upgrades);
            if (settingsPanel != null) settingsPanel.SetActive(state == GameState.Settings);

            UpdateMusicButtons();
        }

        public void ShowHUD()
        {
            GameManager.Instance.SetState(GameState.Playing);
        }

        public void ToggleMusic()
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.ToggleMusic();
                UpdateMusicButtons();
                ShowAnnouncement(SoundManager.Instance.isMusicOn ? "MUSIC: ON 🎵" : "MUSIC: OFF 🔇", new Color(1.0f, 0.88f, 0.12f));
            }
        }

        public void UpdateMusicButtons()
        {
            bool on = SoundManager.Instance != null ? SoundManager.Instance.isMusicOn : true;
            string label = on ? "🎵 MUSIC: ON" : "🔇 MUSIC: OFF";
            Color col = on ? new Color(0.2f, 0.75f, 0.35f) : new Color(0.75f, 0.25f, 0.25f);

            if (hudMusicBtnText != null) hudMusicBtnText.text = on ? "🎵 ON" : "🔇 OFF";
            if (hudMusicToggleBtn != null) hudMusicToggleBtn.GetComponent<Image>().color = col;

            if (settingsMusicBtnText != null) settingsMusicBtnText.text = label;
            if (settingsMusicToggleBtn != null) settingsMusicToggleBtn.GetComponent<Image>().color = col;

            if (pauseMusicBtnText != null) pauseMusicBtnText.text = label;
            if (pauseMusicToggleBtn != null) pauseMusicToggleBtn.GetComponent<Image>().color = col;
        }

        // ==================== Face Customizer ====================
        public void OpenCustomizer(bool forRival)
        {
            customizingRival = forRival;
            GameManager.Instance.SetState(GameState.FaceCustomizer);

            if (customizerSlotTitle != null)
            {
                customizerSlotTitle.text = forRival ? "CUSTOMIZE RIVAL / BOSS FACE" : "CUSTOMIZE PLAYER (HERO) FACE";
            }

            if (FaceSystem.Instance != null)
            {
                FaceSystem.Instance.currentWorkingPhoto = FaceSystem.Instance.GetCurrentSourcePhoto(forRival);
            }

            if (photoStatusText != null)
            {
                photoStatusText.text = forRival ? "Upload any photo for Rival / Boss!" : "Upload any photo for your Hero!";
            }

            if (photoPathInputField != null)
            {
                photoPathInputField.text = "";
            }

            FaceData data = forRival ? FaceSystem.Instance.rivalConfig : FaceSystem.Instance.playerConfig;
            if (scaleSlider != null) scaleSlider.value = data.scale;
            if (rotateSlider != null) rotateSlider.value = data.rotation;
            if (offsetXSlider != null) offsetXSlider.value = data.offsetX;
            if (offsetYSlider != null) offsetYSlider.value = data.offsetY;
            if (brightnessSlider != null) brightnessSlider.value = data.brightness;

            // First time safety notice check for Rival Face
            if (forRival && PlayerPrefs.GetInt("Mugshot_SeenRivalWarning", 0) == 0)
            {
                ShowSafetyNotice();
            }

            UpdateCustomizerPreview();
        }

        public void ShowSafetyNotice()
        {
            if (safetyDisclaimerModal != null)
            {
                safetyDisclaimerModal.SetActive(true);
                if (safetyNoticeText != null) safetyNoticeText.text = FaceSystem.SAFETY_NOTICE;
            }
        }

        public void DismissSafetyNotice()
        {
            PlayerPrefs.SetInt("Mugshot_SeenRivalWarning", 1);
            PlayerPrefs.Save();
            if (safetyDisclaimerModal != null) safetyDisclaimerModal.SetActive(false);
        }

        public void OnCustomizerSliderChanged()
        {
            UpdateCustomizerPreview();
        }

        private void UpdateCustomizerPreview()
        {
            if (FaceSystem.Instance == null || facePreviewImage == null) return;

            Texture2D src = FaceSystem.Instance.GetCurrentSourcePhoto(customizingRival);
            float scale = scaleSlider != null ? scaleSlider.value : 1f;
            float rot = rotateSlider != null ? rotateSlider.value : 0f;
            float ox = offsetXSlider != null ? offsetXSlider.value : 0f;
            float oy = offsetYSlider != null ? offsetYSlider.value : 0f;
            float br = brightnessSlider != null ? brightnessSlider.value : 1f;

            Texture2D cropped = FaceSystem.Instance.ApplyCircularCrop(src, scale, rot, ox, oy, br);
            facePreviewImage.texture = cropped;
            facePreviewImage.color = Color.white;
        }

        public void OnUploadPhotoClicked()
        {
            string path = FilePickerUtil.PromptPickImage();
            if (!string.IsNullOrEmpty(path))
            {
                LoadPhotoFromPath(path);
            }
            else
            {
                if (photoStatusText != null)
                {
                    photoStatusText.text = "Select any JPG or PNG image, or paste path below.";
                }
            }
        }

        public void OnLoadPathClicked()
        {
            if (photoPathInputField != null && !string.IsNullOrEmpty(photoPathInputField.text))
            {
                LoadPhotoFromPath(photoPathInputField.text);
            }
            else if (photoStatusText != null)
            {
                photoStatusText.text = "Please enter or paste an image file path.";
            }
        }

        public void LoadPhotoFromPath(string path)
        {
            if (string.IsNullOrEmpty(path) || FaceSystem.Instance == null) return;
            path = path.Trim('\"', '\'', ' ');

            if (!File.Exists(path))
            {
                if (photoStatusText != null) photoStatusText.text = "File not found! Check path and try again.";
                return;
            }

            Texture2D tex = FaceSystem.Instance.LoadImageFromFile(path);
            if (tex != null)
            {
                FaceSystem.Instance.SetWorkingPhoto(tex);
                if (photoPathInputField != null) photoPathInputField.text = Path.GetFileName(path);
                if (photoStatusText != null) photoStatusText.text = "Photo loaded! Adjust crop frame & click 'CROP PHOTO'.";
                UpdateCustomizerPreview();
            }
            else
            {
                if (photoStatusText != null) photoStatusText.text = "Could not decode photo. Supported: PNG, JPG, BMP.";
            }
        }

        public void OnCropPhotoClicked()
        {
            if (FaceSystem.Instance == null || facePreviewImage == null) return;

            UpdateCustomizerPreview();

            if (SoundManager.Instance != null) SoundManager.Instance.PlayPunch();

            if (photoStatusText != null)
            {
                photoStatusText.text = "✂️ Photo cropped! Click 'SAVE FACE' to apply to " + (customizingRival ? "Rival Boss" : "Hero") + ".";
            }

            ShowAnnouncement("PHOTO CROPPED!");
        }

        public void OnCenterCropClicked()
        {
            if (offsetXSlider != null) offsetXSlider.value = 0f;
            if (offsetYSlider != null) offsetYSlider.value = 0f;
            if (rotateSlider != null) rotateSlider.value = 0f;
            UpdateCustomizerPreview();
            if (photoStatusText != null) photoStatusText.text = "Position centered! Click 'CROP PHOTO' to confirm.";
        }

        public void OnZoomInClicked()
        {
            if (scaleSlider != null)
            {
                scaleSlider.value = Mathf.Min(scaleSlider.maxValue, scaleSlider.value + 0.15f);
                UpdateCustomizerPreview();
            }
        }

        public void OnZoomOutClicked()
        {
            if (scaleSlider != null)
            {
                scaleSlider.value = Mathf.Max(scaleSlider.minValue, scaleSlider.value - 0.15f);
                UpdateCustomizerPreview();
            }
        }

        public void UpdateVictoryMessage(int completedStage)
        {
            if (completedStage == 1)
            {
                if (victoryTitleText != null) victoryTitleText.text = "STAGE 1 CLEAR: ALLEY CHAMPION!";
                if (victorySubtitleText != null) victorySubtitleText.text = "You cleaned out the Back Alley and knocked out the Rival's Enforcer!";
                if (victoryRewardText != null) victoryRewardText.text = "REWARD: +100 Coins & +200 XP Awarded!";
                if (nextStageButtonText != null) nextStageButtonText.text = "PROCEED TO STAGE 2: NEON ROOFTOP";
            }
            else if (completedStage == 2)
            {
                if (victoryTitleText != null) victoryTitleText.text = "STAGE 2 CLEAR: ROOFTOP MASTER!";
                if (victorySubtitleText != null) victorySubtitleText.text = "You dodged every ninja ambush and cleared the skyline!";
                if (victoryRewardText != null) victoryRewardText.text = "REWARD: +150 Coins & +300 XP Awarded!";
                if (nextStageButtonText != null) nextStageButtonText.text = "PROCEED TO FINAL BOSS: RIVAL'S FORTRESS";
            }
            else
            {
                if (victoryTitleText != null) victoryTitleText.text = "👑 GRAND CHAMPION - FIGHT YOUR ANGER! 👑";
                if (victorySubtitleText != null) victorySubtitleText.text = "YOU HUMILIATED YOUR RIVAL ACROSS ALL 3 PHASES!\nYOU ARE THE REIGNING SLAPSTICK BRAWLER CHAMPION!";
                if (victoryRewardText != null) victoryRewardText.text = "🏆 GRAND PRIZE: +300 Coins & +500 XP Awarded!";
                if (nextStageButtonText != null) nextStageButtonText.text = "PLAY AGAIN (CHAMPION REPLAY)";
            }
        }

        public void OnCycleSamplePhotoClicked()
        {
            if (FaceSystem.Instance == null) return;
            int nextIdx = (FaceSystem.Instance.currentSampleIndex + 1) % 6;
            FaceSystem.Instance.SetWorkingPhotoFromSample(nextIdx, customizingRival);
            if (photoStatusText != null) photoStatusText.text = "Sample face #" + (nextIdx + 1) + " applied! Adjust & SAVE.";
            UpdateCustomizerPreview();
        }

        public void SaveCustomFace()
        {
            if (facePreviewImage != null && facePreviewImage.texture is Texture2D cropped)
            {
                FaceData data = new FaceData
                {
                    scale = scaleSlider ? scaleSlider.value : 1f,
                    rotation = rotateSlider ? rotateSlider.value : 0f,
                    offsetX = offsetXSlider ? offsetXSlider.value : 0f,
                    offsetY = offsetYSlider ? offsetYSlider.value : 0f,
                    brightness = brightnessSlider ? brightnessSlider.value : 1f,
                    isCustom = true,
                    characterName = customizingRival ? "The Rival" : "Hero"
                };

                if (customizingRival) FaceSystem.Instance.SaveRivalFace(cropped, data);
                else FaceSystem.Instance.SavePlayerFace(cropped, data);

                UpdatePlayerPortrait();
                UpdateBossPortrait();
                ShowAnnouncement((customizingRival ? "Rival Boss" : "Hero") + " Face Saved!");
            }

            CloseCustomizer();
        }

        public void RemoveReportFace()
        {
            if (customizingRival) FaceSystem.Instance.RemoveRivalFace();
            else FaceSystem.Instance.RemovePlayerFace();

            UpdateCustomizerPreview();
            UpdatePlayerPortrait();
            UpdateBossPortrait();
            ShowAnnouncement("Face reset to cartoon caricature.");
        }

        public void CloseCustomizer()
        {
            GameManager.Instance.SetState(GameState.MainMenu);
        }

        // ==================== Upgrades Screen ====================
        public void OpenUpgrades()
        {
            GameManager.Instance.SetState(GameState.Upgrades);
            RefreshUpgradesUI();
        }

        public void RefreshUpgradesUI()
        {
            if (ProgressionSystem.Instance == null) return;

            int level = ProgressionSystem.Instance.currentLevel;
            int coins = ProgressionSystem.Instance.coins;

            if (currentLevelText != null) currentLevelText.text = "Rank: " + ProgressionSystem.Instance.GetLevelTitle(level) + " (Level " + level + ")";
            if (currentCoinsText != null) currentCoinsText.text = "Coins: " + coins;

            if (level == 1)
            {
                if (upgradePreviewTitle != null) upgradePreviewTitle.text = "NEXT: LEVEL 2 - FIGHTER";
                if (upgradeAbilitiesList != null) upgradeAbilitiesList.text = "+ 3-Hit Combo Chain\n+ Invulnerable Dash\n+ Guard/Block (75% dmg reduction)\n+ Special Flurry Move\n+ Red Boxing Outfit\n+ 150 Max HP";
                if (upgradeButton != null)
                {
                    upgradeButton.interactable = (coins >= ProgressionSystem.UPGRADE_COST_FIGHTER);
                    if (upgradeButtonText != null) upgradeButtonText.text = "UPGRADE (" + ProgressionSystem.UPGRADE_COST_FIGHTER + " Coins)";
                }
            }
            else if (level == 2)
            {
                if (upgradePreviewTitle != null) upgradePreviewTitle.text = "NEXT: LEVEL 3 - LEGEND";
                if (upgradeAbilitiesList != null) upgradeAbilitiesList.text = "+ Megaton Finisher Slam\n+ Radiant Golden Aura\n+ Champion Belt Outfit\n+ +50% Special Meter Gain\n+ 220 Max HP";
                if (upgradeButton != null)
                {
                    upgradeButton.interactable = (coins >= ProgressionSystem.UPGRADE_COST_LEGEND);
                    if (upgradeButtonText != null) upgradeButtonText.text = "UPGRADE (" + ProgressionSystem.UPGRADE_COST_LEGEND + " Coins)";
                }
            }
            else
            {
                if (upgradePreviewTitle != null) upgradePreviewTitle.text = "MAX LEVEL REACHED - LEGEND";
                if (upgradeAbilitiesList != null) upgradeAbilitiesList.text = "All ultimate slapstick abilities unlocked!";
                if (upgradeButton != null)
                {
                    upgradeButton.interactable = false;
                    if (upgradeButtonText != null) upgradeButtonText.text = "MAXED OUT";
                }
            }
        }

        public void OnUpgradeClicked()
        {
            if (ProgressionSystem.Instance != null && ProgressionSystem.Instance.UpgradeToNextLevel())
            {
                if (SoundManager.Instance != null) SoundManager.Instance.PlayCheer();
                if (PlayerController.Instance != null) PlayerController.Instance.RefreshProgressionLevel();
                RefreshUpgradesUI();
            }
        }

        public void CloseUpgrades()
        {
            GameManager.Instance.SetState(GameState.MainMenu);
        }

        // ==================== Buttons & Navigation ====================
        public void OnPlayClicked()
        {
            ShowHUD();
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.LoadStage(LevelManager.Instance.currentStage);
            }
        }
        public void OnResumeClicked() { GameManager.Instance.TogglePause(); }
        public void OnRestartClicked() { GameManager.Instance.RestartCurrentStage(); }
        public void OnNextStageClicked() { GameManager.Instance.NextStage(); }
        public void OnMainMenuClicked() { GameManager.Instance.ReturnToMainMenu(); }
        public void OnShareVictoryClicked() { GameManager.Instance.CaptureAndShareScreenshot(); }
        public void OnOpenSettingsClicked() { GameManager.Instance.SetState(GameState.Settings); }
        public void OnCloseSettingsClicked() { GameManager.Instance.SetState(GameState.MainMenu); }

        public void OnDifficultyChanged(int index)
        {
            GameManager.Instance.SetDifficulty((GameDifficulty)index);
        }

        public void OnQuitClicked()
        {
            Debug.Log("[UIManager] Quitting Fight Your Anger...");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
