using UnityEngine;
using UnityEngine.UI;

public enum GuildAction { None, Register, Train, Heal, Eat, Clean, Choose, Rest, Sleep, Reception, Cook, Medic }
public enum GuildEmotion { None, Angry, Leave }

[DisallowMultipleComponent]
public sealed class CharacterIndicator : MonoBehaviour
{
    [SerializeField] private Camera gameCamera;
    [SerializeField] private RectTransform overlay;
    [SerializeField] private Texture2D icons;
    [SerializeField] private Transform anchor;
    [SerializeField] private float height = 1.05f;
    private const float ActionDiameter = 25f;
    [SerializeField, Min(8), InspectorName("Emotion Size")] private float size = 25f;
    [SerializeField] private ReceptionManager reception;
    [SerializeField] private RoomServiceManager service;
    [SerializeField] private int workerIndex;

    private AdventurerArrival arrival;
    private AdventurerMovement resident;
    private CleanerController cleaner;
    private IndicatorMedallion badge;
    private RawImage icon;
    private GuildEmotion emotion;
    private float started;
    private const float Lifetime = 2.7f;

    // Области исходного атласа, отсчёт от левого верхнего угла.
    private static readonly Rect[] Regions = {
        Region(12,25,398,405), Region(420,25,410,405), Region(838,29,395,389),
        Region(32,435,367,390), Region(437,451,362,360), Region(829,473,414,329),
        Region(13,830,384,410), Region(414,858,388,355), Region(839,851,401,336)
    };

    private static Rect Region(float x, float y, float w, float h) =>
        new Rect(x / 1280, 1 - (y + h) / 1280, w / 1280, h / 1280);

    private void Awake()
    {
        TryGetComponent(out arrival);
        TryGetComponent(out resident);
        TryGetComponent(out cleaner);
    }

    private void CreateView()
    {
        var root = new GameObject("Indicator", typeof(RectTransform), typeof(CanvasRenderer), typeof(IndicatorMedallion));
        badge = root.GetComponent<IndicatorMedallion>();
        badge.rectTransform.SetParent(overlay, false);
        badge.raycastTarget = false;
        icon = new GameObject("Icon", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        icon.rectTransform.SetParent(root.transform, false);
        icon.texture = icons;
        icon.raycastTarget = false;
    }

    public void ShowEmotion(GuildEmotion value)
    {
        emotion = value;
        started = Time.unscaledTime;
    }

    internal void AttachHead(Transform bone, float offset)
    {
        anchor = bone;
        height = offset;
    }

    private MonoBehaviour Client => reception ? reception.ClientAt(workerIndex) :
        service ? service.ClientAt(workerIndex) : null;

    internal bool ServingClient
    {
        get
        {
            var client = Client;
            if (!client || !client.isActiveAndEnabled) return false;
            if (client is AdventurerArrival guest) return guest.RegistrationProgress >= 0;
            return client is AdventurerMovement visitor &&
                visitor.GetStaffAction(out _) != GuildAction.None;
        }
    }

    private GuildAction CurrentAction(out float progress)
    {
        progress = -1;
        if (arrival && arrival.isActiveAndEnabled && arrival.RegistrationProgress >= 0)
        {
            progress = arrival.RegistrationProgress;
            return GuildAction.Register;
        }
        if (resident && resident.isActiveAndEnabled)
            return resident.GetIndicatorAction(out progress);
        if (cleaner && cleaner.isActiveAndEnabled && cleaner.CleaningProgress >= 0)
        {
            progress = cleaner.CleaningProgress;
            return GuildAction.Clean;
        }

        var client = Client;
        if (!client || !client.isActiveAndEnabled) return GuildAction.None;
        if (client is AdventurerMovement visitor)
            return visitor.GetStaffAction(out progress);
        return GuildAction.None;
    }

    private void LateUpdate()
    {
        float age = Time.unscaledTime - started;
        if (age >= Lifetime) emotion = GuildEmotion.None;
        var action = CurrentAction(out float progress);
        if ((!gameCamera || !overlay) || (emotion == GuildEmotion.None && action == GuildAction.None))
        {
            Hide();
            return;
        }

        Vector3 point = gameCamera.WorldToViewportPoint((anchor ? anchor : transform).position + Vector3.up * height);
        if (point.z <= 0 || point.x < 0 || point.x > 1 || point.y < 0 || point.y > 1)
        {
            Hide();
            return;
        }

        if (!badge) CreateView();
        if (!badge.gameObject.activeSelf) badge.gameObject.SetActive(true);
        var rect = badge.rectTransform;
        bool bubble = emotion != GuildEmotion.None;
        float diameter = bubble ? size : ActionDiameter;
        rect.sizeDelta = Vector2.one * diameter;
        float scale = 1;
        if (bubble)
        {
            float t = Mathf.Clamp01(age / .32f) - 1;
            scale = (1 + 2.7f * t * t * t + 1.7f * t * t) * 1.32f;
            scale *= Mathf.SmoothStep(0, 1, (Lifetime - age) / .32f);
        }
        rect.localScale = Vector3.one * scale;
        rect.anchoredPosition = Vector2.Scale(overlay.rect.size, new Vector2(point.x - .5f, point.y - .5f))
            + Vector2.up * (diameter * scale * .5f);
        badge.enabled = !bubble;
        if (!bubble) badge.SetProgress(progress, Tint(action));
        int index = bubble ? (emotion == GuildEmotion.Angry ? 0 : 1) : Symbol(action);
        Rect region = Regions[index];
        float extent = diameter * (bubble ? 1 : progress < 0 ? .77f : .56f);
        icon.rectTransform.sizeDelta = new Vector2(region.width, region.height) *
            (extent / Mathf.Max(region.width, region.height));
        icon.uvRect = region;
        icon.color = new Color(1, 1, 1, bubble ? Mathf.Clamp01(scale) : 1);
    }

    private static int Symbol(GuildAction action) => action switch
    {
        GuildAction.Train => 3,
        GuildAction.Heal or GuildAction.Medic => 4,
        GuildAction.Eat or GuildAction.Cook => 5,
        GuildAction.Clean => 6,
        GuildAction.Rest => 7,
        GuildAction.Sleep => 8,
        _ => 2
    };

    private static Color32 Tint(GuildAction action) => action switch
    {
        GuildAction.Train => new Color32(255,131,25,255),
        GuildAction.Heal => new Color32(255,57,51,255),
        GuildAction.Clean => new Color32(20,224,205,255),
        GuildAction.Choose => new Color32(78,191,255,255),
        GuildAction.Rest => new Color32(104,222,70,255),
        GuildAction.Register or GuildAction.Eat => new Color32(255,203,45,255),
        _ => new Color32(223,185,108,255)
    };

    private void Hide()
    {
        if (badge && badge.gameObject.activeSelf) badge.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        emotion = GuildEmotion.None;
        Hide();
    }

    private void OnDestroy()
    {
        if (badge) Destroy(badge.gameObject);
    }
}
