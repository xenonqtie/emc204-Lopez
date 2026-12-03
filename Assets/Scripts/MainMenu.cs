using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Menu Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject carSelectionPanel;

    [Header("Scene Settings")]
    [SerializeField] private string gameSceneName = "Gameplay";

    private void Start()
    {
        ShowMainMenu();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OnStartClicked()
    {
        mainMenuPanel.SetActive(false);
        carSelectionPanel.SetActive(true);
    }

    public void OnExitClicked()
    {
        Application.Quit();
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }


    public void SelectCarAndStart(int carIndex)
    {
        GameData.SelectedCarIndex = carIndex;
        SceneManager.LoadScene(gameSceneName);
    }

    public void ShowMainMenu()
    {
        mainMenuPanel.SetActive(true);
        carSelectionPanel.SetActive(false);
    }
}