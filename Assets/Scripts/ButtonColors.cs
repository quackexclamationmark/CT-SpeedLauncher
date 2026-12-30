using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Graphic))]
public class ButtonColors : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Color normalColor = new Color32(0xDD, 0xDD, 0xDD, 40);
    [SerializeField] private Color hoverColor = new Color32(0xFF, 0xFF, 0xFF, 255);
    [SerializeField] private Color pressedColor = new Color32(0xC8, 0xC8, 0xC8, 255);

    private Graphic graphic;
    private bool hovered;
    private bool pressed;

    private void Awake()
    {
        graphic = GetComponent<Graphic>();

        Button button = GetComponent<Button>();
        if (button != null) button.transition = Selectable.Transition.None;
    }

    private void OnEnable() => Refresh();

    private void OnDisable()
    {
        hovered = false;
        pressed = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        Refresh();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        Refresh();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        pressed = true;
        Refresh();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        pressed = false;
        Refresh();
    }

    private void Refresh()
    {
        graphic.color = pressed ? pressedColor : hovered ? hoverColor : normalColor;
    }
}