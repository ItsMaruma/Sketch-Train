using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Runtime paper-sketch HUD (level badge + Menu button) and Win/Lose overlays for gameplay levels.
/// </summary>
public class LevelUI : MonoBehaviour
{
    public static bool IsOverlayOpen { get; private set; }

    internal static readonly Color InkColor = new Color(0.20f, 0.20f, 0.20f, 1f);
    internal static readonly Color PaperWhite = Color.white;
    static readonly Color PaperBackdrop = new Color(1f, 1f, 1f, 0.80f);

    static LevelUI instance;
    static bool levelWon;
    static bool levelLost;
    static Font cachedFont;
    static Sprite cachedBoxSprite;
    static Sprite cachedButtonSprite;

    GameObject winPanel;
    GameObject losePanel;
    Text winTitleText;
    Text winCoalText;
    Text nextButtonLabel;
    int currentLevel;
    int lastCoalCollected;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        IsOverlayOpen = false;
        levelWon = false;
        levelLost = false;
        instance = null;

        int level = ProgressManager.GetLevelNumber(scene);
        if (level <= 0)
        {
            if (scene.name == "Credits")
            {
                var creditsHost = new GameObject("CreditsNavUI");
                creditsHost.AddComponent<LevelUI>().BuildCreditsBack();
            }
            return;
        }

        var host = new GameObject("LevelUI");
        instance = host.AddComponent<LevelUI>();
        instance.Build(level);
    }

    void BuildCreditsBack()
    {
        Canvas canvas = EnsureOverlayCanvas();
        var backBtn = CreateSketchButton(canvas.transform, "CreditsBackButton", "BACK", 16, FontStyle.Bold, GetButtonSprite(),
            new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero, ProgressManager.LoadMenu);
        var rt = backBtn.GetComponent<RectTransform>();
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(12f, -12f);
        rt.sizeDelta = new Vector2(96f, 38f);
        var txt = backBtn.GetComponentInChildren<Text>();
        GameLocalization.EnableBestFit(txt, 11);
        GameLocalization.AttachLanguageYG(txt, "BACK", "НАЗАД", "GERİ");
    }

    public static void MarkLevelWon() => levelWon = true;

    public static void ShowWin(int levelNumber, int coalCollected)
    {
        if (instance == null || levelLost) return;
        levelWon = true;
        IsOverlayOpen = true;
        instance.lastCoalCollected = coalCollected;
        YandexGamesBridge.NotifyLevelCompleted(levelNumber);
        instance.losePanel.SetActive(false);
        instance.RefreshWinOverlayTexts();
        instance.winPanel.SetActive(true);
    }

    public static void ShowLose()
    {
        if (instance == null || levelWon || levelLost) return;
        levelLost = true;
        IsOverlayOpen = true;
        YandexGamesBridge.NotifyLevelEnded();
        instance.winPanel.SetActive(false);
        instance.losePanel.SetActive(true);
    }

    void RefreshWinOverlayTexts()
    {
        if (winTitleText != null)
            winTitleText.text = GameLocalization.FormatLevelComplete(currentLevel);
        if (winCoalText != null)
            winCoalText.text = GameLocalization.FormatCoalCollected(lastCoalCollected);
        if (nextButtonLabel != null)
        {
            nextButtonLabel.text = currentLevel >= ProgressManager.TotalLevels
                ? GameLocalization.Pick("CREDITS", "ТИТРЫ", "EMEĞİ GEÇENLER")
                : GameLocalization.Pick("NEXT LEVEL", "ДАЛЕЕ", "SONRAKİ SEVİYE");
        }
    }

    void Build(int level)
    {
        currentLevel = level;
        Canvas canvas = EnsureOverlayCanvas();
        Transform root = canvas.transform;

        // Top-left compact paper-sketch HUD (ends at x=262, leaving a clean gap before centered Ink Bottle)
        var badge = CreateSketchPanel(root, "LevelBadgeBox", GetBoxSprite(), PaperWhite);
        var badgeRt = badge.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0f, 1f);
        badgeRt.anchorMax = new Vector2(0f, 1f);
        badgeRt.pivot = new Vector2(0f, 1f);
        badgeRt.anchoredPosition = new Vector2(12f, -12f);
        badgeRt.sizeDelta = new Vector2(78f, 38f);
        var badgeTxt = CreateText(badge.transform, "LevelBadge", GameLocalization.FormatLevelShort(level), 16, FontStyle.Bold, InkColor, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        GameLocalization.EnableBestFit(badgeTxt, 11);
        GameLocalization.BindDynamic(this, () =>
        {
            if (badgeTxt != null) badgeTxt.text = GameLocalization.FormatLevelShort(currentLevel);
        });

        var menuBtn = CreateSketchButton(root, "MenuHudButton", "MENU", 15, FontStyle.Bold, GetBoxSprite(),
            new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero,
            ProgressManager.LoadLevelSelect);
        var menuRt = menuBtn.GetComponent<RectTransform>();
        menuRt.pivot = new Vector2(0f, 1f);
        menuRt.anchoredPosition = new Vector2(96f, -12f);
        menuRt.sizeDelta = new Vector2(78f, 38f);
        var menuTxt = menuBtn.GetComponentInChildren<Text>();
        GameLocalization.EnableBestFit(menuTxt, 10);
        GameLocalization.AttachLanguageYG(menuTxt, "MENU", "МЕНЮ", "MENÜ");

        Text soundLabel = null;
        var soundBtn = CreateSketchButton(root, "SoundHudButton", GameLocalization.SoundLabel(AudioManager.IsMuted), 14,
            FontStyle.Bold, GetBoxSprite(), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero, () =>
            {
                AudioManager.ToggleMute();
                if (soundLabel != null) soundLabel.text = GameLocalization.SoundLabel(AudioManager.IsMuted);
            });
        soundLabel = soundBtn.GetComponentInChildren<Text>();
        var soundRt = soundBtn.GetComponent<RectTransform>();
        soundRt.pivot = new Vector2(0f, 1f);
        soundRt.anchoredPosition = new Vector2(180f, -12f);
        soundRt.sizeDelta = new Vector2(82f, 38f);
        GameLocalization.EnableBestFit(soundLabel, 9);
        GameLocalization.BindDynamic(this, () =>
        {
            if (soundLabel != null) soundLabel.text = GameLocalization.SoundLabel(AudioManager.IsMuted);
        });

        NormalizeSceneHud(root);

        // Win overlay
        winPanel = CreateModalCard(root, "WinPanel", new Vector2(440f, 270f), out Transform winCard);
        winTitleText = CreateText(winCard, "WinTitle", GameLocalization.FormatLevelComplete(level), 30, FontStyle.Bold, InkColor,
            TextAnchor.MiddleCenter, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.90f), Vector2.zero, Vector2.zero);
        GameLocalization.EnableBestFit(winTitleText, 18);

        winCoalText = CreateText(winCard, "WinCoal", GameLocalization.FormatCoalCollected(0), 22, FontStyle.Normal, InkColor,
            TextAnchor.MiddleCenter, new Vector2(0.06f, 0.52f), new Vector2(0.94f, 0.68f), Vector2.zero, Vector2.zero);
        GameLocalization.EnableBestFit(winCoalText, 14);

        var nextBtn = CreateSketchButton(winCard, "NextButton", "NEXT LEVEL", 22, FontStyle.Bold, GetButtonSprite(),
            new Vector2(0.10f, 0.28f), new Vector2(0.90f, 0.48f), Vector2.zero, Vector2.zero, () =>
            {
                YandexGamesBridge.TryShowInterstitialOnTransition(currentLevel);
                ProgressManager.LoadLevel(currentLevel + 1);
            });
        nextButtonLabel = nextBtn.GetComponentInChildren<Text>();
        GameLocalization.EnableBestFit(nextButtonLabel, 14);
        GameLocalization.BindDynamic(this, RefreshWinOverlayTexts);

        var replayBtn = CreateSketchButton(winCard, "ReplayButton", "REPLAY", 19, FontStyle.Bold, GetButtonSprite(),
            new Vector2(0.10f, 0.08f), new Vector2(0.48f, 0.24f), Vector2.zero, Vector2.zero, () =>
            {
                YandexGamesBridge.NotifyRetryAndMaybeShowAd(currentLevel);
                ProgressManager.LoadLevel(currentLevel);
            });
        var replayTxt = replayBtn.GetComponentInChildren<Text>();
        GameLocalization.EnableBestFit(replayTxt, 12);
        GameLocalization.AttachLanguageYG(replayTxt, "REPLAY", "ЗАНОВО", "TEKRAR");

        var winLevelsBtn = CreateSketchButton(winCard, "WinLevelsButton", "LEVELS", 19, FontStyle.Bold, GetButtonSprite(),
            new Vector2(0.52f, 0.08f), new Vector2(0.90f, 0.24f), Vector2.zero, Vector2.zero,
            ProgressManager.LoadLevelSelect);
        var winLevelsTxt = winLevelsBtn.GetComponentInChildren<Text>();
        GameLocalization.EnableBestFit(winLevelsTxt, 12);
        GameLocalization.AttachLanguageYG(winLevelsTxt, "LEVELS", "УРОВНИ", "SEVİYELER");
        winPanel.SetActive(false);

        // Lose overlay
        losePanel = CreateModalCard(root, "LosePanel", new Vector2(400f, 230f), out Transform loseCard);
        var loseTitleTxt = CreateText(loseCard, "LoseTitle", "TRAIN DERAILED!", 30, FontStyle.Bold, InkColor, TextAnchor.MiddleCenter,
            new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.88f), Vector2.zero, Vector2.zero);
        GameLocalization.EnableBestFit(loseTitleTxt, 16);
        GameLocalization.AttachLanguageYG(loseTitleTxt, "TRAIN DERAILED!", "ПОЕЗД СОШЁЛ С РЕЛЬСОВ!", "TREN RAYDAN ÇIKTI!");

        var retryBtn = CreateSketchButton(loseCard, "RetryButton", "RETRY", 22, FontStyle.Bold, GetButtonSprite(),
            new Vector2(0.14f, 0.34f), new Vector2(0.86f, 0.56f), Vector2.zero, Vector2.zero, () =>
            {
                YandexGamesBridge.NotifyRetryAndMaybeShowAd(currentLevel);
                ProgressManager.LoadLevel(currentLevel);
            });
        var retryTxt = retryBtn.GetComponentInChildren<Text>();
        GameLocalization.EnableBestFit(retryTxt, 14);
        GameLocalization.AttachLanguageYG(retryTxt, "RETRY", "ЗАНОВО", "TEKRAR DENE");

        var loseLevelsBtn = CreateSketchButton(loseCard, "LoseLevelsButton", "LEVELS", 19, FontStyle.Bold, GetButtonSprite(),
            new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.30f), Vector2.zero, Vector2.zero,
            ProgressManager.LoadLevelSelect);
        var loseLevelsTxt = loseLevelsBtn.GetComponentInChildren<Text>();
        GameLocalization.EnableBestFit(loseLevelsTxt, 12);
        GameLocalization.AttachLanguageYG(loseLevelsTxt, "LEVELS", "УРОВНИ", "SEVİYELER");
        losePanel.SetActive(false);
    }

    static void NormalizeSceneHud(Transform root)
    {
        if (root.Find("Ink Bottle") is RectTransform inkRt)
            inkRt.anchoredPosition = new Vector2(0f, -24f);

        if (root.Find("Button") is RectTransform restartRt && restartRt.GetComponent<Button>() != null)
        {
            restartRt.anchorMin = Vector2.one;
            restartRt.anchorMax = Vector2.one;
            restartRt.pivot = Vector2.one;
            restartRt.anchoredPosition = new Vector2(-12f, -12f);
            restartRt.sizeDelta = new Vector2(48f, 48f);
            if (restartRt.TryGetComponent<Image>(out var img))
                img.preserveAspect = true;
        }
    }

    internal static Font GetFont()
    {
        if (cachedFont == null) cachedFont = Resources.Load<Font>("UI/GameFont");
        if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return cachedFont;
    }

    internal static Sprite GetBoxSprite()
    {
        if (cachedBoxSprite == null) cachedBoxSprite = Resources.Load<Sprite>("UI/SketchBox");
        return cachedBoxSprite;
    }

    internal static Sprite GetButtonSprite()
    {
        if (cachedButtonSprite == null) cachedButtonSprite = Resources.Load<Sprite>("UI/SketchButton");
        return cachedButtonSprite;
    }

    internal static Canvas EnsureOverlayCanvas()
    {
        EnsureEventSystem();

        Scene activeScene = SceneManager.GetActiveScene();
        foreach (var candidate in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (candidate.gameObject.scene != activeScene) continue;
            if (candidate.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            if (candidate.GetComponent<SceneTransition>() != null) continue;

            if (candidate.GetComponent<GraphicRaycaster>() == null)
                candidate.gameObject.AddComponent<GraphicRaycaster>();
            return candidate;
        }

        var go = new GameObject("OverlayCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    internal static GameObject CreateModalCard(Transform parent, string name, Vector2 cardSize, out Transform cardTransform)
    {
        var backdrop = new GameObject(name, typeof(RectTransform), typeof(Image));
        backdrop.transform.SetParent(parent, false);
        var bdRt = backdrop.GetComponent<RectTransform>();
        bdRt.anchorMin = Vector2.zero;
        bdRt.anchorMax = Vector2.one;
        bdRt.offsetMin = Vector2.zero;
        bdRt.offsetMax = Vector2.zero;
        backdrop.GetComponent<Image>().color = PaperBackdrop;

        var card = CreateSketchPanel(backdrop.transform, "Card", GetBoxSprite(), PaperWhite);
        var cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = cardSize;
        cardTransform = card.transform;
        return backdrop;
    }

    internal static GameObject CreateSketchPanel(Transform parent, string name, Sprite sprite, Color tint, float ppuMultiplier = 1.6f)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        img.pixelsPerUnitMultiplier = ppuMultiplier;
        img.color = tint;
        return go;
    }

    internal static Text CreateText(
        Transform parent, string name, string content, int fontSize, FontStyle style, Color color,
        TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        var txt = go.GetComponent<Text>();
        txt.font = GetFont();
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.alignment = alignment;
        txt.color = color;
        txt.raycastTarget = false;
        return txt;
    }

    internal static Button CreateSketchButton(
        Transform parent, string name, string label, int fontSize, FontStyle style, Sprite sprite,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        img.pixelsPerUnitMultiplier = 2.0f;
        img.color = PaperWhite;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = new ColorBlock
        {
            normalColor = Color.white,
            highlightedColor = new Color(0.93f, 0.93f, 0.93f, 1f),
            pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f),
            selectedColor = new Color(0.93f, 0.93f, 0.93f, 1f),
            disabledColor = new Color(1f, 1f, 1f, 0.45f),
            colorMultiplier = 1f,
            fadeDuration = 0.08f
        };
        btn.onClick.AddListener(() =>
        {
            AudioManager.PlayClick();
            onClick?.Invoke();
        });

        if (!string.IsNullOrEmpty(label))
        {
            CreateText(go.transform, "Label", label, fontSize, style, InkColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f));
        }
        return btn;
    }
}
