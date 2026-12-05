using UnityEngine;

public class UISound : MonoBehaviour
{
    public static UISound Instance { get; private set; }

    [SerializeField] AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] float volume = 1f;
    AudioSource source;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.ignoreListenerPause = true; // so it still works when paused
    }

    public static void Play()
    {
        if (Instance != null && Instance.clickClip != null)
            Instance.source.PlayOneShot(Instance.clickClip, Instance.volume);
    }
}