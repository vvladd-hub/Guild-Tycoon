using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class ReportValidation : MonoBehaviour
{
    [Header("Элементы репорта")]
    [SerializeField] private TMP_InputField reportInput;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button sendButton;
    [SerializeField] private TMP_Text playerNameText;

    private const int MinCharacters = 10;
    private const string Endpoint = "https://example.invalid/functions/v1/submit-report";
    private const string PublishableKey = "DEMO_PUBLIC_KEY";
    private const string InstallationKey = "GuildTycoon.InstallationId";

    [Serializable]
    private class Payload
    {
        public string report_id, installation_id, player_name, message;
        public string app_version, platform, device_model, language;
    }

    private string reportId;
    private string submittedMessage;
    private UnityWebRequest pending;

    private void OnEnable()
    {
        if (reportInput) reportInput.onValueChanged.AddListener(OnEdit);
    }

    private void OnDisable()
    {
        if (reportInput) reportInput.onValueChanged.RemoveListener(OnEdit);
        if (statusText) statusText.text = "";
    }

    private void OnEdit(string text)
    {
        statusText.text = "";
        if (pending == null && text != submittedMessage)
            reportId = null;
    }

    private static string InstallationId()
    {
        string id = PlayerPrefs.GetString(InstallationKey, "");
        if (Guid.TryParseExact(id, "D", out var guid) && guid != Guid.Empty)
            return id;
        id = Guid.NewGuid().ToString("D");
        PlayerPrefs.SetString(InstallationKey, id);
        PlayerPrefs.Save();
        return id;
    }

    private Payload Prepare(string message)
    {
        if (reportId == null || message != submittedMessage)
            reportId = Guid.NewGuid().ToString("D");
        submittedMessage = message;
        return new Payload
        {
            report_id = reportId,
            installation_id = InstallationId(),
            player_name = playerNameText.text,
            message = message,
            app_version = Application.version,
            platform = Application.platform.ToString(),
            device_model = SystemInfo.deviceModel,
            language = SettingsLanguageController.IsEnglish ? "EN" : "RU"
        };
    }

    public void ValidateReport()
    {
        if (pending != null) return;
        if (!reportInput || !statusText || !sendButton || !playerNameText)
        {
            Debug.LogWarning("Не назначены элементы проверки репорта.");
            return;
        }

        string message = reportInput.text;
        int length = message.Trim().Length;
        if (length < MinCharacters)
        {
            statusText.text = length == 0 ? "Опишите проблему." : "Минимум 10 символов.";
            return;
        }

        statusText.text = "";
        sendButton.interactable = false;
        try
        {
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(Prepare(message)));
            pending = new UnityWebRequest(Endpoint, UnityWebRequest.kHttpVerbPOST);
            pending.uploadHandler = new UploadHandlerRaw(body);
            pending.downloadHandler = new DownloadHandlerBuffer();
            pending.timeout = 15;
            pending.redirectLimit = 0;
            pending.SetRequestHeader("Content-Type", "application/json");
            pending.SetRequestHeader("apikey", PublishableKey);
            // Запрос завершается и при скрытом окне. Повтор возможен только вручную.
            pending.SendWebRequest().completed += OnCompleted;
        }
        catch (Exception)
        {
            Release();
            Finish(0);
        }
    }

    private void OnCompleted(AsyncOperation operation)
    {
        if (pending == null) return;
        long code = pending.responseCode;
        if (pending.result == UnityWebRequest.Result.ConnectionError ||
            pending.result == UnityWebRequest.Result.DataProcessingError)
            code = 0;
        Release();
        Finish(code);
    }

    private void Finish(long code)
    {
        sendButton.interactable = true;
        if (code == 200)
        {
            reportId = null;
            // Не стираем новый черновик, введённый во время запроса.
            if (reportInput.text == submittedMessage) reportInput.text = "";
            submittedMessage = null;
        }
        statusText.text = code switch
        {
            200 => "Репорт отправлен",
            400 => "Некорректное сообщение",
            401 => "Ошибка подключения",
            429 => "Слишком частая отправка",
            _ => "Не удалось отправить репорт"
        };
    }

    private void Release()
    {
        var request = pending;
        pending = null;
        request?.Dispose();
    }

    private void OnDestroy()
    {
        Release();
    }
}

