using UnityEngine;

public class AutoWaveJiggle : MonoBehaviour
{
    [SerializeField] private Transform[] _bones;
    [SerializeField] private float _waveSpeed = 4f;
    [SerializeField] private float _waveAmplitude = 15f;
    [SerializeField] private float _phaseOffset = 0.6f;
    [SerializeField] private Vector3 _waveAxis = Vector3.right;

    private Quaternion[] _restRotations;
    private float _seed;

    private void Awake()
    {
        _seed = Random.Range(0f, 100f);
        _restRotations = new Quaternion[_bones.Length];
        for (int i = 0; i < _bones.Length; i++)
        {
            _restRotations[i] = _bones[i].localRotation;
        }
    }

    private void Update()
    {
        for (int i = 0; i < _bones.Length; i++)
        {
            float angle = Mathf.Sin(Time.time * _waveSpeed + _seed - i * _phaseOffset) * _waveAmplitude;
            _bones[i].localRotation = _restRotations[i] * Quaternion.AngleAxis(angle, _waveAxis);
        }
    }
}
