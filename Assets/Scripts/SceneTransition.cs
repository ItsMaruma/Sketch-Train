using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent paper-white crossfade transition overlay between scenes.
/// </summary>
public class SceneTransition : MonoBehaviour
{
    public static bool IsTransitioning { get; private set; }

    static SceneTransition instance;

    CanvasGroup overlayGroup;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;

        var go = new GameObject("SceneTransition");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SceneTransition>();
        instance.BuildOverlay();
    }

    void BuildOverlay()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        gameObject.AddComponent<GraphicRaycaster>();

        var imgGo = new GameObject("FadePaper", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        imgGo.transform.SetParent(transform, false);
        var rt = imgGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = imgGo.GetComponent<Image>();
        img.color = Color.white;
        img.raycastTarget = true;

        overlayGroup = imgGo.GetComponent<CanvasGroup>();
        overlayGroup.alpha = 0f;
        overlayGroup.blocksRaycasts = false;
        overlayGroup.interactable = false;
    }

    public static void LoadScene(string sceneName, float fadeOut = 0.30f, float fadeIn = 0.38f)
    {
        if (IsTransitioning) return;
        if (instance == null)
        {
            SceneManager.LoadScene(sceneName);
            return;
        }
        instance.StartCoroutine(instance.TransitionRoutine(sceneName, -1, fadeOut, fadeIn));
    }

    public static void LoadScene(int buildIndex, float fadeOut = 0.30f, float fadeIn = 0.38f)
    {
        if (IsTransitioning) return;
        if (instance == null)
        {
            SceneManager.LoadScene(buildIndex);
            return;
        }
        instance.StartCoroutine(instance.TransitionRoutine(null, buildIndex, fadeOut, fadeIn));
    }

    IEnumerator TransitionRoutine(string sceneName, int buildIndex, float fadeOut, float fadeIn)
    {
        IsTransitioning = true;
        overlayGroup.blocksRaycasts = true;

        yield return Fade(0f, 1f, fadeOut);

        AsyncOperation op = sceneName != null
            ? SceneManager.LoadSceneAsync(sceneName)
            : SceneManager.LoadSceneAsync(buildIndex);

        if (op != null)
        {
            while (!op.isDone) yield return null;
        }

        // Wait one frame so newly loaded scene UI & camera settle before fading in
        yield return null;

        // Hold curtain until any platform ad/pause closes
        while (YandexGamesBridge.IsBlockedByPlatform) yield return null;

        yield return Fade(1f, 0f, fadeIn);

        overlayGroup.blocksRaycasts = false;
        IsTransitioning = false;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            overlayGroup.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = t * t * (3f - 2f * t);
            overlayGroup.alpha = Mathf.Lerp(from, to, smooth);
            yield return null;
        }
        overlayGroup.alpha = to;
    }
}
