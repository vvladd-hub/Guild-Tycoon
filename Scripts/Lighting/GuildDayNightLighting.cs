using System;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class GuildDayNightLighting : MonoBehaviour
{
    [Serializable]
    private sealed class LightingKey
    {
        [Range(0f, 24f)] public float hour;
        public Color sunlight = Color.white;
        [Min(0f)] public float sunIntensity = 1f;
        public Vector2 sunPitchYaw = new Vector2(55f, 325f);
        public Color ambient = Color.gray;
        [Range(0f, 1f)] public float shadowStrength = 1f;
        [Min(0f)] public float torchIntensity;
    }

    [Header("Источники")]
    [SerializeField] private TimeManager timeManager;
    [SerializeField] private Light mainLight;
    [SerializeField] private Light[] torchLights;

    [Header("Цикл освещения по игровым часам")]
    [SerializeField] private LightingKey[] keys;

    private void OnEnable()
    {
        RefreshLighting();
    }

    private void LateUpdate()
    {
        // TimeManager уже обновил время (или восстановил его из сохранения).
        RefreshLighting();
    }

    private void RefreshLighting()
    {
        if (timeManager == null || mainLight == null || keys == null || keys.Length == 0)
            return;

        float hour = Mathf.Repeat(timeManager.CurrentHour, 24f);
        LightingKey previous = null;
        LightingKey next = null;
        float elapsed = 24f;
        float remaining = 24f;

        // Ключи можно переставлять в Inspector. Дистанции по кругу суток
        // обеспечивают непрерывное освещение между последним и первым ключами.
        foreach (LightingKey key in keys)
        {
            if (key == null)
                continue;

            float keyHour = Mathf.Repeat(key.hour, 24f);
            float sinceKey = Mathf.Repeat(hour - keyHour, 24f);
            float untilKey = Mathf.Repeat(keyHour - hour, 24f);

            if (sinceKey < elapsed)
            {
                elapsed = sinceKey;
                previous = key;
            }
            if (untilKey < remaining)
            {
                remaining = untilKey;
                next = key;
            }
        }

        if (previous == null || next == null)
            return;

        float interval = elapsed + remaining;
        float blend = interval > 0.0001f ? Mathf.SmoothStep(0f, 1f, elapsed / interval) : 0f;

        mainLight.color = Color.Lerp(previous.sunlight, next.sunlight, blend);
        mainLight.intensity = Mathf.Lerp(previous.sunIntensity, next.sunIntensity, blend);
        mainLight.shadowStrength = Mathf.Lerp(previous.shadowStrength, next.shadowStrength, blend);
        Quaternion previousRotation = Quaternion.Euler(previous.sunPitchYaw.x, previous.sunPitchYaw.y, 0f);
        Quaternion nextRotation = Quaternion.Euler(next.sunPitchYaw.x, next.sunPitchYaw.y, 0f);
        mainLight.transform.rotation = Quaternion.Slerp(previousRotation, nextRotation, blend);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(previous.ambient, next.ambient, blend);

        if (torchLights == null)
            return;

        float localIntensity = Mathf.Lerp(previous.torchIntensity, next.torchIntensity, blend);
        foreach (Light torch in torchLights)
        {
            if (torch == null)
                continue;

            // Родитель — существующий вариант мебели, поэтому при смене
            // визуальной стадии источник включается и исчезает вместе с факелом.
            torch.intensity = localIntensity;
            torch.enabled = localIntensity > 0.01f;
        }
    }
}

