
using UnityEngine;
using TMPro;

public class ReportCharacterCounter : MonoBehaviour
{
    [Header("Поле ввода репорта")]
    [SerializeField] private TMP_InputField reportInput;

    [Header("Счётчик символов")]
    [SerializeField] private TMP_Text counterText;

    private const int MaxCharacters = 1000;

    private void OnEnable()
    {
        if (reportInput == null)
            return;

        // Ограничиваем ввод 1000 символами.
        reportInput.characterLimit = MaxCharacters;

        // Следим за изменением текста.
        reportInput.onValueChanged.AddListener(
            UpdateCounter
        );

        // Показываем текущее количество символов.
        UpdateCounter(reportInput.text);
    }

    private void OnDisable()
    {
        if (reportInput != null)
        {
            reportInput.onValueChanged.RemoveListener(
                UpdateCounter
            );
        }
    }

    private void UpdateCounter(string text)
    {
        if (counterText == null)
            return;

        int characterCount = text.Length;

        counterText.text =
            characterCount + "/" + MaxCharacters;
    }
}
