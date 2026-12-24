using UnityEngine;

[DisallowMultipleComponent]
public sealed class GuildCharacterVisual : MonoBehaviour
{
    // Номера вариантов записываются в сохранение. Ноль означает старый слот.
    public enum Style { Unassigned, Warrior, Archer, Mage }
    [SerializeField] private Animator staffModel;
    [SerializeField] private Animator warrior, archer, mage;
    [SerializeField, Min(0)] private int warriorWeight = 45;
    [SerializeField, Min(0)] private int archerWeight = 35;
    [SerializeField, Min(0)] private int mageWeight = 20;
    [SerializeField, Min(.01f)] private float modelScale = .79f;
    [SerializeField, Min(.01f)] private float strideSpeed = .69f;
    public Style ClassId { get; private set; }

    private static readonly System.Random VisualRandom = new System.Random();
    private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
    private static readonly int Walk = Animator.StringToHash("Base Layer.Walk");
    private static readonly int Eat = Animator.StringToHash("Base Layer.Eat");
    private static readonly int Train = Animator.StringToHash("Base Layer.Train");
    private static readonly int Work = Animator.StringToHash("Base Layer.Work");
    private static readonly int Sweep = Animator.StringToHash("Base Layer.Sweep");
    private static readonly int Stride = Animator.StringToHash("Stride");
    private Animator model;
    private CharacterIndicator indicator;
    private AdventurerMovement resident;
    private CleanerController cleaner;
    private Vector3 previous;
    private int state;

    internal Style ChooseStyle()
    {
        double total = (double)warriorWeight + archerWeight + mageWeight;
        if (total <= 0) return Style.Warrior;
        double roll = VisualRandom.NextDouble() * total;
        if (roll < warriorWeight) return Style.Warrior;
        return roll < (double)warriorWeight + archerWeight ? Style.Archer : Style.Mage;
    }

    // Восстановление задаёт вариант до активации клона и до скрытия модели в рейде.
    internal void RestoreStyle(int id)
    {
        if (!model && id >= 1 && id <= 3) ClassId = (Style)id;
    }

    private void Awake()
    {
        indicator = GetComponent<CharacterIndicator>();
        TryGetComponent(out cleaner);
        TryGetComponent(out resident);
        model = staffModel;
        if (!model && resident)
        {
            if (ClassId == Style.Unassigned) ClassId = ChooseStyle();
            Animator prefab = ClassId == Style.Archer ? archer : ClassId == Style.Mage ? mage : warrior;
            model = Instantiate(prefab, transform, false);
            model.transform.localPosition = Vector3.up * (-GuildCharacterNavigation.PositionOffset + .02f * modelScale);
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * modelScale;
        }
        if (!model) { enabled = false; return; }
        model.applyRootMotion = false;
        foreach (var bone in model.GetComponentsInChildren<Transform>(true))
            if (bone.name == "Head")
            {
                indicator.AttachHead(bone, ClassId == Style.Mage ? .78f : .45f);
                break;
            }
    }

    private void OnEnable()
    {
        previous = transform.position;
        state = 0;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        float speed = dt > 0 ? Vector3.Distance(previous, transform.position) / dt : 0;
        previous = transform.position;
        int next = Idle;
        if (resident || cleaner)
        {
            var action = resident && resident.isActiveAndEnabled
                ? resident.GetIndicatorAction(out _) : GuildAction.None;
            if (action == GuildAction.Eat) next = Eat;
            else if (action == GuildAction.Train) next = Train;
            else if (cleaner && cleaner.isActiveAndEnabled && cleaner.CleaningProgress >= 0) next = Sweep;
            else if (speed > .06f && speed < 10f)
            {
                next = Walk;
                model.SetFloat(Stride, Mathf.Clamp(speed / strideSpeed, .15f, 3.2f));
            }
            else if (dt <= 0 && state == Walk) return;
        }
        else if (indicator.ServingClient) next = Work;

        if (state == next || !model.isActiveAndEnabled) return;
        if (state == 0) model.Play(next, 0, 0);
        else model.CrossFadeInFixedTime(next, .12f, 0, 0);
        state = next;
    }
}
