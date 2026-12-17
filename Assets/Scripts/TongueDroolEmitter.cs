using UnityEngine;

public class TongueDroolEmitter : MonoBehaviour
{
    [SerializeField] private SkinnedMeshRenderer _skinnedMeshRenderer;
    [SerializeField] private JiggleBonesFromCamera _jiggleBones;
    [SerializeField] private ParticleSystem _droolParticles;
    [SerializeField] private int _burstCount = 12;
    [SerializeField] private float _emitInterval = 0.18f;

    private Transform _lastBone;
    private float _nextEmitTime;

    private void Awake()
    {
        Transform[] bones = _skinnedMeshRenderer.bones;
        _lastBone = bones[bones.Length - 1];
    }

    private void LateUpdate()
    {
        _droolParticles.transform.position = _lastBone.position;
        _droolParticles.transform.rotation = _lastBone.rotation;

        if (Input.GetMouseButtonDown(0))
        {
            _nextEmitTime = Time.time;
        }

        if (_jiggleBones.IsTouchingObject && Input.GetMouseButton(0) && Time.time >= _nextEmitTime)
        {
            _droolParticles.Emit(_burstCount);
            _nextEmitTime = Time.time + _emitInterval;
        }
    }
}
