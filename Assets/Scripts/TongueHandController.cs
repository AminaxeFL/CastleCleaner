using UnityEngine;

public class TongueHandController : MonoBehaviour
{
    [SerializeField] private float _mouseSensitivity = 2f;
    [SerializeField] private float _rotationSmoothTime = 0.05f;
    [SerializeField] private float _maxYaw = 60f;
    [SerializeField] private float _maxPitch = 60f;
    [SerializeField] private bool _returnToRestOnRelease = true;
    [SerializeField] private float _returnSmoothTime = 0.15f;

    private Quaternion _restLocalRotation;
    private float _targetYaw;
    private float _targetPitch;
    private float _currentYaw;
    private float _currentPitch;
    private float _yawVelocity;
    private float _pitchVelocity;

    private void Awake()
    {
        _restLocalRotation = transform.localRotation;
    }

    private void Update()
    {
        bool isRmbHeld = Input.GetMouseButton(1);
        if (isRmbHeld)
        {
            _targetYaw = Mathf.Clamp(_targetYaw + Input.GetAxis("Mouse X") * _mouseSensitivity, -_maxYaw, _maxYaw);
            _targetPitch = Mathf.Clamp(_targetPitch - Input.GetAxis("Mouse Y") * _mouseSensitivity, -_maxPitch, _maxPitch);
        }
        else if (_returnToRestOnRelease)
        {
            _targetYaw = 0f;
            _targetPitch = 0f;
        }

        float smoothTime = isRmbHeld ? _rotationSmoothTime : _returnSmoothTime;
        _currentYaw = Mathf.SmoothDampAngle(_currentYaw, _targetYaw, ref _yawVelocity, smoothTime);
        _currentPitch = Mathf.SmoothDampAngle(_currentPitch, _targetPitch, ref _pitchVelocity, smoothTime);

        transform.localRotation = _restLocalRotation * Quaternion.Euler(_currentPitch, _currentYaw, 0f);
    }
}
