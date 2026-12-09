using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerGameOver : MonoBehaviour
{
    [SerializeField] private PlayerHealth health;
    [SerializeField] private MonoBehaviour[] controls;
    [SerializeField] private GameObject crosshair;
    [SerializeField] private GameObject gameOverPanel;

    private void Awake()
    {
        gameOverPanel.SetActive(false);
    }

    private void OnEnable()
    {
        health.Died += ShowGameOver;
    }

    void OnDisable()
    {
        health.Died -= ShowGameOver;
    }

    void ShowGameOver()
    {
        foreach(MonoBehaviour control in controls)
        {
            if(control != null)
            {
                control.enabled = false;
            }
        }

        crosshair.SetActive(false);
        gameOverPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void RestartScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
