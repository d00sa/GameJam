using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Music and sound effects for the whole game, made once and kept across scenes.
/// Sounds live in Resources/Audio: BGM/&lt;name&gt; and SFX/&lt;name&gt;. To change a sound, drop in a file with the
/// same name (wav/ogg/mp3). Music follows the scene (see <see cref="MusicFor"/>) and switches for the
/// professor battle / roulette. Clicks, dialogue blips, item pickups and footsteps are picked up automatically.
/// From code: <c>GameAudio.Play("Splash")</c>, <c>GameAudio.Jingle("StageClear")</c>.
/// </summary>
[DefaultExecutionOrder(-900)]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public sealed class GameAudio : MonoBehaviour
{
    public static float MusicVolume = 0.42f;
    public static float SfxVolume = 0.7f;
    private const float Fade = 0.8f;

    private static GameAudio instance;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private AudioSource musicA, musicB, ambience, effects, traffic, dread, scribble;
    private float scribbleSpeed, scribbleSeen = -10f;
    private Vehicle[] vehicles = new Vehicle[0];
    private AudioListener spareEars;   // used only when a scene has no listener of its own (UI-only scenes)
    private float nextEarCheck;
    private float nextVehicleScan;
    private bool wasApproaching;
    private readonly AudioSource[] pitched = new AudioSource[6]; // one-shots with their own pitch
    private int nextPitched;
    private AudioSource activeMusic;
    private string sceneMusic;
    private string playing;
    private float duckUntil;

    // things in the current scene we listen to
    private DialogueSystem dialogue;
    private ConsultationUI consultation;
    private PlayerMovement walker;
    private BusRideEffect bus;
    private WaterGunShowdown showdown;
    private float nextBlip, nextStep;
    private int lastItemCount;
    private float fanfareSeenAt = -10f;
    private bool stepLeft;

    /// <summary>Name of the music playing now (null = silence).</summary>
    public static string CurrentMusic => instance != null ? instance.playing : null;
    public static bool Exists => instance != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (instance != null)
            return;
        var go = new GameObject("Game Audio");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
    }

    /// <summary>Which music a scene uses (null: keep whatever is playing).</summary>
    public static string MusicFor(string scene)
    {
        switch (scene)
        {
            case "Title": return "Title";
            case "Ending": return "Ending";
            case "GameOver": return "GameOver";
            case "Stage01_5_KookminUniversity": return "Campus";
            case "Stage02_1_LunchQueue": return "Battle";
            case "Stage03": return "Office";
            case "Stage03_2": return "Chase";
            case "Stage03_4_MainGate": return "Chase";
            case "Stage03_3_Roulette": return "Roulette";
        }
        if (scene.StartsWith("Stage01")) return "Town";
        if (scene.StartsWith("Stage02")) return "Cafeteria";
        return null;
    }

    // ---------- effects ----------

    public static void Play(string name, float volume = 1f, float pitch = 1f)
    {
        if (instance == null) return;
        var clip = instance.Clip("SFX/" + name);
        if (clip == null) return;
        if (Mathf.Approximately(pitch, 1f))
        {
            instance.effects.PlayOneShot(clip, volume * SfxVolume);
            return;
        }
        var source = instance.pitched[instance.nextPitched];
        instance.nextPitched = (instance.nextPitched + 1) % instance.pitched.Length;
        source.pitch = pitch;
        source.PlayOneShot(clip, volume * SfxVolume);
    }

    /// <summary>Marker on paper: call every frame the pen moves (speed in widths per second).</summary>
    public static void Scribble(float speed)
    {
        if (instance == null) return;
        instance.scribbleSpeed = Mathf.Max(instance.scribbleSpeed, speed);
        instance.scribbleSeen = Time.unscaledTime;
    }

    /// <summary>A short tune over the music (the music dips while it plays).</summary>
    public static void Jingle(string name)
    {
        if (instance == null) return;
        var clip = instance.Clip("SFX/" + name);
        if (clip == null) return;
        instance.effects.PlayOneShot(clip, SfxVolume);
        instance.duckUntil = Time.unscaledTime + clip.length;
    }

    private AudioClip Clip(string path)
    {
        if (!clips.TryGetValue(path, out var clip))
            clips[path] = clip = Resources.Load<AudioClip>("Audio/" + path);
        return clip;
    }

    // ---------- lifecycle ----------

    private void Awake()
    {
        spareEars = gameObject.AddComponent<AudioListener>();
        spareEars.enabled = false;
        musicA = NewSource(true);
        musicB = NewSource(true);
        ambience = NewSource(true);
        traffic = NewSource(true);
        dread = NewSource(true);
        scribble = NewSource(true);
        effects = NewSource(false);
        for (int i = 0; i < pitched.Length; i++)
            pitched[i] = NewSource(false);
        activeMusic = musicA;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Inventory.Instance.Changed += OnInventoryChanged;
        lastItemCount = Inventory.Instance.Count;
    }

    private AudioSource NewSource(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = true;
        return s;
    }

    private void Start() => OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Inventory.Instance.Changed -= OnInventoryChanged;
        Listen(null);
        if (instance == this)
            instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;
        string music = MusicFor(scene.name);
        if (music != null || scene.name == "Title")
            sceneMusic = music;
        CheckListener();
        Listen(DialogueSystem.Existing);
        consultation = FindAnyObjectByType<ConsultationUI>();
        walker = FindAnyObjectByType<PlayerMovement>();
        bus = FindAnyObjectByType<BusRideEffect>();
        showdown = FindAnyObjectByType<WaterGunShowdown>();
    }

    private void Listen(DialogueSystem next)
    {
        if (dialogue == next) return;
        if (dialogue != null)
        {
            dialogue.LineShown -= OnLine;
            dialogue.Started -= OnTalkStarted;
            dialogue.ChoicesChanged -= OnChoices;
        }
        dialogue = next;
        if (dialogue != null)
        {
            dialogue.LineShown += OnLine;
            dialogue.Started += OnTalkStarted;
            dialogue.ChoicesChanged += OnChoices;
        }
    }

    private void OnTalkStarted() => Play("Interact");
    private void OnLine(string speaker, string line) => Play("Talk", 1f, Random.Range(0.95f, 1.1f));
    private void OnChoices() => Play("Cursor", 0.5f);

    private void OnInventoryChanged()
    {
        int count = Inventory.Instance.Count;
        // The item-get fanfare has its own tune; don't stack a pickup sound on top of it.
        if (count > lastItemCount && !ItemGetFanfare.IsOpen && Time.unscaledTime - fanfareSeenAt > 1f)
            Play("Pickup", 0.8f);
        lastItemCount = count;
    }

    // ---------- every frame ----------

    /// <summary>True while the game's own listener stands in for a scene without one.</summary>
    public static bool UsingSpareListener => instance != null && instance.spareEars.enabled;

    // Some scenes (Ending, GameOver) are UI only and have no camera with an AudioListener: with no
    // listener nothing is heard and Unity warns. Switch ours on only when the scene has none.
    private void CheckListener()
    {
        nextEarCheck = Time.unscaledTime + 0.5f;
        bool sceneHasOne = false;
        foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            if (listener != spareEars && listener.isActiveAndEnabled)
            {
                sceneHasOne = true;
                break;
            }
        spareEars.enabled = !sceneHasOne;
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextEarCheck)
            CheckListener();
        if (ItemGetFanfare.IsOpen)
            fanfareSeenAt = Time.unscaledTime;
        UpdateMusic();
        ClickSounds();
        TypingBlips();
        Footsteps();
        BusEngine();
        Traffic();
        Dread();
        Scribbling();
    }

    private void Scribbling()
    {
        bool moving = Time.unscaledTime - scribbleSeen < 0.08f;
        if (moving && !scribble.isPlaying)
        {
            scribble.clip = Clip("SFX/Scribble");
            if (scribble.clip == null) return;
            scribble.time = Random.Range(0f, scribble.clip.length);
            scribble.volume = 0f;
            scribble.Play();
        }
        float speed = Mathf.Clamp01(scribbleSpeed / 1.5f);
        float goal = moving ? (0.15f + 0.3f * speed) * SfxVolume : 0f;
        scribble.volume = Mathf.MoveTowards(scribble.volume, goal, Time.unscaledDeltaTime * 8f);
        scribble.pitch = 0.9f + 0.3f * speed;
        scribbleSpeed = Mathf.MoveTowards(scribbleSpeed, 0f, Time.unscaledDeltaTime * 6f);
        if (!moving && scribble.volume <= 0f && scribble.isPlaying)
            scribble.Stop();
    }

    // Cars on the road: one engine hum that follows the nearest moving car.
    private void Traffic()
    {
        if (Time.unscaledTime >= nextVehicleScan)
        {
            nextVehicleScan = Time.unscaledTime + 0.5f;
            vehicles = FindObjectsByType<Vehicle>(FindObjectsSortMode.None);
        }
        var cam = Camera.main;
        float loudness = 0f, pitch = 1f;
        if (cam != null)
        {
            foreach (var v in vehicles)
            {
                if (v == null || !v.isActiveAndEnabled || v.Speed < 0.3f)
                    continue;
                float near = Mathf.Clamp01(1f - Vector3.Distance(v.transform.position, cam.transform.position) / 28f);
                if (near > loudness)
                {
                    loudness = near;
                    pitch = 0.8f + 0.5f * Mathf.Clamp01(v.CruiseSpeed > 0f ? v.Speed / v.CruiseSpeed : 1f);
                }
            }
        }
        if (loudness <= 0f)
        {
            traffic.volume = Mathf.MoveTowards(traffic.volume, 0f, Time.unscaledDeltaTime);
            if (traffic.volume <= 0f && traffic.isPlaying) traffic.Stop();
            return;
        }
        if (!traffic.isPlaying)
        {
            traffic.clip = Clip("SFX/CarEngine");
            if (traffic.clip == null) return;
            traffic.volume = 0f;
            traffic.Play();
        }
        traffic.volume = Mathf.MoveTowards(traffic.volume, 0.45f * loudness * loudness * SfxVolume, Time.unscaledDeltaTime * 2f);
        traffic.pitch = Mathf.Lerp(traffic.pitch, pitch, Time.unscaledDeltaTime * 3f);
    }

    // The professor closing in: a scare stinger, then a creeping drone until it's over.
    private void Dread()
    {
        bool approaching = showdown != null && showdown.State == WaterGunShowdown.Status.Approaching;
        if (approaching && !wasApproaching)
        {
            Play("Scare");
            dread.clip = Clip("SFX/Dread");
            if (dread.clip != null)
            {
                dread.volume = 0f;
                dread.Play();
            }
        }
        wasApproaching = approaching;
        float goal = approaching ? 0.55f * SfxVolume : 0f;
        dread.volume = Mathf.MoveTowards(dread.volume, goal, Time.unscaledDeltaTime * (approaching ? 0.25f : 1.5f));
        if (!approaching && dread.volume <= 0f && dread.isPlaying)
            dread.Stop();
    }

    private string WantedMusic()
    {
        if (ProfessorBattle.IsOpen) return "ProfessorBattle";
        if (RouletteScreen.IsOpen) return "Roulette";
        if (showdown != null && (showdown.State == WaterGunShowdown.Status.Approaching ||
                                 showdown.State == WaterGunShowdown.Status.GameOver)) return null; // just the heartbeat
        return sceneMusic;
    }

    private void UpdateMusic()
    {
        string wanted = WantedMusic();
        if (wanted != playing)
        {
            playing = wanted;
            var clip = wanted != null ? Clip("BGM/" + wanted) : null;
            var next = activeMusic == musicA ? musicB : musicA;
            if (clip != null)
            {
                next.clip = clip;
                next.volume = 0f;
                next.Play();
                if (wanted == "ProfessorBattle") // a battle cuts straight in, no fade
                {
                    next.volume = MusicVolume;
                    if (activeMusic != null)
                    {
                        activeMusic.Stop();
                        activeMusic.volume = 0f;
                    }
                }
            }
            activeMusic = clip != null ? next : null;
        }

        float target = MusicVolume * (Time.unscaledTime < duckUntil || ItemGetFanfare.IsOpen ? 0.2f : 1f);
        float step = Time.unscaledDeltaTime / Fade;
        foreach (var source in new[] { musicA, musicB })
        {
            float goal = source == activeMusic ? target : 0f;
            source.volume = Mathf.MoveTowards(source.volume, goal, step * MusicVolume * 1.5f);
            if (source != activeMusic && source.volume <= 0f && source.isPlaying)
                source.Stop();
        }
    }

    private static readonly List<RaycastResult> hits = new List<RaycastResult>();

    private void ClickSounds()
    {
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || EventSystem.current == null)
            return;
        var data = new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() };
        hits.Clear();
        EventSystem.current.RaycastAll(data, hits);
        foreach (var hit in hits)
        {
            var selectable = hit.gameObject.GetComponentInParent<Selectable>();
            if (selectable != null && selectable.IsInteractable())
            {
                Play("Click", 0.7f);
                return;
            }
        }
    }

    // Stage 3's dialogue box types letter by letter: soft blips while it does.
    private void TypingBlips()
    {
        if (consultation == null || !consultation.isActiveAndEnabled || !consultation.Typing)
            return;
        if (Time.unscaledTime < nextBlip)
            return;
        nextBlip = Time.unscaledTime + 0.12f;
        Play("Talk", 0.5f, Random.Range(0.95f, 1.08f));
    }

    private void Footsteps()
    {
        if (walker == null || !walker.isActiveAndEnabled || !walker.HasMoveInput || walker.IsMovementLocked ||
            GameSession.GameplayBlocked)
            return;
        if (Time.time < nextStep)
            return;
        nextStep = Time.time + 0.3f;
        stepLeft = !stepLeft;
        Play("Step", 0.6f, stepLeft ? 1f : 1.08f);
    }

    private void BusEngine()
    {
        if (bus == null || !bus.isActiveAndEnabled)
        {
            if (ambience.isPlaying) ambience.Stop();
            return;
        }
        if (!ambience.isPlaying)
        {
            ambience.clip = Clip("SFX/BusEngine");
            if (ambience.clip == null) return;
            ambience.Play();
        }
        float speed = bus.CruiseSpeed > 0f ? Mathf.Clamp01(bus.Speed / bus.CruiseSpeed) : 0f;
        ambience.pitch = Mathf.Lerp(ambience.pitch, 0.75f + 0.55f * speed + (bus.IsHurrying ? 0.25f : 0f), Time.deltaTime * 3f);
        ambience.volume = 0.45f * SfxVolume;
    }
}
