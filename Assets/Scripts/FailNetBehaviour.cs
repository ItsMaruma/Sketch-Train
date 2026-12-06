using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FailNetBehaviour : MonoBehaviour
{
    bool triggered;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!triggered && !LevelUI.IsOverlayOpen && other.gameObject.CompareTag("Player"))
        {
            triggered = true;
            AudioManager.SetTrainRunning(false);
            AudioManager.SetDrawingActive(false);
            AudioManager.PlayLose();
            LevelUI.ShowLose();
        }
    }
}
