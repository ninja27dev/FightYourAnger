using UnityEngine;
using System;

namespace MugshotMayhem
{
    public class ProgressionSystem : MonoBehaviour
    {
        public static ProgressionSystem Instance { get; private set; }

        public int currentLevel = 1; // 1 = Rookie, 2 = Fighter, 3 = Legend
        public int coins = 0;
        public int currentXP = 0;
        public int xpToNextLevel = 100;

        public const int UPGRADE_COST_FIGHTER = 100;
        public const int UPGRADE_COST_LEGEND = 300;

        public event Action<int> OnLevelChanged;
        public event Action<int> OnCoinsChanged;
        public event Action<int, int> OnXPChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                LoadProgression();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void LoadProgression()
        {
            currentLevel = PlayerPrefs.GetInt("Mugshot_PlayerLevel", 1);
            coins = PlayerPrefs.GetInt("Mugshot_Coins", 50); // Starter bonus
            currentXP = PlayerPrefs.GetInt("Mugshot_XP", 0);
            xpToNextLevel = (currentLevel == 1) ? 100 : (currentLevel == 2 ? 300 : 9999);
        }

        public void SaveProgression()
        {
            PlayerPrefs.SetInt("Mugshot_PlayerLevel", currentLevel);
            PlayerPrefs.SetInt("Mugshot_Coins", coins);
            PlayerPrefs.SetInt("Mugshot_XP", currentXP);
            PlayerPrefs.Save();
        }

        public void AddCoins(int amount)
        {
            coins += amount;
            SaveProgression();
            OnCoinsChanged?.Invoke(coins);
        }

        public void AddXP(int amount)
        {
            currentXP += amount;
            OnXPChanged?.Invoke(currentXP, xpToNextLevel);
            SaveProgression();
        }

        public bool CanUpgradeToNextLevel()
        {
            if (currentLevel == 1) return coins >= UPGRADE_COST_FIGHTER;
            if (currentLevel == 2) return coins >= UPGRADE_COST_LEGEND;
            return false;
        }

        public bool UpgradeToNextLevel()
        {
            if (currentLevel == 1 && coins >= UPGRADE_COST_FIGHTER)
            {
                coins -= UPGRADE_COST_FIGHTER;
                currentLevel = 2;
                xpToNextLevel = 300;
                SaveProgression();
                OnLevelChanged?.Invoke(currentLevel);
                OnCoinsChanged?.Invoke(coins);
                return true;
            }
            else if (currentLevel == 2 && coins >= UPGRADE_COST_LEGEND)
            {
                coins -= UPGRADE_COST_LEGEND;
                currentLevel = 3;
                xpToNextLevel = 9999;
                SaveProgression();
                OnLevelChanged?.Invoke(currentLevel);
                OnCoinsChanged?.Invoke(coins);
                return true;
            }
            return false;
        }

        public float GetMaxHP()
        {
            switch (currentLevel)
            {
                case 1: return 100.0f;
                case 2: return 150.0f;
                case 3: return 220.0f;
                default: return 100.0f;
            }
        }

        public string GetLevelTitle(int level)
        {
            switch (level)
            {
                case 1: return "Rookie";
                case 2: return "Fighter";
                case 3: return "Legend";
                default: return "Brawler";
            }
        }
    }
}
