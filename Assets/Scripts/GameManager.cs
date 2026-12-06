using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
  public void playGame(){
		AudioManager.PlayClick();
		ProgressManager.LoadLevelSelect();
	}

  public void openMenu(){
    AudioManager.PlayClick();
    ProgressManager.LoadMenu();
  }

  public void credits(){
    AudioManager.PlayClick();
    SceneTransition.LoadScene("Credits");
  }

  public void quitGame(){
#if !UNITY_WEBGL
    Application.Quit();
#endif
  }

  public void playAgain(){
		AudioManager.PlayClick();
		SceneTransition.LoadScene("Level 1");
	}
}
