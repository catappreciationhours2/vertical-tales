using UnityEngine;
using UnityEngine.SceneManagement;

// Plays all music and sound effects. Creates itself automatically (you never place it in a scene).
// Volumes are saved and controlled from the Settings menu. Clips come from GameAssets.asset.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private class Channel
    {
        public AudioSource src;
        public float fade;      // 0..1
        public float target;    // 0 or 1
        public float speed;     // per second
    }

    private Channel[] channels = new Channel[2];
    private int current = 0;
    private AudioSource sfxSource;
    private AudioClip currentMusicClip;

    // ---- volumes (0..1), saved in PlayerPrefs
    public static float MasterVolume
    {
        get { return PlayerPrefs.GetFloat("vol_master", 1f); }
        set { PlayerPrefs.SetFloat("vol_master", Mathf.Clamp01(value)); }
    }
    public static float MusicVolume
    {
        get { return PlayerPrefs.GetFloat("vol_music", 0.7f); }
        set { PlayerPrefs.SetFloat("vol_music", Mathf.Clamp01(value)); }
    }
    public static float SfxVolume
    {
        get { return PlayerPrefs.GetFloat("vol_sfx", 0.9f); }
        set { PlayerPrefs.SetFloat("vol_sfx", Mathf.Clamp01(value)); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        for (int i = 0; i < 2; i++)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f;
            channels[i] = new Channel { src = s, fade = 0f, target = 0f, speed = 1f };
        }
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        SceneManager.sceneLoaded += OnSceneLoaded;
        GameEvents.CharacterSwitched += OnCharacterSwitched;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            GameEvents.CharacterSwitched -= OnCharacterSwitched;
            Instance = null;
        }
    }

    private void Update()
    {
        float vol = MusicVolume * MasterVolume;
        for (int i = 0; i < 2; i++)
        {
            Channel c = channels[i];
            c.fade = Mathf.MoveTowards(c.fade, c.target, c.speed * Time.unscaledDeltaTime);
            c.src.volume = c.fade * vol;
            if (c.target <= 0f && c.fade <= 0f && c.src.isPlaying) c.src.Stop();
        }
    }

    // ------------------------------------------------------------------ music

    public static void Music(AudioClip clip, bool loop = true, float fadeTime = 0.8f)
    {
        if (Instance != null) Instance.PlayMusic(clip, loop, fadeTime);
    }

    public static void StopMusic(float fadeTime = 0.8f)
    {
        if (Instance != null) Instance.PlayMusic(null, true, fadeTime);
    }

    public void PlayMusic(AudioClip clip, bool loop = true, float fadeTime = 0.8f)
    {
        float speed = 1f / Mathf.Max(0.01f, fadeTime);

        if (clip != null && clip == currentMusicClip && channels[current].src.isPlaying && channels[current].target > 0f) return;

        // fade out the current channel
        channels[current].target = 0f;
        channels[current].speed = speed;
        currentMusicClip = clip;
        if (clip == null) return;

        current = 1 - current;
        Channel c = channels[current];
        c.src.Stop();
        c.src.clip = clip;
        c.src.loop = loop;
        c.fade = 0f;
        c.target = 1f;
        c.speed = speed;
        c.src.volume = 0f;
        c.src.Play();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshSceneMusic();
    }

    private void OnCharacterSwitched(int index)
    {
        // Whenever the music in this room is "the active character's theme", swap it with the character.
        RefreshSceneMusic(0.4f);
    }

    public void RefreshSceneMusic(float fade = 1.0f)
    {
        string s = SceneManager.GetActiveScene().name;
        GameAssets a = GameAssets.Instance;

        // The intro cutscene starts its own audio.
        if (FindAnyObjectByType<CutsceneController>() != null) return;

        // The current character's theme plays everywhere that has no music of its own.
        AudioClip theme = GameState.ActiveCharacter == GameState.Mycena ? a.mycenaBattleTheme : a.osseonBattleTheme;
        if (theme == null) theme = GameState.ActiveCharacter == GameState.Mycena ? a.osseonBattleTheme : a.mycenaBattleTheme;

        if (s == SceneNames.Corridor || s == SceneNames.Arena) PlayMusic(theme, true, fade);
        else if (s == SceneNames.Town) PlayMusic(a.townMusic != null ? a.townMusic : theme, true, fade);
        else PlayMusic(a.templeMusic != null ? a.templeMusic : theme, true, fade);   // temple / anything else
    }

    // ------------------------------------------------------------------ sound effects

    public static void Sfx(AudioClip clip, float volume = 1f)
    {
        if (Instance != null && clip != null) Instance.sfxSource.PlayOneShot(clip, volume * SfxVolume * MasterVolume);
    }

    public static void Click()
    {
        Sfx(GameAssets.Instance.uiClick);
    }

    public static void Blip(Who who)
    {
        if (Instance == null) return;
        AudioClip c = GameAssets.Instance.BlipFor(who);
        if (c == null) return;
        Instance.sfxSource.pitch = Random.Range(0.94f, 1.08f);
        Instance.sfxSource.PlayOneShot(c, 0.7f * SfxVolume * MasterVolume);
        Instance.sfxSource.pitch = 1f;
    }
}
