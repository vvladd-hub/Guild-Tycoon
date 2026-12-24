using System;
using UnityEngine;

public class SpecialContractManager : MonoBehaviour
{
    public static SpecialContractManager Instance
    {
        get;
        private set;
    }

    public event Action ContractChanged;

    [Header("Менеджеры")]
    [SerializeField] private EconomyManager economyManager;

    [Header("Продолжительность контракта")]
    [Min(1f)]
    [SerializeField] private float contractDuration = 60f;

    [Header("Стоимость контрактов")]
    [Min(0)]
    [SerializeField] private int expeditionCost = 300;

    [Min(0)]
    [SerializeField] private int healersCost = 250;

    [Min(0)]
    [SerializeField] private int securityCost = 300;

    [Min(0)]
    [SerializeField] private int recruitmentCost = 200;

    [Header("Бонусы контрактов")]
    [Range(0f, 0.9f)]
    [SerializeField] private float expeditionBonus = 0.25f;

    [Range(0f, 0.9f)]
    [SerializeField] private float healersBonus = 0.3f;

    [Range(0f, 0.9f)]
    [SerializeField] private float securityBonus = 0.3f;

    [Range(0f, 0.9f)]
    [SerializeField] private float recruitmentBonus = 0.3f;

    [Header("Текущее состояние")]
    [SerializeField] private SpecialContractType activeContract;

    [SerializeField] private float remainingTime;

    public SpecialContractType ActiveContract => activeContract;

    public float RemainingTime => remainingTime;

    public float ContractDuration => contractDuration;

    public bool HasActiveContract =>
        activeContract != SpecialContractType.None;

    public float ProgressNormalized =>
        Mathf.Clamp01(
            remainingTime / Mathf.Max(1f, contractDuration)
        );


    // ИНИЦИАЛИЗАЦИЯ

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        activeContract = SpecialContractType.None;
        remainingTime = 0f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }


    // ТАЙМЕР

    private void Update()
    {
        if (!HasActiveContract)
            return;

        remainingTime = Mathf.Max(
            0f,
            remainingTime - Time.deltaTime
        );

        if (remainingTime <= 0f)
        {
            FinishContract();
        }
    }


    // СТОИМОСТЬ КОНТРАКТОВ

    public int GetContractCost(SpecialContractType type)
    {
        switch (type)
        {
            case SpecialContractType.Expedition:
                return expeditionCost;

            case SpecialContractType.Healers:
                return healersCost;

            case SpecialContractType.Security:
                return securityCost;

            case SpecialContractType.Recruitment:
                return recruitmentCost;

            default:
                return -1;
        }
    }


    // ПОКУПКА КОНТРАКТА

    public bool TryStartContract(
        SpecialContractType type,
        out string error)
    {
        error = "";

        int cost = GetContractCost(type);

        if (cost < 0)
        {
            error = "Неизвестный контракт.";
            return false;
        }

        if (HasActiveContract)
        {
            error = "Уже действует другой контракт.";
            return false;
        }

        if (economyManager == null)
        {
            error = "Не назначен менеджер экономики.";
            return false;
        }

        if (economyManager.Gold < cost)
        {
            error = "Недостаточно золота.";
            return false;
        }

        economyManager.SpendGold(cost);

        activeContract = type;
        remainingTime = Mathf.Max(1f, contractDuration);

        Debug.Log(
            "Особый контракт активирован: " + type
        );

        ContractChanged?.Invoke();

        return true;
    }


    // ЗАВЕРШЕНИЕ КОНТРАКТА
    public SpecialContractSaveData GetContractSaveData()
    {
        return new SpecialContractSaveData
        {
            activeContract = activeContract,
            remainingTime = remainingTime
        };
    }
    public bool ValidateContractSaveData(
    SpecialContractSaveData data)
    {
        if (data == null)
            return false;

        if (!System.Enum.IsDefined(
                typeof(SpecialContractType),
                data.activeContract))
        {
            return false;
        }

        if (float.IsNaN(data.remainingTime) ||
            float.IsInfinity(data.remainingTime))
        {
            return false;
        }

        if (data.activeContract == SpecialContractType.None)
        {
            return data.remainingTime == 0f;
        }

        return data.remainingTime > 0f &&
               data.remainingTime <= Mathf.Max(1f, contractDuration);
    }
    public void LoadContractSaveData(
    SpecialContractSaveData data)
    {
        if (!ValidateContractSaveData(data))
        {
            Debug.LogError(
                "Некорректное сохранение особого контракта."
            );

            return;
        }

        activeContract = data.activeContract;
        remainingTime = data.remainingTime;

        ContractChanged?.Invoke();

        Debug.Log(
            "Особый контракт восстановлен: " +
            activeContract +
            ". Осталось секунд: " +
            remainingTime
        );
    }
    private void FinishContract()
    {
        Debug.Log(
            "Особый контракт завершён: " + activeContract
        );

        activeContract = SpecialContractType.None;
        remainingTime = 0f;

        ContractChanged?.Invoke();
    }


    // ИГРОВЫЕ БОНУСЫ

    public float RaidTimeMultiplier =>
        activeContract == SpecialContractType.Expedition
            ? 1f - expeditionBonus
            : 1f;

    public float TreatmentTimeMultiplier =>
        activeContract == SpecialContractType.Healers
            ? 1f - healersBonus
            : 1f;

    public float InjuryChanceMultiplier =>
        activeContract == SpecialContractType.Security
            ? 1f - securityBonus
            : 1f;

    public float ArrivalIntervalMultiplier =>
        activeContract == SpecialContractType.Recruitment
            ? 1f - recruitmentBonus
            : 1f;


    // ТЕСТИРОВАНИЕ

    [ContextMenu("TEST - Экспедиция")]
    private void TestExpedition()
    {
        TestStartContract(SpecialContractType.Expedition);
    }

    [ContextMenu("TEST - Лекари")]
    private void TestHealers()
    {
        TestStartContract(SpecialContractType.Healers);
    }

    [ContextMenu("TEST - Безопасность")]
    private void TestSecurity()
    {
        TestStartContract(SpecialContractType.Security);
    }

    [ContextMenu("TEST - Рекрутинг")]
    private void TestRecruitment()
    {
        TestStartContract(SpecialContractType.Recruitment);
    }

    private void TestStartContract(SpecialContractType type)
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("Сначала запусти Play Mode.");
            return;
        }

        if (!TryStartContract(type, out string error))
        {
            Debug.LogWarning(error);
        }
    }
}