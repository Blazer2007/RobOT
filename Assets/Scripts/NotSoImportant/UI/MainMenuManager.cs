using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{

    [SerializeField] private GameObject optionsMenu;

    public void Play()
    {
        SceneManager.LoadScene("GrayMap");
    }

    public void OpenOptions()
    {
        optionsMenu.SetActive(true);
    }

    public void Quit()
    {
        Application.Quit();
    }

}
