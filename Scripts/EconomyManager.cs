using UnityEngine;
using TMPro;

public class EconomyManager : MonoBehaviour
{
    [SerializeField] private int gold = 0;

    [Header("Магические кристаллы")]
    [SerializeField] private int crystals = 0;



    [Header("UI")]
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text crystalsText;


    public int Gold
    {
        get { return gold; }
    }

    public int Crystals
    {
        get { return crystals; }
    }



    private void Start()
    {
        UpdateGoldText();
        UpdateCrystalsText();
    }


    public void AddGold(int amount)
    {
        gold += amount;

        UpdateGoldText();
        if (PlayerTaskManager.Instance != null)
        {
            PlayerTaskManager.Instance.ReportProgress(
                PlayerTaskType.EarnGold,
                amount
            );
        }
        Debug.Log(
            "Получено золота: " + amount +
            ". Текущий баланс: " + gold
        );
    }

    public void SpendGold(int amount)
    {
        gold -= amount;

        UpdateGoldText();

        Debug.Log(
            "Потрачено золота: " + amount +
            ". Текущий баланс: " + gold
        );
    }

    public void AddCrystals(int amount)
    {
        if (amount <= 0)
            return;

        crystals += amount;

        UpdateCrystalsText();

        Debug.Log(
            "Получено кристаллов: " + amount +
            ". Текущий баланс: " + crystals
        );
    }

    public bool TrySpendCrystals(int amount)
    {
        if (amount <= 0)
            return false;

        // Не позволяем потратить больше,
        // чем находится на балансе.
        if (crystals < amount)
        {
            Debug.Log(
                "Недостаточно магических кристаллов."
            );

            return false;
        }

        crystals -= amount;

        UpdateCrystalsText();

        Debug.Log(
            "Потрачено кристаллов: " + amount +
            ". Осталось: " + crystals
        );

        return true;
    }
    public void LoadEconomyData(int savedGold, int savedCrystals)
    {
        gold = savedGold;
        crystals = Mathf.Max(0, savedCrystals);

        UpdateGoldText();
        UpdateCrystalsText();
    }
    private void UpdateGoldText()
    {
        if (goldText == null)
            return;

        goldText.text = gold.ToString();
    }

    private void UpdateCrystalsText()
    {
        if (crystalsText == null)
            return;

        crystalsText.text = crystals.ToString();
    }

}