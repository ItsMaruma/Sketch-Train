using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the paper-sketch Level Select screen inside LevelSelect.unity's Canvas.
/// </summary>
public class LevelSelectUI : MonoBehaviour
{
    static readonly Color LockedInk = new Color(0.55f, 0.55f, 0.55f, 1f);

    void Start()
    {
        Build();
    }

    void Build()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = LevelUI.EnsureOverlayCanvas();
        Transform root = canvas.transform;

        for (int i = root.childCount - 1; i >= 0; i--)
        {
            if (root.GetChild(i).name.StartsWith("LS_"))
                Destroy(root.GetChild(i).gameObject);
        }

        int unlocked = ProgressManager.GetUnlockedLevel();
        Sprite boxSprite = LevelUI.GetBoxSprite();
        Sprite buttonSprite = LevelUI.GetButtonSprite();

        // Header bar: Back (left), Title (center), Continue (right)
        LevelUI.CreateSketchButton(root, "LS_BackButton", "BACK", 20, FontStyle.Bold, buttonSprite,
            new Vector2(0.04f, 0.85f), new Vector2(0.18f, 0.94f), Vector2.zero, Vector2.zero,
            ProgressManager.LoadMenu);

        LevelUI.CreateText(root, "LS_Title", "SELECT LEVEL", 42, FontStyle.Bold, LevelUI.InkColor,
            TextAnchor.MiddleCenter, new Vector2(0.24f, 0.84f), new Vector2(0.72f, 0.96f), Vector2.zero, Vector2.zero);

        LevelUI.CreateSketchButton(root, "LS_ContinueButton", $"CONTINUE (LVL {unlocked})", 18, FontStyle.Bold, buttonSprite,
            new Vector2(0.74f, 0.85f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero,
            () => ProgressManager.LoadLevel(unlocked));

        // 3 rows x 4 columns grid for 12 levels
        const int cols = 4;
        const int rows = 3;
        float gridLeft = 0.06f, gridRight = 0.94f;
        float gridBottom = 0.07f, gridTop = 0.79f;
        float cellW = (gridRight - gridLeft) / cols;
        float cellH = (gridTop - gridBottom) / rows;
        float padX = 0.014f;
        float padY = 0.016f;

        for (int i = 0; i < ProgressManager.TotalLevels; i++)
        {
            int level = i + 1;
            int col = i % cols;
            int row = i / cols;

            float xMin = gridLeft + col * cellW + padX;
            float xMax = gridLeft + (col + 1) * cellW - padX;
            float yMax = gridTop - row * cellH - padY;
            float yMin = gridTop - (row + 1) * cellH + padY;

            bool isUnlocked = level <= unlocked;
            int bestCoal = ProgressManager.GetBestCoal(level);
            Color ink = isUnlocked ? LevelUI.InkColor : LockedInk;

            Button btn = LevelUI.CreateSketchButton(root, $"LS_Tile_{level}", null, 20, FontStyle.Bold, boxSprite,
                new Vector2(xMin, yMin), new Vector2(xMax, yMax), Vector2.zero, Vector2.zero,
                isUnlocked ? () => ProgressManager.LoadLevel(level) : null);

            btn.interactable = isUnlocked;

            LevelUI.CreateText(btn.transform, "Number", level.ToString(), 28, FontStyle.Bold, ink,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.50f), new Vector2(0.92f, 0.84f), Vector2.zero, Vector2.zero);

            string title = ProgressManager.GetLevelTitle(level);
            LevelUI.CreateText(btn.transform, "Title", title, 15, FontStyle.Bold, ink,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.52f), Vector2.zero, Vector2.zero);

            string sub = isUnlocked ? (bestCoal > 0 ? $"Coal: {bestCoal}" : "Ready") : "LOCKED";
            LevelUI.CreateText(btn.transform, "Sub", sub, 13, FontStyle.Normal, ink,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.31f), Vector2.zero, Vector2.zero);
        }
    }
}
