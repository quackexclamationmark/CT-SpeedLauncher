using UnityEngine;
using UnityEngine.UI;

public class SkipSplashManager : MonoBehaviour
{
    public VersionManager versionManager;
    public ButtonColorsRectPressed yesButton;
    public ButtonColorsRectPressed noButton;

    private void OnEnable()
    {
        versionManager.SelectionChanged += RefreshButtons;
        yesButton.GetComponent<Button>().onClick.AddListener(ChooseYes);
        noButton.GetComponent<Button>().onClick.AddListener(ChooseNo);
        RefreshButtons();
    }

    private void OnDisable()
    {
        versionManager.SelectionChanged -= RefreshButtons;
        if (yesButton != null) yesButton.GetComponent<Button>().onClick.RemoveListener(ChooseYes);
        if (noButton != null) noButton.GetComponent<Button>().onClick.RemoveListener(ChooseNo);
    }

    private void ChooseYes() => Choose(true);

    private void ChooseNo() => Choose(false);

    private void Choose(bool skip)
    {
        VersionEntry entry = versionManager.SelectedEntry;
        if (entry != null) versionManager.SetSkipSplash(entry.version, skip);
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        VersionEntry entry = versionManager.SelectedEntry;
        bool skip = false;
        bool chosen = entry != null && versionManager.TryGetSkipSplash(entry.version, out skip);

        yesButton.SetSelected(chosen && skip);
        noButton.SetSelected(chosen && !skip);

        yesButton.GetComponent<Button>().interactable = entry != null;
        noButton.GetComponent<Button>().interactable = entry != null;
    }
}