using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drives the centered paper-sketch Main Menu, looping bumpy-track train backdrop,
/// and first-launch cinematic camera zoom into Level 1.
/// </summary>
public class MenuController : MonoBehaviour
{
    const float TrainSpeed = 2.6f;
    const float CrateTrailDistance = 2.05f;
    const int TrackSamples = 80;
    const float TrackSpanHalf = 15f;

    public Transform trainTransform;
    public Transform crateTransform;
    public Material trackMaterial;
    public Sprite treeSprite;
    public GameObject grass1Prefab;
    public GameObject grass2Prefab;

    struct BackdropProp
    {
        public Transform Transform;
        public float X;
        public float YOffset;
    }

    readonly List<BackdropProp> props = new List<BackdropProp>();
    readonly List<Transform> wheels = new List<Transform>();

    Camera mainCam;
    LineRenderer trackLine;
    CanvasGroup menuCanvasGroup;
    RectTransform menuRootRt;

    float trainX;
    float camPanLerp;
    bool launching;

    static float TrackY(float x)
    {
        return -2.95f + 0.44f * Mathf.Sin(x * 0.27f) + 0.20f * Mathf.Sin(x * 0.68f + 1.1f);
    }

    static float TrackAngleDeg(float x)
    {
        float dy = TrackY(x + 0.25f) - TrackY(x - 0.25f);
        return Mathf.Atan2(dy, 0.5f) * Mathf.Rad2Deg;
    }

    void Start()
    {
        mainCam = Camera.main;
        BuildMenuUI();
        SetupTrainAndCrate();
        SetupTrackLine();
        SetupProps();
        UpdateBackdrop(0f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        trainX += TrainSpeed * dt;
        UpdateBackdrop(dt);
    }

    void BuildMenuUI()
    {
        Canvas canvas = LevelUI.EnsureOverlayCanvas();
        Transform root = canvas.transform;

        var existing = root.Find("MenuUIRoot");
        if (existing != null) Destroy(existing.gameObject);

        var uiGo = new GameObject("MenuUIRoot", typeof(RectTransform), typeof(CanvasGroup));
        uiGo.transform.SetParent(root, false);
        menuRootRt = uiGo.GetComponent<RectTransform>();
        menuRootRt.anchorMin = Vector2.zero;
        menuRootRt.anchorMax = Vector2.one;
        menuRootRt.offsetMin = Vector2.zero;
        menuRootRt.offsetMax = Vector2.zero;
        menuCanvasGroup = uiGo.GetComponent<CanvasGroup>();

        Color titleInk = new Color(0.15f, 0.15f, 0.15f, 1f);
        var titleTxt = LevelUI.CreateText(menuRootRt, "Title", "SKETCH TRAIN", 60, FontStyle.Bold, titleInk,
            TextAnchor.MiddleCenter, new Vector2(0.10f, 0.78f), new Vector2(0.90f, 0.95f), Vector2.zero, Vector2.zero);
        GameLocalization.EnableBestFit(titleTxt, 28);
        GameLocalization.AttachLanguageYG(titleTxt, "SKETCH TRAIN", "НАРИСОВАННЫЙ ПОЕЗД", "ÇİZİM TRENİ");

        // Hand-drawn ink underline bar beneath title
        var barGo = new GameObject("TitleUnderline", typeof(RectTransform), typeof(Image));
        barGo.transform.SetParent(menuRootRt, false);
        var barRt = barGo.GetComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0.5f, 0.775f);
        barRt.anchorMax = new Vector2(0.5f, 0.775f);
        barRt.pivot = new Vector2(0.5f, 0.5f);
        barRt.sizeDelta = new Vector2(320f, 5f);
        var barImg = barGo.GetComponent<Image>();
        barImg.color = titleInk;
        barImg.raycastTarget = false;

        Sprite btnSprite = LevelUI.GetButtonSprite();

        var playBtn = CreateCenteredButton(menuRootRt, "PlayButton", "PLAY", 23, btnSprite,
            new Vector2(0.5f, 0.675f), new Vector2(240f, 56f), OnPlayClicked);
        var playTxt = playBtn.GetComponentInChildren<Text>();
        GameLocalization.EnableBestFit(playTxt, 14);
        GameLocalization.AttachLanguageYG(playTxt, "PLAY", "ИГРАТЬ", "OYNA");

        var creditsBtn = CreateCenteredButton(menuRootRt, "CreditsButton", "CREDITS", 18, btnSprite,
            new Vector2(0.5f, 0.575f), new Vector2(196f, 46f), () =>
            {
                if (!launching) SceneTransition.LoadScene("Credits");
            });
        var creditsTxt = creditsBtn.GetComponentInChildren<Text>();
        GameLocalization.EnableBestFit(creditsTxt, 12);
        GameLocalization.AttachLanguageYG(creditsTxt, "CREDITS", "ТИТРЫ", "EMEĞİ GEÇENLER");

        Text soundLabel = null;
        var soundBtn = CreateCenteredButton(menuRootRt, "SoundButton", GameLocalization.SoundLabel(AudioManager.IsMuted), 16, btnSprite,
            new Vector2(0.5f, 0.485f), new Vector2(168f, 42f), () =>
            {
                AudioManager.ToggleMute();
                if (soundLabel != null) soundLabel.text = GameLocalization.SoundLabel(AudioManager.IsMuted);
            });
        soundLabel = soundBtn.GetComponentInChildren<Text>();
        GameLocalization.EnableBestFit(soundLabel, 11);
        GameLocalization.BindDynamic(this, () =>
        {
            if (soundLabel != null) soundLabel.text = GameLocalization.SoundLabel(AudioManager.IsMuted);
        });
    }

    static Button CreateCenteredButton(
        Transform parent, string name, string label, int fontSize, Sprite sprite,
        Vector2 anchor, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        var btn = LevelUI.CreateSketchButton(parent, name, label, fontSize, FontStyle.Bold, sprite,
            anchor, anchor, Vector2.zero, Vector2.zero, onClick);
        var rt = btn.GetComponent<RectTransform>();
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        return btn;
    }

    void SetupTrainAndCrate()
    {
        DisablePhysicsAndCollectWheels(trainTransform);
        DisablePhysicsAndCollectWheels(crateTransform);

        if (trainTransform != null)
        {
            var ps = trainTransform.GetComponentInChildren<ParticleSystem>();
            if (ps != null && !ps.isPlaying) ps.Play();
        }
    }

    void DisablePhysicsAndCollectWheels(Transform root)
    {
        if (root == null) return;

        foreach (var rb in root.GetComponentsInChildren<Rigidbody2D>(true))
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.simulated = false;
        }
        foreach (var col in root.GetComponentsInChildren<Collider2D>(true)) col.enabled = false;
        foreach (var j in root.GetComponentsInChildren<Joint2D>(true)) j.enabled = false;

        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.IndexOf("Wheel", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                wheels.Add(t);
            }
        }
    }

    void SetupTrackLine()
    {
        var go = new GameObject("MenuTrackLine");
        go.transform.SetParent(transform, false);
        trackLine = go.AddComponent<LineRenderer>();
        trackLine.useWorldSpace = true;
        trackLine.positionCount = TrackSamples;
        trackLine.startWidth = 0.13f;
        trackLine.endWidth = 0.13f;
        trackLine.numCapVertices = 4;
        trackLine.sortingLayerName = "Coal";
        trackLine.sortingOrder = 0;

        var mat = trackMaterial != null ? trackMaterial : new Material(Shader.Find("Sprites/Default"));
        trackLine.sharedMaterial = mat;
        Color railColor = new Color(0.24f, 0.24f, 0.24f, 1f);
        trackLine.startColor = railColor;
        trackLine.endColor = railColor;
    }

    void SetupProps()
    {
        float startCamX = trainX + 1.4f;
        for (int i = 0; i < 6; i++)
        {
            float x = startCamX - 13f + i * 5.3f + (i % 2 == 0 ? 0.5f : -0.4f);
            if (treeSprite == null) continue;
            var go = new GameObject($"MenuTree_{i}", typeof(SpriteRenderer));
            go.transform.SetParent(transform, false);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = treeSprite;
            sr.sortingLayerName = "Train";
            sr.sortingOrder = 0;
            props.Add(new BackdropProp { Transform = go.transform, X = x, YOffset = 0.80f });
        }

        for (int i = 0; i < 8; i++)
        {
            float x = startCamX - 14f + i * 4.0f;
            var prefab = (i % 2 == 0) ? grass1Prefab : grass2Prefab;
            if (prefab == null) continue;
            var go = Instantiate(prefab, transform);
            go.name = $"MenuGrass_{i}";
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerName = "Train";
                sr.sortingOrder = 0;
            }
            props.Add(new BackdropProp { Transform = go.transform, X = x, YOffset = 0.28f });
        }
    }

    void UpdateBackdrop(float dt)
    {
        if (trainTransform != null)
        {
            trainTransform.position = new Vector3(trainX, TrackY(trainX) + 0.98f, 0f);
            trainTransform.rotation = Quaternion.Euler(0f, 0f, TrackAngleDeg(trainX));
        }

        if (crateTransform != null)
        {
            float crateX = trainX - CrateTrailDistance;
            crateTransform.position = new Vector3(crateX, TrackY(crateX) + 0.68f, 0f);
            crateTransform.rotation = Quaternion.Euler(0f, 0f, TrackAngleDeg(crateX));
        }

        if (dt > 0f)
        {
            float wheelRot = -TrainSpeed * 58f * dt;
            for (int i = 0; i < wheels.Count; i++)
            {
                if (wheels[i] != null) wheels[i].Rotate(0f, 0f, wheelRot);
            }
        }

        float baseCamX = trainX + 1.4f;
        if (mainCam != null)
        {
            Vector3 target = launching
                ? new Vector3(trainX + 0.4f, TrackY(trainX) + 0.98f + 0.25f, -10f)
                : new Vector3(baseCamX, 0f, -10f);
            Vector3 cruise = new Vector3(baseCamX, 0f, -10f);
            mainCam.transform.position = Vector3.Lerp(cruise, target, camPanLerp);
        }

        float camX = mainCam != null ? mainCam.transform.position.x : baseCamX;

        if (trackLine != null)
        {
            float minX = camX - TrackSpanHalf;
            float maxX = camX + TrackSpanHalf;
            for (int i = 0; i < TrackSamples; i++)
            {
                float x = Mathf.Lerp(minX, maxX, i / (float)(TrackSamples - 1));
                trackLine.SetPosition(i, new Vector3(x, TrackY(x), 0f));
            }
        }

        for (int i = 0; i < props.Count; i++)
        {
            var p = props[i];
            if (p.X < camX - TrackSpanHalf) p.X += 32f;
            p.Transform.position = new Vector3(p.X, TrackY(p.X) + p.YOffset, 0f);
            props[i] = p;
        }
    }

    public void OnPlayClicked()
    {
        if (SceneTransition.IsTransitioning || launching) return;

        if (!ProgressManager.HasStartedGame())
        {
            launching = true;
            ProgressManager.MarkGameStarted();
            StartCoroutine(FirstLaunchZoomRoutine());
        }
        else
        {
            ProgressManager.LoadLevelSelect();
        }
    }

    public void TriggerFirstLaunchZoom()
    {
        if (SceneTransition.IsTransitioning || launching) return;
        launching = true;
        ProgressManager.MarkGameStarted();
        StartCoroutine(FirstLaunchZoomRoutine());
    }

    IEnumerator FirstLaunchZoomRoutine()
    {
        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.blocksRaycasts = false;
            menuCanvasGroup.interactable = false;
        }

        AudioManager.SetTrainRunning(true);

        // Slide & fade menu out over 0.45s
        float uiDur = 0.45f;
        float uiElapsed = 0f;
        Vector2 startPos = menuRootRt != null ? menuRootRt.anchoredPosition : Vector2.zero;
        while (uiElapsed < uiDur)
        {
            uiElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(uiElapsed / uiDur);
            float smooth = t * t * (3f - 2f * t);
            if (menuCanvasGroup != null) menuCanvasGroup.alpha = 1f - smooth;
            if (menuRootRt != null) menuRootRt.anchoredPosition = startPos + new Vector2(0f, 36f * smooth);
            yield return null;
        }
        if (menuCanvasGroup != null) menuCanvasGroup.alpha = 0f;

        // Smooth camera zoom onto the rolling train over 0.95s
        float zoomDur = 0.95f;
        float zoomElapsed = 0f;
        float startOrtho = mainCam != null ? mainCam.orthographicSize : 5f;
        while (zoomElapsed < zoomDur)
        {
            zoomElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(zoomElapsed / zoomDur);
            float smooth = t * t * (3f - 2f * t);
            camPanLerp = smooth;
            if (mainCam != null) mainCam.orthographicSize = Mathf.Lerp(startOrtho, 2.75f, smooth);
            yield return null;
        }
        camPanLerp = 1f;
        if (mainCam != null) mainCam.orthographicSize = 2.75f;

        SceneTransition.LoadScene("Level 1", 0.35f, 0.45f);
    }
}
