using UnityEngine;
using UnityEngine.SceneManagement;
using YG;

/// <summary>
/// Integrates PluginYG2 lifecycle (GameplayAPI, pause/audio sync) and rare,
/// non-intrusive interstitial ads for the Yandex Games build.
/// </summary>
public class YandexGamesBridge : MonoBehaviour
{
    const int MinLevelForAds = 3;
    const int LevelsBetweenAds = 3;
    const int RetriesBetweenAds = 4;

    static YandexGamesBridge instance;
    static int levelsCompletedSinceAd;
    static int retriesSinceAd;

    public static bool IsBlockedByPlatform => YG2.nowAdsShow || YG2.isPauseGame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;

        var go = new GameObject("YandexGamesBridge");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<YandexGamesBridge>();
        instance.Init();
    }

    void Init()
    {
        YG2.onPauseGame += HandlePauseChanged;
        YG2.onOpenInterAdv += HandleAdOpened;
        YG2.onCloseInterAdv += HandleAdClosed;
        YG2.onErrorInterAdv += HandleAdClosed;
        SceneManager.sceneLoaded += HandleSceneLoaded;

        HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        if (instance != this) return;
        YG2.onPauseGame -= HandlePauseChanged;
        YG2.onOpenInterAdv -= HandleAdOpened;
        YG2.onCloseInterAdv -= HandleAdClosed;
        YG2.onErrorInterAdv -= HandleAdClosed;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        instance = null;
    }

    static void HandlePauseChanged(bool paused)
    {
        AudioManager.SetExternalPause(paused || YG2.nowAdsShow);
    }

    static void HandleAdOpened()
    {
        AudioManager.SetExternalPause(true);
    }

    static void HandleAdClosed()
    {
        AudioManager.SetExternalPause(YG2.isPauseGame);
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (ProgressManager.GetLevelNumber(scene) > 0)
            YG2.GameplayStart();
        else
            YG2.GameplayStop();
    }

    public static void NotifyLevelEnded()
    {
        YG2.GameplayStop();
    }

    public static void NotifyLevelCompleted(int levelNumber)
    {
        YG2.GameplayStop();
        levelsCompletedSinceAd++;
    }

    /// <summary>
    /// Shows an interstitial ad only after at least 3 completed levels (never before level 3)
    /// and only when PluginYG2's 180s cooldown timer has elapsed.
    /// </summary>
    public static void TryShowInterstitialOnTransition(int completedLevel)
    {
        if (completedLevel < MinLevelForAds || levelsCompletedSinceAd < LevelsBetweenAds)
            return;
        if (!YG2.isTimerAdvCompleted || YG2.nowAdsShow)
            return;

        levelsCompletedSinceAd = 0;
        YG2.InterstitialAdvShow();
    }

    /// <summary>
    /// Shows an interstitial ad on retry only after 4 retries on level 3+ and when cooldown allows.
    /// </summary>
    public static void NotifyRetryAndMaybeShowAd(int levelNumber)
    {
        retriesSinceAd++;
        if (levelNumber < MinLevelForAds || retriesSinceAd < RetriesBetweenAds)
            return;
        if (!YG2.isTimerAdvCompleted || YG2.nowAdsShow)
            return;

        retriesSinceAd = 0;
        YG2.InterstitialAdvShow();
    }
}
