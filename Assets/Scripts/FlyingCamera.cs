using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FlyingCamera : MonoBehaviour
{
    [SerializeField] private float _moveSpeed = 10f;
    [SerializeField] private float _minMoveSpeed = 1f;
    [SerializeField] private float _maxMoveSpeed = 50f;
    [SerializeField] private float _speedScrollStep = 2f;
    [SerializeField] private float _moveSmoothTime = 0.1f;
    [SerializeField] private float _mouseSensitivity = 2f;
    [SerializeField] private float _rotationSmoothTime = 0.05f;
    [SerializeField] private float _maxRadiusFromOrigin = 25f;
    [SerializeField] private float _boundaryForce = 15f;

    private CharacterController _controller;
    private Vector3 _currentVelocity;
    private Vector3 _velocityRef;
    private float _yaw;
    private float _pitch;
    private float _currentYaw;
    private float _currentPitch;
    private float _yawVelocity;
    private float _pitchVelocity;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        Vector3 angles = transform.eulerAngles;
        _yaw = angles.y;
        _pitch = angles.x;
        _currentYaw = _yaw;
        _currentPitch = _pitch;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleSpeedScroll();
        if (!Input.GetMouseButton(1))
        {
            HandleRotation();
        }
        HandleMovement();
    }

    private void HandleSpeedScroll()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (scroll != 0f)
        {
            _moveSpeed = Mathf.Clamp(_moveSpeed + scroll * _speedScrollStep, _minMoveSpeed, _maxMoveSpeed);
        }
    }

    private void HandleRotation()
    {
        _yaw += Input.GetAxis("Mouse X") * _mouseSensitivity;
        _pitch -= Input.GetAxis("Mouse Y") * _mouseSensitivity;
        _pitch = Mathf.Clamp(_pitch, -89f, 89f);

        _currentYaw = Mathf.SmoothDampAngle(_currentYaw, _yaw, ref _yawVelocity, _rotationSmoothTime);
        _currentPitch = Mathf.SmoothDampAngle(_currentPitch, _pitch, ref _pitchVelocity, _rotationSmoothTime);

        transform.rotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
    }

    private void HandleMovement()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        float upDown = 0f;
        if (Input.GetKey(KeyCode.Space))
        {
            upDown += 1f;
        }
        if (Input.GetKey(KeyCode.LeftShift))
        {
            upDown -= 1f;
        }

        Vector3 targetDirection = (transform.forward * vertical + transform.right * horizontal + Vector3.up * upDown).normalized;
        Vector3 targetVelocity = targetDirection * _moveSpeed;

        _currentVelocity = Vector3.SmoothDamp(_currentVelocity, targetVelocity, ref _velocityRef, _moveSmoothTime);
        float distFromOrigin = transform.position.magnitude;
        if (distFromOrigin > _maxRadiusFromOrigin)
        {
            Vector3 inwardDir = -transform.position / distFromOrigin;
            float excess = distFromOrigin - _maxRadiusFromOrigin;
            _currentVelocity += inwardDir * (excess * _boundaryForce * Time.deltaTime);
        }

        _controller.Move(_currentVelocity * Time.deltaTime);
    }
}
