using UnityEngine;

public class OpenSteamPage : MonoBehaviour
{
    [SerializeField]
    private string steamProtocolUrl = "";

    public void SetUrl(string url)
    {
        steamProtocolUrl = url;
    }

    public void OpenSteamPagePLS()
    {
        if (!string.IsNullOrEmpty(steamProtocolUrl))
            Application.OpenURL(steamProtocolUrl);
    }
}