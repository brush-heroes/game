using UnityEngine;
using UnityEngine.UI;

public class GameCardUI : MonoBehaviour
{
    [SerializeField] public string sceneName;
    [SerializeField] Image thumbnail;
    [SerializeField] Image cardBackground;
    [SerializeField] Image playBtnBg;

    [Header("Buttons (auto-found by child)")]
    [Tooltip("Main 'Jugar' button — if left empty, the first Button child is used.")]
    [SerializeField] Button playButton;
    [Tooltip("Optional 'Historial' button that opens the history panel for this minigame.")]
    [SerializeField] Button historyButton;
    [Tooltip("The status chip is also clickable — opens the history panel.")]
    [SerializeField] Button statusChipButton;
    [Tooltip("History panel in the scene that listens to this card's button.")]
    [SerializeField] HistoryPanel historyPanel;

    void Start()
    {
        if (playButton == null) playButton = GetComponentInChildren<Button>();
        if (playButton != null) playButton.onClick.AddListener(OnPlayPressed);
        if (historyButton != null) historyButton.onClick.AddListener(OnHistoryPressed);
        if (statusChipButton != null) statusChipButton.onClick.AddListener(OnHistoryPressed);
    }

    void OnPlayPressed()
    {
        var mgr = FindObjectOfType<MenuManager>();
        if (mgr == null) return;
        switch (sceneName)
        {
            case "ARGame":          mgr.LoadAR();    break;
            case "BrushingGame":    mgr.LoadBrush(); break;
            case "DentalFlossGame": mgr.LoadFloss(); break;
        }
    }

    void OnHistoryPressed()
    {
        if (historyPanel == null) historyPanel = FindObjectOfType<HistoryPanel>(true);
        if (historyPanel == null) return;

        switch (sceneName)
        {
            case "ARGame":          historyPanel.OpenAR();    break;
            case "BrushingGame":    historyPanel.OpenBrush(); break;
            case "DentalFlossGame": historyPanel.OpenFloss(); break;
        }
    }
}
