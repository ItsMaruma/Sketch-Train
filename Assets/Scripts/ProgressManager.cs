using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using YG;

namespace YG
{
    public partial class SavesYG
    {
        public int unlockedLevel = 1;
        public int[] bestCoal = new int[12];
        public bool hasStartedGame;
        public bool audioMuted;
    }
}

/// <summary>
/// Manages local PlayerPrefs + Yandex Cloud Saves (YG2.saves) persistence for unlocked levels
/// and best coal scores, level metadata, and scene navigation.
/// </summary>
public static class ProgressManager
{
    public const int TotalLevels = 12;

    public static readonly string[] LevelTitles =
    {
        "First Gap",
        "Low Track",
        "Coal Run",
        "Mountain Pass",
        "False Bridge",
        "Roller Coaster",
        "Twin Cliffs",
        "Abyss Split",
        "Broken Viaduct",
        "Switchback",
        "Labyrinth",
        "Grand Gauntlet"
    };

    const string UnlockedKey = "UnlockedLevel";
    const string BestCoalPrefix = "LevelBestCoal_";
    const string StartedKey = "HasStartedGame";

    public static bool HasStartedGame()
    {
        bool cloudStarted = YG2.saves != null && YG2.saves.hasStartedGame;
        return cloudStarted || PlayerPrefs.GetInt(StartedKey, 0) == 1 || GetUnlockedLevel() > 1;
    }

    public static void MarkGameStarted()
    {
        PlayerPrefs.SetInt(StartedKey, 1);
        PlayerPrefs.Save();

        if (YG2.saves != null)
        {
            YG2.saves.hasStartedGame = true;
            if (YG2.isSDKEnabled) YG2.SaveProgress();
        }
    }

    public static int GetUnlockedLevel()
    {
        int cloudUnlocked = YG2.saves != null ? YG2.saves.unlockedLevel : 1;
        return Mathf.Clamp(Mathf.Max(cloudUnlocked, PlayerPrefs.GetInt(UnlockedKey, 1)), 1, TotalLevels);
    }

    public static int GetBestCoal(int level)
    {
        int localBest = PlayerPrefs.GetInt(BestCoalPrefix + level, 0);
        int cloudBest = 0;
        if (YG2.saves != null && YG2.saves.bestCoal != null && level >= 1 && level <= YG2.saves.bestCoal.Length)
            cloudBest = YG2.saves.bestCoal[level - 1];
        return Mathf.Max(cloudBest, localBest);
    }

    public static string GetLevelTitle(int level)
    {
        return GameLocalization.GetLevelTitle(level);
    }

    public static void SaveLevelResult(int level, int coal)
    {
        if (level < 1 || level > TotalLevels) return;

        int nextUnlock = Mathf.Clamp(level + 1, 1, TotalLevels);
        int mergedUnlocked = Mathf.Max(nextUnlock, GetUnlockedLevel());
        PlayerPrefs.SetInt(UnlockedKey, mergedUnlocked);
        PlayerPrefs.SetInt(StartedKey, 1);

        int mergedCoal = Mathf.Max(coal, GetBestCoal(level));
        PlayerPrefs.SetInt(BestCoalPrefix + level, mergedCoal);
        PlayerPrefs.Save();

        if (YG2.saves != null)
        {
            if (YG2.saves.bestCoal == null || YG2.saves.bestCoal.Length < TotalLevels)
                Array.Resize(ref YG2.saves.bestCoal, TotalLevels);

            YG2.saves.hasStartedGame = true;
            YG2.saves.unlockedLevel = mergedUnlocked;
            YG2.saves.bestCoal[level - 1] = mergedCoal;
            if (YG2.isSDKEnabled) YG2.SaveProgress();
        }
    }

    public static int GetLevelNumber(Scene scene)
    {
        const string prefix = "Level ";
        if (!scene.IsValid() || !scene.name.StartsWith(prefix)) return 0;
        return int.TryParse(scene.name.Substring(prefix.Length), out int level) ? level : 0;
    }

    public static void LoadLevel(int level)
    {
        if (level >= 1 && level <= TotalLevels)
        {
            SceneTransition.LoadScene($"Level {level}");
        }
        else
        {
            SceneTransition.LoadScene("Credits");
        }
    }

    public static void LoadLevelSelect()
    {
        SceneTransition.LoadScene("LevelSelect");
    }

    public static void LoadMenu()
    {
        SceneTransition.LoadScene("Menu");
    }
}
