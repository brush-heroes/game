using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BrushEndScreen : MonoBehaviour
{
    [SerializeField] private GameObject endScreenPanel;
    [SerializeField] private TMP_Text endTitleTMP;
    [SerializeField] private Text endTitleLegacy;

    [Header("Mensajes según puntaje (umbral en BrushingScoreManager)")]
    [SerializeField] private string successTitleMessage = "¡Buen trabajo!";
    [SerializeField] private string retryTitleMessage = "¡Vuelve a intentarlo!";

    private TongueGameManager tongueGameManager;

    private void Start()
    {
        if (endScreenPanel != null)
            endScreenPanel.SetActive(false);

        ResolveTitleReferenceIfNeeded();

        tongueGameManager = FindObjectOfType<TongueGameManager>(true);
        if (tongueGameManager != null)
            tongueGameManager.TongueGameWon += ShowEndScreen;
    }

    private void OnDestroy()
    {
        if (tongueGameManager != null)
            tongueGameManager.TongueGameWon -= ShowEndScreen;
    }

    private void ShowEndScreen()
    {
        ApplyEndTitleMessage();

        if (endScreenPanel != null)
            endScreenPanel.SetActive(true);
    }

    private void ApplyEndTitleMessage()
    {
        bool success = BrushingScoreManager.Instance != null
            && BrushingScoreManager.Instance.HasMetSuccessScore();

        string message = success ? successTitleMessage : retryTitleMessage;

        if (endTitleTMP != null)
            endTitleTMP.text = message;
        else if (endTitleLegacy != null)
            endTitleLegacy.text = message;
    }

    private void ResolveTitleReferenceIfNeeded()
    {
        if (endTitleTMP != null || endTitleLegacy != null || endScreenPanel == null)
            return;

        Transform title = endScreenPanel.transform.Find("Title");
        if (title == null)
            return;

        endTitleTMP = title.GetComponent<TMP_Text>();
        if (endTitleTMP == null)
            endTitleLegacy = title.GetComponent<Text>();
    }

    public void GoToMenu()
    {
        SceneManager.LoadScene("MenuScene");
    }
}
