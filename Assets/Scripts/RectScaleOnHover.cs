using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
public class RectScaleOnHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float increaseX = 0.1f;
    [SerializeField] private float increaseY = 0.1f;
    [SerializeField] private float speed = 12f;
    [SerializeField] private bool keepTextSize = false;

    private RectTransform rectTransform;
    private Vector3 initialScale;
    private Vector3 targetScale;
    private bool hovered;
    private bool locked;

    private readonly Dictionary<Transform, Vector3> texts = new Dictionary<Transform, Vector3>();

    public bool Locked => locked;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        initialScale = rectTransform.localScale;
        targetScale = initialScale;

        foreach (Transform child in transform)
            if (child.GetComponent<TMP_Text>() != null)
                texts[child] = child.localScale;
    }

    private void OnDisable()
    {
        if (rectTransform == null) return;

        hovered = false;
        targetScale = initialScale;
        ApplyScale(initialScale);
    }

    private void Update()
    {
        if (speed <= 0f)
        {
            ApplyScale(targetScale);
            return;
        }

        ApplyScale(Vector3.Lerp(
            rectTransform.localScale,
            targetScale,
            speed * Time.unscaledDeltaTime));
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

    public void SetLocked(bool value)
    {
        locked = value;

        if (rectTransform != null)
            RefreshTarget();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        RefreshTarget();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        RefreshTarget();
    }

    private void RefreshTarget()
    {
        bool grow = hovered && !locked;

        targetScale = grow
            ? new Vector3(initialScale.x + increaseX, initialScale.y + increaseY, initialScale.z)
            : initialScale;
    }
}