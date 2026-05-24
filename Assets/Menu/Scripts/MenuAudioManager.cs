using UnityEngine;

/// <summary>
/// Plays the menu soundtrack in a loop while the player is in the menu scene.
/// The audio stops naturally when navigating to a minijuego (different scene).
/// </summary>
public class MenuAudioManager : MonoBehaviour
{
    [SerializeField] AudioClip soundtrack;
    [Range(0f, 1f)] [SerializeField] float volume = 0.45f;

    AudioSource _source;

    void Awake()
    {
        _source = GetComponent<AudioSource>();
        if (_source == null) _source = gameObject.AddComponent<AudioSource>();
        _source.spatialBlend = 0f;
        _source.loop         = true;
        _source.playOnAwake  = false;
        _source.volume       = volume;
        if (soundtrack != null) _source.clip = soundtrack;
    }

    void OnEnable()
    {
        if (_source != null && _source.clip != null && !_source.isPlaying)
            _source.Play();
    }

    void OnDisable()
    {
        if (_source != null && _source.isPlaying) _source.Stop();
    }
}
