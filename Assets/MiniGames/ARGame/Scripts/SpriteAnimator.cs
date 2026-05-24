using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Generic sprite frame animator — works with SpriteRenderer or UI Image on the same GameObject.
public class SpriteAnimator : MonoBehaviour
{
    [SerializeField] float fps = 21f;

    SpriteRenderer _sr;
    Image _img;
    Coroutine _routine;

    public float Fps { get => fps; set => fps = value; }

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _img = GetComponent<Image>();
    }

    public void PlayOnce(Sprite[] frames, Action onDone = null) => Restart(frames, false, onDone);
    public void PlayLoop(Sprite[] frames) => Restart(frames, true, null);

    public void Stop()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }
    }

    public void SetStatic(Sprite sprite)
    {
        Stop();
        Apply(sprite);
    }

    void Restart(Sprite[] frames, bool loop, Action onDone)
    {
        Stop();
        if (frames == null || frames.Length == 0) return;
        _routine = StartCoroutine(Animate(frames, loop, onDone));
    }

    IEnumerator Animate(Sprite[] frames, bool loop, Action onDone)
    {
        // Drive the animation off accumulated Time.deltaTime instead of WaitForSeconds.
        // Allocating a new WaitForSeconds every frame causes steady GC pressure that shows
        // up as a brief stutter ("pause") whenever the GC kicks in — typically right at the
        // loop boundary because that's where the allocation rate has been highest.
        // Using deltaTime accumulation produces a seamless loop with zero per-frame allocs.
        float frameDelay = (fps > 0) ? (1f / fps) : 0.05f;
        int idx = 0;
        float timer = 0f;

        // Skip to the first non-null sprite so we never apply null on the leading edge —
        // doing so would set Image.sprite to null and briefly show the white panel
        // background until the next valid frame.
        while (idx < frames.Length && frames[idx] == null) idx++;
        if (idx >= frames.Length) yield break;
        Apply(frames[idx]);

        while (true)
        {
            yield return null;
            timer += Time.deltaTime;
            while (timer >= frameDelay)
            {
                timer -= frameDelay;
                idx++;
                if (idx >= frames.Length)
                {
                    if (!loop) { onDone?.Invoke(); yield break; }
                    idx = 0; // restart loop IMMEDIATELY — no extra wait
                }
                Sprite f = frames[idx];
                if (f != null) Apply(f);
            }
        }
    }

    void Apply(Sprite s)
    {
        if (_sr != null) _sr.sprite = s;
        if (_img != null) _img.sprite = s;
    }
}
