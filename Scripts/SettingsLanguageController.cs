
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class SettingsLanguageController : MonoBehaviour
{
    [Header("Тексты настроек")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text soundLabel;
    [SerializeField] private TMP_Text musicLabel;
    [SerializeField] private TMP_Text languageLabel;
    [SerializeField] private TMP_Text languageButtonText;
    [SerializeField] private TMP_Text reportButtonText;

    private const string LanguageKey = "GuildTycoon.Language";

    internal static bool IsEnglish => PlayerPrefs.GetInt(LanguageKey, 0) == 1;

    // Окно настроек при запуске может быть неактивно.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterLanguage()
    {
        SceneManager.sceneLoaded -= ApplyOnLoad;
        SceneManager.sceneLoaded += ApplyOnLoad;
    }

    private static void ApplyOnLoad(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "GuildMechanics")
            ApplyToScene(scene);
    }

    public void SwitchLanguage()
    {
        PlayerPrefs.SetInt(LanguageKey, IsEnglish ? 0 : 1);
        PlayerPrefs.Save();
        ApplyToScene(gameObject.scene);
    }

    private static void ApplyToScene(Scene scene)
    {
        var translator = IsEnglish ? GuildEnglishText.Instance : null;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name == "PlayerNameText") continue;
                var input = label.GetComponentInParent<TMP_InputField>(true);
                if (input && input.textComponent == label) continue;
                if (label.textPreprocessor != null && !(label.textPreprocessor is GuildEnglishText))
                    continue;

                label.textPreprocessor = translator;
                label.havePropertiesChanged = true;
                label.SetAllDirty();
            }
        }
    }
}
