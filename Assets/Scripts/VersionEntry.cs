using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VersionEntry : MonoBehaviour
{
    [Header("States")]
    public GameObject selectedObject;
    public GameObject installedObject;
    public GameObject notInstalledObject;

    [Header("Buttons")]
    public Button installButton;
    public Button swapButton;
    public Button deleteButton;
    public GameObject latestSelectedObject;
    public Button latestSwapButton;
    public Button linkButton;
    public OpenSteamPage steamPage;

    [Header("Texts")]
    public TMP_Text versionText;
    public TMP_Text titleText;

    [Header("Filled Automatically")]
    public string version;
    public string manifest;
    public bool isLatest;

    public bool Bind()
    {
        if (installedObject == null) installedObject = FindChild("Installed");
        if (notInstalledObject == null) notInstalledObject = FindChild("NotInstalled");
        if (installButton == null) installButton = FindIn<Button>("InstallButton");
        if (selectedObject == null) selectedObject = FindChild("Selected");
        if (swapButton == null) swapButton = FindIn<Button>("SwapButton");
        if (deleteButton == null) deleteButton = FindIn<Button>("DeleteButton");
        if (latestSelectedObject == null) latestSelectedObject = FindChild("LatestSelected");
        if (latestSwapButton == null) latestSwapButton = FindIn<Button>("LatestSwapButton");
        if (linkButton == null) linkButton = FindIn<Button>("LinkButton");
        if (versionText == null) versionText = FindIn<TMP_Text>("VersionText");
        if (titleText == null) titleText = FindIn<TMP_Text>("TitleText");
        if (steamPage == null) steamPage = GetComponent<OpenSteamPage>();
        if (steamPage == null) steamPage = gameObject.AddComponent<OpenSteamPage>();

        return installedObject && notInstalledObject && installButton && latestSelectedObject && latestSwapButton && selectedObject
            && swapButton && deleteButton && linkButton && versionText && titleText;
    }

    public void SetState(bool installed, bool selected, bool canDelete)
    {
        installedObject.SetActive(installed);
        notInstalledObject.SetActive(!installed);
        installButton.gameObject.SetActive(!installed);
        selectedObject.SetActive(installed && selected && !isLatest);
        swapButton.gameObject.SetActive(installed && !selected && !isLatest);
        latestSelectedObject.SetActive(installed && selected && isLatest);
        latestSwapButton.gameObject.SetActive(installed && !selected && isLatest);
        deleteButton.gameObject.SetActive(canDelete);
    }

    private GameObject FindChild(string childName)
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
            if (child.name == childName) return child.gameObject;

        Debug.LogError("Template is missing a child named " + childName);
        return null;
    }

    private T FindIn<T>(string childName) where T : Component
    {
        GameObject child = FindChild(childName);
        return child != null ? child.GetComponent<T>() : null;
    }
}