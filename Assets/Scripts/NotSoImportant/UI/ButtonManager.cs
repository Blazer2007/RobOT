using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class ButtonManager : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject optionsMenu;
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !ModalUi.IsOpen) // com um painel modal aberto, o Esc fecha o painel
        {
           pausePanel.SetActive(pausePanel.activeSelf ? false : true);
           Time.timeScale = pausePanel.activeSelf ? 0f : 1f;
        }

        if(pausePanel.activeSelf || ModalUi.IsOpen)
        {
           Cursor.lockState = CursorLockMode.None;
           Cursor.visible = true;
        }
        else
        {
           Cursor.lockState = CursorLockMode.Locked;
           Cursor.visible = false;
        }
    }

    public void Continue()
    {
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void BackToMenu() {
        SceneManager.LoadScene("MainMenu");
        Time.timeScale = 1f;
    }

    public void OpenOptions()
    {
        optionsMenu.SetActive(true);
    }

}