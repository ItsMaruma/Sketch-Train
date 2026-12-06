using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages local PlayerPrefs persistence for unlocked levels and best coal scores,
/// level metadata, and navigation between Menu, LevelSelect, Levels, and Credits.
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
        return PlayerPrefs.GetInt(StartedKey, 0) == 1 || GetUnlockedLevel() > 1;
    }

    public static void MarkGameStarted()
    {
        PlayerPrefs.SetInt(StartedKey, 1);
        PlayerPrefs.Save();
    }

    public static int GetUnlockedLevel()
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, TotalLevels);
    }

    public static int GetBestCoal(int level)
    {
        return PlayerPrefs.GetInt(BestCoalPrefix + level, 0);
    }

    public static string GetLevelTitle(int level)
    {
        if (level >= 1 && level <= LevelTitles.Length) return LevelTitles[level - 1];
        return $"Level {level}";
    }

    public static void SaveLevelResult(int level, int coal)
    {
        if (level < 1 || level > TotalLevels) return;

        int nextUnlock = Mathf.Clamp(level + 1, 1, TotalLevels);
        if (nextUnlock > GetUnlockedLevel())
        {
            PlayerPrefs.SetInt(UnlockedKey, nextUnlock);
        }

        if (coal > GetBestCoal(level))
        {
            PlayerPrefs.SetInt(BestCoalPrefix + level, coal);
        }

        PlayerPrefs.Save();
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
