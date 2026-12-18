using UnityEngine;

// One named sound effect, set up in the Inspector.
[System.Serializable]
public class Sound
{
    public string name;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    [Range(0f, 0.5f)] public float randomPitch = 0.05f;   // small pitch change so repeats don't sound robotic
}

// AUDIO MANAGER (Singleton + DontDestroyOnLoad)
// - One AudioSource plays looping background music, another plays sound effects.
// - Any script can play a sound with: AudioManager.Instance.PlaySFX("Gold");
// - Music keeps playing between scenes because this object is never destroyed.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Music")]
    public AudioClip menuMusic;
    public AudioClip levelMusic;
    [Range(0f, 1f)] public float musicVolume = 0.45f;

    [Header("Sound effects")]
    public Sound[] sounds;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource.loop = true;
        musicSource.volume = musicVolume;
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 0.8f);   // saved from the menu slider
    }

    public void PlayMenuMusic() { PlayMusic(menuMusic); }
    public void PlayLevelMusic() { PlayMusic(levelMusic); }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying) return;   // already playing, don't restart
        musicSource.clip = clip;
        musicSource.Play();
    }

    public void StopMusic()
    {
        musicSource.Stop();
    }

    public void PlaySFX(string soundName)
    {
        foreach (Sound s in sounds)
        {
            if (s.name != soundName) continue;
            sfxSource.pitch = 1f + Random.Range(-s.randomPitch, s.randomPitch);
            sfxSource.PlayOneShot(s.clip, s.volume);
            return;
        }
        Debug.LogWarning("AudioManager: no sound called " + soundName);
    }

    public float MasterVolume
    {
        get { return AudioListener.volume; }
        set
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat("MasterVolume", value);
        }
    }
}
