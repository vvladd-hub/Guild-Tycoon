using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class GuildButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ICancelHandler
{
    [SerializeField, Range(0.4f, 1f)] private float pressedBrightness = 0.84f;
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.12f;
    private Button button;
    private Graphic graphic;
    private Color normal;
    private float brightness = 1f;
    private bool pressed;

    private void OnEnable()
    {
        button = GetComponent<Button>();
        graphic = button.targetGraphic;
        pressed = false;
        brightness = 1f;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (graphic == null || eventData.button != PointerEventData.InputButton.Left || !button.IsInteractable())
            return;

        if (brightness == 1f)
            normal = graphic.color;
        pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData) => pressed = false;
    public void OnPointerExit(PointerEventData eventData) => pressed = false;
    public void OnCancel(BaseEventData eventData) => pressed = false;

    private void Update()
    {
        if (graphic == null)
            return;
        if (!button.IsInteractable())
            pressed = false;
        if (!pressed && brightness == 1f)
            return;

        brightness = Mathf.MoveTowards(brightness, pressed ? pressedBrightness : 1f,
            Time.unscaledDeltaTime * (1f - pressedBrightness) / fadeSeconds);
        graphic.color = new Color(normal.r * brightness, normal.g * brightness, normal.b * brightness, normal.a);
    }

    private void OnDisable()
    {
        if (graphic != null && brightness != 1f)
            graphic.color = normal;
        pressed = false;
        brightness = 1f;
    }
}
