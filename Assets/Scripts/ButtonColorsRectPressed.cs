using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonColorsRectPressed : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    [Header("Linked Button")]
    [SerializeField] private ButtonColorsRectPressed otherButton;
    [SerializeField] private bool selected;

    [Header("Colors")]
    [SerializeField] private Color normalColor = new Color32(0xDD, 0xDD, 0xDD, 40);
    [SerializeField] private Color hoverColor = new Color32(0xFF, 0xFF, 0xFF, 255);
    [SerializeField] private Color pressedColor = new Color32(0xC8, 0xC8, 0xC8, 255);
    [SerializeField] private Color selectedColor = new Color32(0xF5, 0xF5, 0xF5, 255);

    [Header("Scale")]
    [SerializeField] private float increaseX = 0.1f;
    [SerializeField] private float increaseY = 0.1f;
    [SerializeField] private float speed = 12f;
    [SerializeField] private bool keepTextSize = false;

    private Button button;
    private Graphic graphic;
    private RectTransform rectTransform;
    private Vector3 initialScale;
    private Vector3 targetScale;
    private bool hovered;
    private bool pressed;

    private readonly Dictionary<Transform, Vector3> texts = new Dictionary<Transform, Vector3>();

    public bool Selected => selected;

    private void Awake()
    {
        button = GetComponent<Button>();
        graphic = button.targetGraphic != null ? button.targetGraphic : GetComponent<Graphic>();
        rectTransform = GetComponent<RectTransform>();
        initialScale = rectTransform.localScale;
        targetScale = initialScale;

        foreach (Transform child in transform)
            if (child.GetComponent<TMP_Text>() != null)
                texts[child] = child.localScale;

        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(Select);
    }

    private void OnEnable() => Refresh();

    private void OnDisable()
    {
        if (rectTransform == null) return;

        hovered = false;
        pressed = false;
        ApplyScale(initialScale);
    }

    private void Update()
    {
        ApplyScale(speed <= 0f
            ? targetScale
            : Vector3.Lerp(rectTransform.localScale, targetScale, speed * Time.unscaledDeltaTime));
    }

    public void Select()
    {
        SetSelected(true);
        if (otherButton != null) otherButton.SetSelected(false);
    }

    public void SetSelected(bool value)
    {
        selected = value;

        if (rectTransform != null) Refresh();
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
        if (graphic != null)
            graphic.color = pressed ? pressedColor
                : selected ? selectedColor
                : hovered ? hoverColor
                : normalColor;

        targetScale = hovered || selected
            ? new Vector3(initialScale.x + increaseX, initialScale.y + increaseY, initialScale.z)
            : initialScale;
    }

    private void ApplyScale(Vector3 scale)
    {
        rectTransform.localScale = scale;

        if (!keepTextSize || scale.x == 0f || scale.y == 0f) return;

        foreach (KeyValuePair<Transform, Vector3> text in texts)
        {
            if (text.Key == null) continue;

            text.Key.localScale = new Vector3(
                text.Value.x * initialScale.x / scale.x,
                text.Value.y * initialScale.y / scale.y,
                text.Value.z);
        }
    }
}