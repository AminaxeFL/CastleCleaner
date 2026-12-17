using UnityEngine;

public class JiggleBonesFromCamera : MonoBehaviour
{
    [SerializeField] private SkinnedMeshRenderer _skinnedMeshRenderer;
    [SerializeField] private Transform _cameraTransform;
    [SerializeField] private float _stiffness = 120f;
    [SerializeField] private float _damping = 10f;
    [SerializeField] private float _cameraInfluence = 1.5f;
    [SerializeField] private float _maxAngle = 85f;
    [SerializeField] private float _fastRotationThreshold = 180f;
    [SerializeField] private float _dirtFadeSpeed = 0.5f;
    [SerializeField] private float _tailWaveSpeed = 12f;
    [SerializeField] private float _tailWaveAmplitude = 25f;
    [SerializeField] private float _cameraShakeStrength = 0.08f;
    [SerializeField] private float _rotationShakeStrength = 12f;
    [SerializeField] private LayerMask _collisionMask = ~0;

    private Transform[] _bones;
    private CapsuleCollider[] _boneColliders;
    private Quaternion[] _restLocalRotations;
    private Vector3[] _angularOffsets;
    private Vector3[] _angularVelocities;
    private Quaternion _lastCameraRotation;
    private bool _isTouchingObject;
    private Vector3 _cameraShakeOffset;
    private Vector3 _cameraShakeVelocity;
    private Quaternion _lastShakeRotation = Quaternion.identity;

    public bool IsTouchingObject => _isTouchingObject;

    private void Awake()
    {
        _bones = _skinnedMeshRenderer.bones;
        int count = _bones.Length;
        _boneColliders = new CapsuleCollider[count];
        _restLocalRotations = new Quaternion[count];
        _angularOffsets = new Vector3[count];
        _angularVelocities = new Vector3[count];

        for (int i = 0; i < count; i++)
        {
            _restLocalRotations[i] = _bones[i].localRotation;
            _boneColliders[i] = _bones[i].GetComponent<CapsuleCollider>();
        }

        Collider cameraCollider = _cameraTransform.GetComponent<Collider>();
        for (int i = 0; i < count; i++)
        {
            Physics.IgnoreCollision(_boneColliders[i], cameraCollider);
            for (int j = i + 1; j < count; j++)
            {
                Physics.IgnoreCollision(_boneColliders[i], _boneColliders[j]);
            }
        }

        _lastCameraRotation = transform.rotation;
    }

    private void LateUpdate()
    {
        float deltaTime = Time.deltaTime;
        Quaternion currentCameraRotation = transform.rotation;
        Quaternion cameraDelta = currentCameraRotation * Quaternion.Inverse(_lastCameraRotation);
        _lastCameraRotation = currentCameraRotation;

        cameraDelta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f)
        {
            angle -= 360f;
        }

        Vector3 cameraImpulse = axis * (angle * _cameraInfluence);

        float angularSpeed = Mathf.Abs(angle) / deltaTime;
        if (angularSpeed > _fastRotationThreshold)
        {
            Transform overlay = _skinnedMeshRenderer.transform.Find("DirtOverlay");
            if (overlay != null)
            {
                Material[] mats = overlay.GetComponent<Renderer>().materials;
                for (int m = 0; m < mats.Length; m++)
                {
                    float currentOpacity = mats[m].GetFloat("_Opacity");
                    mats[m].SetFloat("_Opacity", Mathf.Max(0f, currentOpacity - _dirtFadeSpeed * deltaTime));
                }
            }
        }

        bool canLmb = _isTouchingObject;
        _isTouchingObject = false;

        if (canLmb && Input.GetMouseButton(0))
        {
            Vector3 whipDir = (_cameraTransform.up + _cameraTransform.right * Mathf.Sin(Time.time * _tailWaveSpeed)).normalized;
            _cameraShakeVelocity += whipDir * (_cameraShakeStrength * deltaTime * 60f);
        }

        _cameraTransform.position -= _cameraShakeOffset;
        _cameraTransform.localRotation *= Quaternion.Inverse(_lastShakeRotation);
        Vector3 shakeSpring = -_stiffness * _cameraShakeOffset - _damping * _cameraShakeVelocity;
        _cameraShakeVelocity += shakeSpring * deltaTime;
        _cameraShakeOffset += _cameraShakeVelocity * deltaTime;
        _cameraTransform.position += _cameraShakeOffset;
        _lastShakeRotation = Quaternion.Euler(_cameraShakeOffset.y * _rotationShakeStrength, -_cameraShakeOffset.x * _rotationShakeStrength, 0f);
        _cameraTransform.localRotation *= _lastShakeRotation;

        for (int i = 0; i < _bones.Length; i++)
        {
            Vector3 localImpulse = _bones[i].InverseTransformDirection(cameraImpulse);
            _angularVelocities[i] -= localImpulse;

            float currentStiffness = canLmb && Input.GetMouseButton(0) ? _stiffness * 30f : _stiffness;
            if (canLmb && Input.GetMouseButtonDown(0))
            {
                float chainFactor = (float)(i + 1) / _bones.Length;
                float whip = _tailWaveAmplitude * _tailWaveSpeed * chainFactor;
                _angularVelocities[i].x -= whip;
                _angularVelocities[i].y += Mathf.Sin(i * 1.1f) * whip * 0.35f;
            }

            Vector3 springForce = -currentStiffness * _angularOffsets[i] - _damping * _angularVelocities[i];
            _angularVelocities[i] += springForce * deltaTime;
            _angularOffsets[i] += _angularVelocities[i] * deltaTime;
            _angularOffsets[i] = Vector3.ClampMagnitude(_angularOffsets[i], _maxAngle);

            _bones[i].localRotation = _restLocalRotations[i] * Quaternion.Euler(_angularOffsets[i]);

            ResolveBoneCollision(i);
        }
    }

    private void ResolveBoneCollision(int index)
    {
        Transform bone = _bones[index];
        CapsuleCollider boneCollider = _boneColliders[index];
        Collider[] hits = Physics.OverlapSphere(boneCollider.bounds.center, boneCollider.bounds.extents.magnitude, _collisionMask, QueryTriggerInteraction.Ignore);

        for (int j = 0; j < hits.Length; j++)
        {
            Collider other = hits[j];
            if (other.transform == _cameraTransform || System.Array.IndexOf(_boneColliders, other) >= 0)
            {
                continue;
            }

            if (Physics.ComputePenetration(
                boneCollider, bone.position, bone.rotation,
                other, other.transform.position, other.transform.rotation,
                out Vector3 direction, out float distance))
            {
                _isTouchingObject = true;
                Vector3 localPush = bone.InverseTransformDirection(direction * distance);
                Vector3 boneAxis = index < _bones.Length - 1 ? _bones[index + 1].localPosition.normalized : Vector3.up;
                Vector3 bendAxis = Vector3.Cross(boneAxis, localPush);
                for (int b = 0; b <= index; b++)
                {
                    float chainWeight = (float)(b + 1) / (index + 1);
                    _angularOffsets[b] += bendAxis * (60f * chainWeight);
                    _angularOffsets[b] = Vector3.ClampMagnitude(_angularOffsets[b], _maxAngle);
                    _angularVelocities[b] += bendAxis * (_stiffness * chainWeight);
                    _bones[b].localRotation = _restLocalRotations[b] * Quaternion.Euler(_angularOffsets[b]);
                }
            }
        }
    }
}
