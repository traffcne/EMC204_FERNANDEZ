using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class PauseMenuManager : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

    [Header("UI Containers")]
    [SerializeField] private GameObject pauseMenuContainer;
    [SerializeField] private GameObject raceHudContainer;

    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button returnToCarSelectButton;
    [SerializeField] private Button quitGameButton;

    [Header("Manager References")]
    [SerializeField] private RaceRestartManager raceRestartManager;
    [SerializeField] private CarThrust[] cars;

    private bool isPaused = false;

    public bool IsPaused => isPaused;

    private void Awake()
    {
        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(false);

        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (returnToCarSelectButton != null)
            returnToCarSelectButton.onClick.AddListener(ReturnToCarSelect);

        if (quitGameButton != null)
            quitGameButton.onClick.AddListener(QuitGame);
    }

    private void Update()
    {
        if (Input.GetKeyDown(pauseKey))
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else if (CanPause())
            {
                PauseGame();
            }
        }
    }

    private bool CanPause()
    {
        return raceHudContainer != null && raceHudContainer.activeInHierarchy;
    }

    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;

        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(true);
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;

        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(false);
    }

    public void ReturnToCarSelect()
    {
        isPaused = false;
        Time.timeScale = 1f;

        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(false);

        if (cars != null)
        {
            for (int i = 0; i < cars.Length; i++)
            {
                if (cars[i] != null)
                    cars[i].ResetNitrous();
            }
        }

        if (raceRestartManager != null)
        {
            raceRestartManager.ReturnToStartMenu();
        }
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Debug.Log("Quitting game...");

#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}