using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveActionRef;
    [SerializeField] private float _moveSpeed;
    
    [SerializeField] private InputActionReference _lookActionRef;
    [SerializeField] private GameObject _mainCam;
    [SerializeField] private Transform _camTransform;
    [SerializeField] private float _minPitch = 70f;
    [SerializeField] private float _maxPitch = 80f;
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
        _angle = transform.eulerAngles.y;
        ActivateInputActions();
        BindInputEvents();
        LockCursor();
    }

    private void Update()
    {
        // 회전된 방향으로 이동하도록 Move보다 먼저 호출
        Look();
        Move();
    }

    private void LateUpdate()
    {
        SetCameraPosition();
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
        _pitch = Mathf.Clamp(_pitch - lookDelta.y, -_minPitch, _maxPitch);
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

    private void SetCameraPosition()
    {
        if (!IsOwner) return;
        _camTransform.rotation = Quaternion.Euler(_pitch, _angle, 0f);
        _mainCam.transform.SetPositionAndRotation(_camTransform.position, _camTransform.rotation);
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
