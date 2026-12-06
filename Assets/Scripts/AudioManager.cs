using UnityEngine;
using UnityEngine.SceneManagement;
using YG;

/// <summary>
/// Persistent audio controller handling BGM, gameplay loops, UI/event SFX, mute persistence,
/// and focus/ad pause support for WebGL and Yandex Games.
/// </summary>
public class AudioManager : MonoBehaviour
{
    const string MutePrefKey = "AudioMuted";

    public static bool IsMuted { get; private set; }

    static AudioManager instance;
    static bool externalPaused;
    static bool appFocused = true;

    AudioSource musicSource;
    AudioSource trainSource;
    AudioSource drawSource;
    AudioSource sfxSource;

    AudioClip bgmMenuClip;
    AudioClip bgmGameClip;
    AudioClip trainClip;
    AudioClip drawClip;
    AudioClip clickClip;
    AudioClip coalClip;
    AudioClip winClip;
    AudioClip loseClip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;

        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AudioManager>();
        instance.Initialize();
    }

    void Initialize()
    {
        IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;

        bgmMenuClip = Resources.Load<AudioClip>("Audio/bgm_menu");
        bgmGameClip = Resources.Load<AudioClip>("Audio/bgm_loop");
        trainClip = Resources.Load<AudioClip>("Audio/train_loop");
        drawClip = Resources.Load<AudioClip>("Audio/draw_loop");
        clickClip = Resources.Load<AudioClip>("Audio/sfx_click");
        coalClip = Resources.Load<AudioClip>("Audio/sfx_coal");
        winClip = Resources.Load<AudioClip>("Audio/sfx_win");
        loseClip = Resources.Load<AudioClip>("Audio/sfx_lose");

        musicSource = CreateSource(loop: true, volume: 0.28f, clip: null);
        trainSource = CreateSource(loop: true, volume: 0.42f, clip: trainClip);
        drawSource = CreateSource(loop: true, volume: 0.38f, clip: drawClip);
        sfxSource = CreateSource(loop: false, volume: 1.0f, clip: null);

        ApplyMuteState();
        ApplyPauseState();

        UpdateMusicForScene(SceneManager.GetActiveScene());

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        YG2.onGetSDKData -= HandleSDKData;
        YG2.onGetSDKData += HandleSDKData;
        if (YG2.isSDKEnabled) HandleSDKData();
    }

    void HandleSDKData()
    {
        if (YG2.saves == null || YG2.saves.idSave <= 0) return;
        IsMuted = YG2.saves.audioMuted;
        PlayerPrefs.SetInt(MutePrefKey, IsMuted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMuteState();
    }

    AudioSource CreateSource(bool loop, float volume, AudioClip clip)
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.loop = loop;
        src.volume = volume;
        src.clip = clip;
        return src;
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            YG2.onGetSDKData -= HandleSDKData;
            instance = null;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetTrainRunning(false);
        SetDrawingActive(false);
        UpdateMusicForScene(scene);
    }

    void UpdateMusicForScene(Scene scene)
    {
        if (musicSource == null) return;
        AudioClip target = ProgressManager.GetLevelNumber(scene) > 0
            ? bgmGameClip
            : (bgmMenuClip != null ? bgmMenuClip : bgmGameClip);

        if (target == null) return;
        if (musicSource.clip != target || !musicSource.isPlaying)
        {
            musicSource.clip = target;
            musicSource.Play();
        }
    }

    void OnApplicationFocus(bool hasFocus)
    {
        appFocused = hasFocus;
        ApplyPauseState();
    }

    void OnApplicationPause(bool pauseStatus)
    {
        appFocused = !pauseStatus;
        ApplyPauseState();
    }

    public static void ToggleMute() => SetMuted(!IsMuted);

    public static void SetMuted(bool muted)
    {
        IsMuted = muted;
        PlayerPrefs.SetInt(MutePrefKey, muted ? 1 : 0);
        PlayerPrefs.Save();
        if (YG2.saves != null)
        {
            YG2.saves.audioMuted = muted;
            if (YG2.isSDKEnabled) YG2.SaveProgress();
        }
        if (instance != null) instance.ApplyMuteState();
    }

    public static void SetExternalPause(bool paused)
    {
        externalPaused = paused;
        ApplyPauseState();
    }

    public static void PlayClick() => PlayOneShot(instance != null ? instance.clickClip : null, 0.75f);
    public static void PlayCoal() => PlayOneShot(instance != null ? instance.coalClip : null, 0.80f);
    public static void PlayWin() => PlayOneShot(instance != null ? instance.winClip : null, 0.85f);
    public static void PlayLose() => PlayOneShot(instance != null ? instance.loseClip : null, 0.85f);

    public static void SetTrainRunning(bool running)
    {
        if (instance == null) return;
        SetLoopActive(instance.trainSource, running);
    }

    public static void SetDrawingActive(bool drawing)
    {
        if (instance == null) return;
        SetLoopActive(instance.drawSource, drawing);
    }

    /// <summary>
    /// Diagnostic helper returning whether all 8 clips loaded from Resources/Audio.
    /// </summary>
    public static bool AreAllClipsLoaded()
    {
        if (instance == null) return false;
        return instance.bgmMenuClip != null
            && instance.bgmGameClip != null
            && instance.trainClip != null
            && instance.drawClip != null
            && instance.clickClip != null
            && instance.coalClip != null
            && instance.winClip != null
            && instance.loseClip != null;
    }

    void ApplyMuteState()
    {
        if (musicSource != null) musicSource.mute = IsMuted;
        if (trainSource != null) trainSource.mute = IsMuted;
        if (drawSource != null) drawSource.mute = IsMuted;
        if (sfxSource != null) sfxSource.mute = IsMuted;
    }

    static void ApplyPauseState()
    {
        AudioListener.pause = externalPaused || !appFocused;
    }

    static void SetLoopActive(AudioSource src, bool active)
    {
        if (src == null || src.clip == null) return;
        if (active)
        {
            if (!src.isPlaying) src.Play();
        }
        else if (src.isPlaying)
        {
            src.Stop();
        }
    }

    static void PlayOneShot(AudioClip clip, float volumeScale)
    {
        if (instance == null || instance.sfxSource == null || clip == null) return;
        instance.sfxSource.PlayOneShot(clip, volumeScale);
    }
}
