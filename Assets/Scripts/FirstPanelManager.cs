using UnityEngine;
using UnityEngine.UI;

public class FirstPanelManager : MonoBehaviour
{
    public GameObject panel1;
    public GameObject panel2;

    void Start()
    {
        panel1.SetActive(true);
        panel2.SetActive(false);
    }

    public void OpenPanel1()
    {
        panel1.SetActive(true);
        panel2.SetActive(false);
    }

    public void OpenPanel2()
    {
        panel2.SetActive(true);
        panel1.SetActive(false);
    }
}