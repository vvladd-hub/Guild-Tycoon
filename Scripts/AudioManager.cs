using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public enum GuildCue
{
    Button, Open, Close, Notice, Upgrade, Purchase, Bell, Denied, Hire, Sweep,
    NewTask, Completed, Reward, Dawn, Night
}

[DefaultExecutionOrder(500)]
[DisallowMultipleComponent]
public sealed class AudioManager : MonoBehaviour
{
    [SerializeField] private TimeManager clock;
    [SerializeField] private Transform visitorRoot;
    [SerializeField] private Bounds guildBounds;
    [SerializeField] private AudioMixerGroup music, sfx, ambience;
    [SerializeField, Range(.5f, 10f)] private float transition = 3f;
    [SerializeField, Range(0, 1)] private float crowdLevel = .28f;
    [SerializeField] private AudioClip dayMusic, nightMusic, dayOutside, nightOutside, visitors;
    [System.Serializable]
    private struct Effect
    {
        public GuildCue cue;
        public AudioClip clip;
    }
    [SerializeField] private Effect[] effects;

    private static AudioManager instance;
    private readonly AudioSource[] voices = new AudioSource[6];
    private readonly Dictionary<GuildCue, AudioClip> clips = new();
    private readonly Dictionary<GuildCue, float> next = new();
    private readonly List<AdventurerMovement> people = new();
    private Track[] tracks;
    private bool night, activeVisitors, soundOn, musicOn;
    private float blend, crowd, sampleAt, newTaskAt;

    private void Awake()
    {
        if (instance && instance != this)
        {
            enabled = false;
            return;
        }
        instance = this;
        foreach (var e in effects) clips[e.cue] = e.clip;
        for (int i = 0; i < voices.Length; i++)
            voices[i] = Source("SFX " + i, sfx);
        tracks = new[] {
            new Track(this, dayMusic, music), new Track(this, nightMusic, music),
            new Track(this, dayOutside, ambience), new Track(this, nightOutside, ambience),
            new Track(this, visitors, ambience)
        };
        RefreshSettings();
    }

    private AudioSource Source(string label, AudioMixerGroup group)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = group;
        source.dopplerLevel = 0;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 36;
        source.maxDistance = 90;
        return source;
    }

    public static void RefreshSettings()
    {
        if (!instance) return;
        instance.musicOn = PlayerPrefs.GetInt("MusicEnabled", 0) == 1;
        instance.soundOn = PlayerPrefs.GetInt("SoundEnabled", 1) == 1;
        if (!instance.soundOn) instance.ClearEffects();
    }

    private void ClearEffects()
    {
        foreach (var voice in voices) voice.Stop();
        next.Clear();
        newTaskAt = 0;
    }

    public static void Play(GuildCue cue, Vector3? position = null)
    {
        if (!instance || !instance.isActiveAndEnabled || !instance.soundOn) return;
        instance.Emit(cue, position);
    }

    private void Emit(GuildCue cue, Vector3? position)
    {
        float now = Time.unscaledTime;
        if (!clips.TryGetValue(cue, out var clip) || !clip ||
            (next.TryGetValue(cue, out float until) && now < until)) return;

        AudioSource free = null;
        foreach (var voice in voices)
        {
            if (voice.isPlaying && voice.clip == clip) return;
            if (!voice.isPlaying && !free) free = voice;
        }
        if (!free) return;
        next[cue] = now + (position.HasValue ? 1.5f : .1f);
        free.clip = clip;
        free.volume = cue == GuildCue.Button ? .45f : .8f;
        free.spatialBlend = position.HasValue ? .85f : 0;
        if (position.HasValue) free.transform.position = position.Value;
        free.Play();
    }

    public static void TaskReplaced()
    {
        Play(GuildCue.Reward);
        if (instance && instance.soundOn)
            instance.newTaskAt = Time.unscaledTime + .55f;
    }

    // Восстановление времени не является рассветом или наступлением ночи.
    public static void Restored(bool isNight)
    {
        if (!instance) return;
        instance.ClearEffects();
        instance.night = isNight;
        instance.blend = isNight ? 1 : 0;
        instance.sampleAt = instance.crowd = 0;
    }

    private void Start() => Restored(clock.IsNight);

    private bool HasVisitors()
    {
        visitorRoot.GetComponentsInChildren(false, people);
        foreach (var person in people)
            if (guildBounds.Contains(person.transform.position)) return true;
        return false;
    }

    private void LateUpdate()
    {
        if (night != clock.IsNight)
        {
            night = clock.IsNight;
            Play(night ? GuildCue.Night : GuildCue.Dawn);
        }
        if (newTaskAt > 0 && Time.unscaledTime >= newTaskAt)
        {
            newTaskAt = 0;
            Play(GuildCue.NewTask);
        }
        if (Time.unscaledTime >= sampleAt)
        {
            sampleAt = Time.unscaledTime + .75f;
            activeVisitors = HasVisitors();
        }

        float step = Time.unscaledDeltaTime / transition;
        blend = Mathf.MoveTowards(blend, night ? 1 : 0, step);
        crowd = Mathf.MoveTowards(crowd, activeVisitors ? 1 : 0, step);
        float dayGain = Mathf.Sqrt(1 - blend);
        float nightGain = Mathf.Sqrt(blend);
        double dsp = AudioSettings.dspTime;
        tracks[0].Update(dsp, musicOn ? dayGain : 0);
        tracks[1].Update(dsp, musicOn ? nightGain : 0);
        tracks[2].Update(dsp, soundOn ? dayGain : 0);
        tracks[3].Update(dsp, soundOn ? nightGain : 0);
        tracks[4].Update(dsp, soundOn ? crowd * crowdLevel : 0);
    }

    private void OnDisable()
    {
        if (tracks == null) return;
        ClearEffects();
        foreach (var track in tracks) track.Stop();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // Одна логическая петля. Вторая дорожка нужна только на стыке.
    private sealed class Track
    {
        private const double Overlap = .4;
        private AudioSource current, incoming;
        private double start, end;
        private bool scheduled;

        public Track(AudioManager manager, AudioClip clip, AudioMixerGroup group)
        {
            current = manager.Source(clip.name + " A", group);
            incoming = manager.Source(clip.name + " B", group);
            current.clip = incoming.clip = clip;
        }

        public void Stop()
        {
            if (end == 0) return;
            current.Stop();
            incoming.Stop();
            scheduled = false;
            end = 0;
        }

        public void Update(double now, float gain)
        {
            if (gain <= 0)
            {
                Stop();
                return;
            }
            if (scheduled && now >= end)
            {
                current.Stop();
                (current, incoming) = (incoming, current);
                start = end - Overlap;
                end = start + current.clip.length;
                scheduled = false;
            }
            if (now >= end)
            {
                start = now + .12;
                end = start + current.clip.length;
                current.volume = 0;
                current.PlayScheduled(start);
            }
            if (!scheduled && now >= end - Overlap - 1)
            {
                incoming.volume = 0;
                incoming.PlayScheduled(end - Overlap);
                scheduled = true;
            }
            float t = Mathf.Clamp01((float)((now - end + Overlap) / Overlap));
            current.volume = gain * Mathf.Sqrt(1 - t) * Mathf.Clamp01((float)((now - start) / .08));
            if (scheduled) incoming.volume = gain * Mathf.Sqrt(t);
        }
    }
}
