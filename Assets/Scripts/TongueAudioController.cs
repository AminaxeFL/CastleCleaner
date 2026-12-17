using UnityEngine;

public class TongueAudioController : MonoBehaviour
{
    [SerializeField] private JiggleBonesFromCamera _jiggleBones;
    [SerializeField] private AudioClip[] _lickClipsLayer1;
    [SerializeField] private AudioClip[] _lickClipsLayer2;
    [SerializeField] private AudioClip _lmbLoopClip;

    private AudioSource _lickSource1;
    private AudioSource _lickSource2;
    private AudioSource _lmbLoopSource;

    private Quaternion _lastRotation;
    private float _targetPitch1 = 1f;
    private float _targetPitch2 = 1f;
    private float _lickDelayTimer;
    private bool _wasLicking;

    private void Awake()
    {
        _lastRotation = transform.rotation;
        _lickSource1 = CreateLoopSource("LickLayer1");
        _lickSource2 = CreateLoopSource("LickLayer2");
        _lmbLoopSource = CreateLoopSource("LmbLoop");
        _lmbLoopSource.clip = _lmbLoopClip;
    }

    private AudioSource CreateLoopSource(string sourceName)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(transform, false);
        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.volume = 0f;
        source.spatialBlend = 0f;
        return source;
    }

    private void Update()
    {
        float angularSpeed = Quaternion.Angle(transform.rotation, _lastRotation) / Mathf.Max(Time.deltaTime, 0.0001f);
        _lastRotation = transform.rotation;
        float speedFactor = Mathf.Clamp01(angularSpeed / 180f);

        if (_lickDelayTimer > 0f)
        {
            _lickDelayTimer -= Time.deltaTime;
        }

        bool isLicking = (_jiggleBones.IsTouchingObject || Input.GetMouseButton(1)) && speedFactor > 0.05f;
        bool isLmbHeld = Input.GetMouseButton(0);

        UpdateLickLayers(isLicking, speedFactor);
        UpdateLmbLoop(isLmbHeld);
    }

    private void UpdateLickLayers(bool isLicking, float speedFactor)
    {
        if (isLicking && !_wasLicking && _lickDelayTimer <= 0f)
        {
            _lickSource1.clip = _lickClipsLayer1[Random.Range(0, _lickClipsLayer1.Length)];
            _lickSource2.clip = _lickClipsLayer2[Random.Range(0, _lickClipsLayer2.Length)];
            _targetPitch1 = Random.Range(0.9f, 1.15f);
            _targetPitch2 = Random.Range(0.9f, 1.15f);
            _lickDelayTimer = 1f;
        }
        _wasLicking = isLicking;

        UpdateFadedSource(_lickSource1, isLicking ? 0.7f * speedFactor : 0f, isLicking ? 8f : 5f);
        UpdateFadedSource(_lickSource2, isLicking ? 0.6f * speedFactor : 0f, isLicking ? 8f : 5f);

        float pitchBoost = speedFactor * 0.35f;
        _lickSource1.pitch = Mathf.MoveTowards(_lickSource1.pitch, _targetPitch1 + pitchBoost, 4f * Time.deltaTime);
        _lickSource2.pitch = Mathf.MoveTowards(_lickSource2.pitch, _targetPitch2 + pitchBoost, 4f * Time.deltaTime);
    }

    private void UpdateLmbLoop(bool isLmbHeld)
    {
        UpdateFadedSource(_lmbLoopSource, isLmbHeld ? 0.8f : 0f, isLmbHeld ? 10f : 6f);
    }

    private void UpdateFadedSource(AudioSource source, float targetVolume, float fadeSpeed)
    {
        if (targetVolume > 0f && !source.isPlaying)
        {
            source.Play();
        }

        source.volume = Mathf.MoveTowards(source.volume, targetVolume, fadeSpeed * Time.deltaTime);

        if (targetVolume <= 0f && source.volume <= 0.001f && source.isPlaying)
        {
            source.Stop();
        }
    }
}
