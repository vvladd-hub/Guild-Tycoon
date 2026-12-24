using UnityEngine;
using TMPro;

public class SpecialContractsUIManager : MonoBehaviour
{
    [Header("Менеджер контрактов")]
    [SerializeField]
    private SpecialContractManager contractManager;

    [Header("Окно контрактов")]
    [SerializeField]
    private GameObject specialContractsWindow;

    [Header("Карточки контрактов")]
    [SerializeField]
    private SpecialContractCardUI[] contractCards;

    [Header("Сообщения об ошибках")]
    [SerializeField]
    private TMP_Text contractErrorText;


    // ИНИЦИАЛИЗАЦИЯ

    private void OnEnable()
    {
        if (contractManager != null)
        {
            contractManager.ContractChanged +=
                HandleContractChanged;
        }
    }

    private void OnDisable()
    {
        if (contractManager != null)
        {
            contractManager.ContractChanged -=
                HandleContractChanged;
        }
    }

    private void Start()
    {
        CloseContracts();
    }


    // ОБНОВЛЕНИЕ ТАЙМЕРА

    private void Update()
    {
        if (specialContractsWindow == null ||
            !specialContractsWindow.activeInHierarchy)
            return;

        if (contractManager == null ||
            !contractManager.HasActiveContract)
            return;

        foreach (SpecialContractCardUI card in contractCards)
        {
            if (card != null)
            {
                card.RefreshTimer(contractManager);
            }
        }
    }


    // ОТКРЫТИЕ ОКНА

    public void OpenContracts()
    {
        if (specialContractsWindow == null)
            return;

        GetComponent<UIWindowManager>().OpenWindow(specialContractsWindow, true);

        ClearError();
        RefreshUI();
    }


    // ЗАКРЫТИЕ ОКНА

    public void CloseContracts()
    {
        if (specialContractsWindow != null)
        {
            GetComponent<UIWindowManager>().CloseWindow(specialContractsWindow);
        }

        ClearError();
    }


    // ОБНОВЛЕНИЕ КАРТОЧЕК

    public void RefreshUI()
    {
        if (contractManager == null)
            return;

        foreach (SpecialContractCardUI card in contractCards)
        {
            if (card != null)
            {
                card.Refresh(contractManager, this);
            }
        }
    }


    // ИЗМЕНЕНИЕ АКТИВНОГО КОНТРАКТА

    private void HandleContractChanged()
    {
        if (specialContractsWindow != null &&
            specialContractsWindow.activeInHierarchy)
        {
            ClearError();
            RefreshUI();
        }
    }


    // ПОКУПКА КОНТРАКТА

    public void TryBuyContract(SpecialContractType type)
    {
        ClearError();

        if (contractManager == null)
        {
            ShowError("Менеджер контрактов не назначен.");
            return;
        }

        if (!contractManager.TryStartContract(
                type, out string error))
        {
            if (GetComponent<UIWindowManager>().ShowResourceNotice(error))
                return;
            ShowError(error);
        }
    }


    // СООБЩЕНИЯ ОБ ОШИБКАХ

    private void ShowError(string message)
    {
        if (contractErrorText != null)
        {
            contractErrorText.text = message;
        }
    }

    private void ClearError()
    {
        if (contractErrorText != null)
        {
            contractErrorText.text = "";
        }
    }
}