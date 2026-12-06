using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TrainStationBehaviour : MonoBehaviour
{
    public Animator animationCurtain;
    public Text coalCollectedText;
    public SurfaceEffector2D accelerator;
    public int coalCollected;

    bool levelCompleted;
    readonly HashSet<int> countedCoalIds = new HashSet<int>();

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            if (!levelCompleted)
            {
                levelCompleted = true;
                LevelUI.MarkLevelWon();
                AudioManager.SetTrainRunning(false);
                AudioManager.SetDrawingActive(false);
                AudioManager.PlayWin();
                if (accelerator != null) accelerator.speed = 0;

                Rigidbody2D trainRb = other.attachedRigidbody;
                if (trainRb != null) trainRb.linearDamping = 6f;

                StartCoroutine(nextLevel(trainRb));
            }
        }
        else if (other.gameObject.CompareTag("Coal"))
        {
            if (countedCoalIds.Add(other.GetInstanceID()))
            {
                coalCollected++;
                AudioManager.PlayCoal();
            }
        }
    }

    IEnumerator nextLevel(Rigidbody2D trainRb)
    {
        yield return new WaitForSeconds(0.8f);
        if (trainRb != null)
        {
            trainRb.linearVelocity = Vector2.zero;
            trainRb.angularVelocity = 0f;
            trainRb.bodyType = RigidbodyType2D.Kinematic;
        }
        CountStationPlatformCoal();
        int lvl = ProgressManager.GetLevelNumber(SceneManager.GetActiveScene());
        if (lvl > 0) ProgressManager.SaveLevelResult(lvl, coalCollected);
        if (animationCurtain != null) animationCurtain.SetBool("end", true);
        if (coalCollectedText != null)
        {
            coalCollectedText.enabled = true;
            coalCollectedText.text = GameLocalization.FormatCoalCollected(coalCollected);
        }
        yield return new WaitForSeconds(0.8f);
        LevelUI.ShowWin(lvl > 0 ? lvl : 1, coalCollected);
    }

    void CountStationPlatformCoal()
    {
        // Include coal resting in the attached trailing wagon when the locomotive halts at the station
        Vector2 center = (Vector2)transform.position + new Vector2(-1.5f, 0f);
        Vector2 size = new Vector2(9f, 5f);
        foreach (var col in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            if (col.CompareTag("Coal") && countedCoalIds.Add(col.GetInstanceID()))
            {
                coalCollected++;
            }
        }
    }
}
