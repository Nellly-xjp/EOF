using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void PlayGame()
    {
        SceneManager.LoadScene("SampleScene"); // назва вашої ігрової сцени
    }
    public void OpenMicrophoneCalibration()
    {
        SceneManager.LoadScene("Microphone");
    }
    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Вихід із гри");
    }
}
