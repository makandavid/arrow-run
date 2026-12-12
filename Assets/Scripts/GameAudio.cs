using UnityEngine;

public class GameAudio : MonoBehaviour
{
    public static GameAudio Instance { get; private set; }

    [Header("Clips")]
    [SerializeField] private AudioClip arrowSwish;
    [SerializeField] private AudioClip enemyHit;
    [SerializeField] private AudioClip playerHit;
    [SerializeField] private AudioClip shieldBlock;
    [SerializeField] private AudioClip winJingle;
    [SerializeField] private AudioClip loseSound;
    [SerializeField] private AudioClip tripleShotPickupSound;
    [SerializeField] private AudioClip teleportSound;

    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.8f;

    [Header("Music")]
    [SerializeField] private AudioClip backgroundMusic;

    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 0.45f;

    private AudioSource source;   // 2D: shots, the player's own hit, win/lose
    private AudioSource spatial;  // 3D: enemy and shield, moved to the event before playing
    private AudioSource music;    // 2D, looping

    private void Awake()
    {
        Instance = this;

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        var spatialObject = new GameObject("Sfx 3D");
        spatialObject.transform.SetParent(transform, false);

        spatial = spatialObject.AddComponent<AudioSource>();
        spatial.playOnAwake = false;
        spatial.spatialBlend = 1f;
        spatial.rolloffMode = AudioRolloffMode.Linear; // predictable loudness at the enemy's 15-50 m
        spatial.minDistance = 5f;
        spatial.maxDistance = 100f;

        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.spatialBlend = 0f;
        music.loop = true;
        music.clip = backgroundMusic;
        music.volume = musicVolume;
        if (backgroundMusic != null) music.Play();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void PlayShot() { if (Instance != null) Instance.Play2D(Instance.arrowSwish); }
    public static void PlayPlayerHit() { if (Instance != null) Instance.Play2D(Instance.playerHit); }
    public static void PlayWin() { if (Instance != null) Instance.PlayEnding(Instance.winJingle); }
    public static void PlayLose() { if (Instance != null) Instance.PlayEnding(Instance.loseSound); }
    public static void PlayTeleport() { if (Instance != null) Instance.Play2D(Instance.teleportSound); }

    public static void PlayEnemyHit(Vector3 position)
    {
        if (Instance != null) Instance.Play3D(Instance.enemyHit, position);
    }

    public static void PlayShieldBlock(Vector3 position)
    {
        if (Instance != null) Instance.Play3D(Instance.shieldBlock, position);
    }

    public static void PlayTripleShotPickup(Vector3 position)
    {
        if (Instance != null) Instance.Play3D(Instance.tripleShotPickupSound, position);
    }

    private void Play2D(AudioClip clip)
    {
        if (clip != null) source.PlayOneShot(clip, volume);
    }

    // The win/lose jingle replaces the music instead of playing on top of it.
    private void PlayEnding(AudioClip clip)
    {
        if (clip == null) return;

        music.Stop();
        Play2D(clip);
    }

    private void Play3D(AudioClip clip, Vector3 position)
    {
        if (clip == null) return;

        spatial.transform.position = position;
        spatial.PlayOneShot(clip, volume);
    }
}
