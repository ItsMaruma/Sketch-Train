using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handles player track drawing, distance-based ink consumption, and launching the train on release.
/// </summary>
public class LineManager : MonoBehaviour
{
    const float InkPerUnitScale = 0.15f;

    public GameObject linePrefab;
    public LineBehaviour activeLine;
    public Slider inkBottle;
    public int maxInk, decreasingSpeed, increasingSpeed;
    public Rigidbody2D shipRb;

    Camera mainCamera;
    CameraBehaviour cameraBehaviour;
    float lastDrawTime = -1f;

    float InkCostPerUnit => Mathf.Max(0.01f, decreasingSpeed * InkPerUnitScale);

    void Start()
    {
        mainCamera = Camera.main;
        cameraBehaviour = mainCamera != null ? mainCamera.GetComponent<CameraBehaviour>() : null;

        if (inkBottle != null)
        {
            inkBottle.maxValue = maxInk;
            inkBottle.value = maxInk;
        }
    }

    void Update()
    {
        if (LevelUI.IsOverlayOpen || YandexGamesBridge.IsBlockedByPlatform || mainCamera == null || inkBottle == null)
        {
            AudioManager.SetDrawingActive(false);
            return;
        }

        if (Input.GetMouseButtonDown(0) && !IsPointerOverUI() && Input.touchCount <= 1 && inkBottle.value > 0f)
        {
            GameObject line = Instantiate(linePrefab);
            activeLine = line.GetComponent<LineBehaviour>();
        }

        if (activeLine != null && inkBottle.value > 0f && Input.touchCount <= 1)
        {
            Vector2 mousePosition = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            float costPerUnit = InkCostPerUnit;
            float maxLength = inkBottle.value / costPerUnit;
            float drawn = activeLine.TryAddPoint(mousePosition, maxLength);
            if (drawn > 0f)
            {
                lastDrawTime = Time.unscaledTime;
                inkBottle.value = Mathf.Max(0f, inkBottle.value - drawn * costPerUnit);
            }
        }

        AudioManager.SetDrawingActive(activeLine != null && (Time.unscaledTime - lastDrawTime) < 0.08f);

        if (Input.GetMouseButtonUp(0) && activeLine != null)
        {
            activeLine = null;
            AudioManager.SetDrawingActive(false);
            if (cameraBehaviour != null) cameraBehaviour.cameraFollow();
            if (shipRb != null && shipRb.bodyType == RigidbodyType2D.Kinematic)
            {
                shipRb.bodyType = RigidbodyType2D.Dynamic;
                AudioManager.SetTrainRunning(true);
            }
        }
    }

    static bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;
        if (Input.touchCount > 0) return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
        return EventSystem.current.IsPointerOverGameObject();
    }

    public void restartScene()
    {
        AudioManager.PlayClick();
        SceneTransition.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
