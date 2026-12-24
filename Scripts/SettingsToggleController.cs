
using UnityEngine;
using UnityEngine.UI;

public class SettingsToggleController : MonoBehaviour
{
    [Header("Переключатели")]
    [SerializeField] private Image soundToggleImage;
    [SerializeField] private Image musicToggleImage;

    [Header("Изображения состояний")]
    [SerializeField] private Sprite toggleOnSprite;
    [SerializeField] private Sprite toggleOffSprite;

    private bool soundEnabled = true;
    private bool musicEnabled = false;

    private void Awake()
    {
        // Загружаем ранее сохранённые настройки.
        soundEnabled =
            PlayerPrefs.GetInt("SoundEnabled", 1) == 1;

        musicEnabled =
            PlayerPrefs.GetInt("MusicEnabled", 0) == 1;

        UpdateToggleImages();
    }

    public void ToggleSound()
    {
        soundEnabled = !soundEnabled;

        PlayerPrefs.SetInt(
            "SoundEnabled",
            soundEnabled ? 1 : 0
        );

        PlayerPrefs.Save();
        AudioManager.RefreshSettings();

        UpdateToggleImages();

        Debug.Log(
            "Звуковые эффекты: " +
            (soundEnabled ? "ВКЛ" : "ВЫКЛ")
        );
    }

    public void ToggleMusic()
    {
        musicEnabled = !musicEnabled;

        PlayerPrefs.SetInt(
            "MusicEnabled",
            musicEnabled ? 1 : 0
        );

        PlayerPrefs.Save();
        AudioManager.RefreshSettings();

        UpdateToggleImages();

        Debug.Log(
            "Музыка: " +
            (musicEnabled ? "ВКЛ" : "ВЫКЛ")
        );
    }

    private void UpdateToggleImages()
    {
        if (soundToggleImage != null)
        {
            soundToggleImage.sprite =
                soundEnabled
                ? toggleOnSprite
                : toggleOffSprite;
        }

        if (musicToggleImage != null)
        {
            musicToggleImage.sprite =
                musicEnabled
                ? toggleOnSprite
                : toggleOffSprite;
        }
    }
}
