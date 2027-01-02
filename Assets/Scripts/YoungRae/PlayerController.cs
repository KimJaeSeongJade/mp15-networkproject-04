using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveActionRef;
    [SerializeField] private float _moveSpeed;
    
    [SerializeField] private InputActionReference _lookActionRef;
    [SerializeField] private Camera _playerCamera;
    [SerializeField] private AudioListener _audioListener;
    [SerializeField] private Transform _cameraTransform;
    [SerializeField] private float _maxLookUpAngle = 70f;
    [SerializeField] private float _maxLookDownAngle = 80f;
    [SerializeField] private float _lookSensitivity = 0.1f; 

    private Vector3 _moveInput;
    private Rigidbody _rb;
    private float _pitch;
    private float _angle;

    // --- 이벤트 함수 ---
    private void Awake() => CacheComponents();

    public override void OnNetworkSpawn()
    {
        if(!IsOwner) return;
        // 카메라/AudioListener가 플레이어 수만큼 켜지지 않도록 Owner만 활성화
        _playerCamera.enabled = true;
        _audioListener.enabled = true;
        _angle = transform.eulerAngles.y;
        ActivateInputActions();
        BindInputEvents();
        LockCursor();
    }

    private void Update()
    {
        Look();
    }

    // 벽 충돌 떨림 현상으로 FixedUpdate로 처리
    private void FixedUpdate()
    {
        Move();
    }

    private void LateUpdate()
    {
        SetCameraRotation();
    }

    public override void OnNetworkDespawn()
    {
        if(!IsOwner) return;
        UnbindInputEvents();
        DeactivateInputActions();
        UnlockCursor();
    }
    // ---------------------

    private void BindInputEvents()
    {
        _moveActionRef.action.performed += HandleMovePerformed;
        _moveActionRef.action.canceled += HandleMoveCanceled;
    }

    private void UnbindInputEvents()
    {
        _moveActionRef.action.performed -= HandleMovePerformed;
        _moveActionRef.action.canceled -= HandleMoveCanceled;
    }

    private void HandleMovePerformed(InputAction.CallbackContext ctx)
    {
        _moveInput = _moveActionRef.action.ReadValue<Vector3>();
    }

    private void HandleMoveCanceled(InputAction.CallbackContext ctx)
    {
        _moveInput = Vector3.zero;
    }

    private void ActivateInputActions()
    {
        _moveActionRef.action.Enable();
        _lookActionRef.action.Enable();
    }

    private void DeactivateInputActions()
    {
        _moveActionRef.action.Disable();
        _lookActionRef.action.Disable();
    }

    private void Look()
    {
        if (!IsOwner) return;
        Vector2 lookDelta = _lookActionRef.action.ReadValue<Vector2>() * _lookSensitivity;
        _angle += lookDelta.x;
        // 각도 제한
        _pitch = Mathf.Clamp(_pitch - lookDelta.y, -_maxLookUpAngle, _maxLookDownAngle);
    }

    private void Move()
    {
        if (!IsOwner) return;
        Quaternion bodyRotation = Quaternion.Euler(0f, _angle, 0f);
        Vector3 direction = new Vector3(_moveInput.x, 0, _moveInput.z).normalized;
        
        Vector3 velocity = bodyRotation * direction * _moveSpeed;
        velocity.y = _rb.linearVelocity.y;

        _rb.linearVelocity = velocity;
        _rb.MoveRotation(bodyRotation);
    }

    private void SetCameraRotation()
    {
        if (!IsOwner) return;
        _cameraTransform.rotation = Quaternion.Euler(_pitch, _angle, 0f);
    }

    private void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
    }
    
    private void CacheComponents()
    {
        _rb = GetComponent<Rigidbody>();
    }
}
