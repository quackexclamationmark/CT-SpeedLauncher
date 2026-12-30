using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PanelNavigator : MonoBehaviour
{
    [Serializable]
    public class PanelItem
    {
        public GameObject panel;
        public Button nextButton;
        public Button prevButton;
    }

    [SerializeField] private List<PanelItem> panels = new List<PanelItem>();
    [SerializeField] private int indexDeDepart = 0;

    private int indexStart;

    private void Awake()
    {
        var next = new HashSet<Button>();
        var prev = new HashSet<Button>();

        foreach (PanelItem item in panels)
        {
            if (item.nextButton != null && next.Add(item.nextButton))
                item.nextButton.onClick.AddListener(NextPanel);

            if (item.prevButton != null && prev.Add(item.prevButton))
                item.prevButton.onClick.AddListener(PreviousPanel);
        }
    }

    private void Start()
    {
        ShowPanel(indexDeDepart);
    }

    public void NextPanel()
    {
        ShowPanel(indexStart + 1);
    }

    public void PreviousPanel()
    {
        ShowPanel(indexStart - 1);
    }

    public void ShowPanel(int index)
    {
        if (panels.Count == 0) return;

        indexStart = (index % panels.Count + panels.Count) % panels.Count;

        for (int i = 0; i < panels.Count; i++)
        {
            if (panels[i].panel != null)
                panels[i].panel.SetActive(i == indexStart);
        }
    }
}