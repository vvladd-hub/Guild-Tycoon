using UnityEngine;
using UnityEngine.EventSystems;

public class RoomClickTarget : MonoBehaviour, IPointerClickHandler
{
    [Header("Интерфейс")]
    [SerializeField] private UIWindowManager windowManager;

    [Header("Данные комнаты")]
    [SerializeField] private string roomDisplayName;
    [SerializeField] private Sprite roomAvatar;

    [Header("Улучшение комнаты")]
    [SerializeField] private RoomUpgradeData roomData;


    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData != null &&
            (GuildUIInput.TouchGestureBlocked ||
             eventData.pointerPressRaycast.module is UnityEngine.UI.GraphicRaycaster ||
             GuildUIInput.IsOverUI(eventData.pressPosition) ||
             GuildUIInput.IsOverUI(eventData.position)))
            return;

        if (windowManager == null)
        {
            Debug.LogWarning(
                "У комнаты не назначен UIWindowManager."
            );
            return;
        }

        if (roomData == null)
        {
            roomData = GetComponentInParent<RoomUpgradeData>();
        }

        if (roomData == null)
        {
            Debug.LogWarning(
                "Не назначены данные улучшения комнаты: " +
                gameObject.name,
                this
            );
        }

        windowManager.OpenSelectedRoom(
            roomDisplayName,
            roomAvatar
        );

        windowManager.ShowRoomData(roomData);

    }
}
