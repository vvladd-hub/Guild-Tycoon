using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public sealed class GuildLoading : MonoBehaviour
{
    [SerializeField] private string destination = "Assets/Scenes/Development/Vlad/GuildMechanics.unity";
    [SerializeField] private RawImage logo, frame;
    [SerializeField] private LoadingGold fill;
    [SerializeField] private Text version;
    [SerializeField, Min(.1f)] private float fadeSeconds = .28f;
    [SerializeField, Min(10)] private float timeoutSeconds = 90f;

    private Rect lastSafe;
    private Vector2 lastSize;
    private bool failed;

    private void Awake()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // Android: для экономичного режима замените 60 на 30.
        const int targetFps = 60;
        Application.targetFrameRate = targetFps;
#endif
        DontDestroyOnLoad(gameObject);
        fill.Progress = 0;
        Layout();
    }

    private void Update()
    {
        if (lastSafe != Screen.safeArea || lastSize != ((RectTransform)transform).rect.size)
            Layout();
    }

    public void Layout()
    {
        lastSafe = Screen.safeArea;
        lastSize = ((RectTransform)transform).rect.size;
        if (lastSize.x <= 0 || lastSize.y <= 0 || Screen.width == 0 || Screen.height == 0) return;
        Rect safe = lastSafe;
        if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0,0,Screen.width,Screen.height);
        float w = lastSize.x, h = lastSize.y;
        float center = safe.center.x * w / Screen.width;
        float bottom = safe.yMin * h / Screen.height;
        float top = safe.yMax * h / Screen.height;
        float width = safe.width * w / Screen.width;
        float size = Mathf.Min(width * .88f, h * .415f, (top-bottom)*.55f);
        float height = size * logo.texture.height / logo.texture.width;
        Place(logo.rectTransform,center,Mathf.Clamp(h*.553f,bottom+height/2,top-height/2),size,height);

        float bar = width * .855f;
        float barHeight = bar * frame.texture.height / frame.texture.width;
        float labelHeight = Mathf.Min(width*.065f,h*.036f);
        float labelY = Mathf.Max(bottom+labelHeight*.75f,h*.056f);
        float barY = Mathf.Max(h*.109f,labelY+labelHeight*.85f+barHeight*.5f);
        Place(frame.rectTransform,center,barY,bar,barHeight);
        Place(version.rectTransform,center,labelY,width*.95f,failed ? labelHeight*3 : labelHeight);
        version.fontSize = Mathf.RoundToInt(labelHeight*.63f);
        if (failed) version.rectTransform.anchoredPosition = new Vector2(center,barY);
    }

    private static void Place(RectTransform item,float x,float y,float width,float height)
    {
        item.anchorMin = item.anchorMax = Vector2.zero;
        item.anchoredPosition = new Vector2(x,y);
        item.sizeDelta = new Vector2(width,height);
    }

    private IEnumerator Start()
    {
        double deadline = Time.realtimeSinceStartupAsDouble + timeoutSeconds;
        AsyncOperation load = null;
        try
        {
            if (Application.CanStreamedLevelBeLoaded(destination))
                load = SceneManager.LoadSceneAsync(destination, LoadSceneMode.Single);
        }
        catch (System.Exception exception) { Debug.LogException(exception); }
        if (load == null) { Fail(); yield break; }

        while (!load.isDone)
        {
            if (Time.realtimeSinceStartupAsDouble > deadline) { Fail(); yield break; }
            Advance(load.progress);
            yield return null;
        }

        // После активации ждём штатного Start, включая восстановление или сообщение об ошибке.
        var save = Object.FindAnyObjectByType<SaveManager>();
        if (!save) { Fail(); yield break; }
        while (!save.InitializationFinished)
        {
            if (!save.isActiveAndEnabled || Time.realtimeSinceStartupAsDouble > deadline)
            {
                Fail();
                yield break;
            }
            Advance(.9f);
            yield return null;
        }
        var group = GetComponent<CanvasGroup>();
        while (group.alpha > 0)
        {
            Advance(1);
            group.alpha = Mathf.MoveTowards(group.alpha, 0, VisualStep / fadeSeconds);
            yield return null;
        }
        Destroy(gameObject);
    }

    // Долгий кадр активации не должен пропустить всю анимацию.
    private static float VisualStep => Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

    private void Advance(float target)
    {
        fill.Progress = Mathf.MoveTowards(fill.Progress, target, VisualStep * 6f);
    }

    private void Fail()
    {
        failed = true;
        frame.gameObject.SetActive(false);
        const string error = "Ошибка загрузки. Перезапустите игру.";
        version.text = SettingsLanguageController.IsEnglish ? GuildEnglishText.Instance.PreprocessText(error) : error;
        Layout();
        Debug.LogError("GuildLoading: не удалось запустить " + destination);
    }
}
