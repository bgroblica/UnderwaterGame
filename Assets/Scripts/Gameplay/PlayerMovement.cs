using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode.Components;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : NetworkBehaviour
{
    [Header("Speed")]
    [SerializeField] private float swimSpeed = 5f;
    [SerializeField] private float swimFastSpeed = 8f;
    [SerializeField] private float swimPenalty = 2f;
    [SerializeField] private float rotationSpeed = 3f;
    [SerializeField] private float gravity = 0.2f;


    [Header("References")]
    [SerializeField] private InputActionReference moveActionReference;
    [SerializeField] private InputActionReference sprintActionReference;
    [SerializeField] private Camera cameraPlayer;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private CircleCollider2D bodyCollider;

    private static readonly int SwimSpeedHash = Animator.StringToHash("SwimSpeed");
    private static readonly int DrowningHash = Animator.StringToHash("Drowning");

    [Header("Knockback")]
    [SerializeField, Min(0f)] private float knockbackStrength = 6f;

    [SerializeField, Min(0.1f)] private float knockbackDeceleration = 24f;

    private Vector2 knockbackVelocity;

    private CameraShake cameraShake;

    private NetworkVariable<Vector3> initialSpawnPosition = new NetworkVariable<Vector3>(new Vector3(float.MinValue, 0, 0), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private NetworkVariable<bool> hasAppliedSpawn = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private NetworkVariable<bool> canMove = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private NetworkVariable<float> swimAnimationSpeed = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    private HashSet<Collider2D> activeKelp = new HashSet<Collider2D>();

    private float kelpMultiplier = 1f;

    private PlayerStamina stamina;
    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Vector2 keyboardInput;

    private bool keyboardSprinting;
    private float currentSpeed;
    private bool isDragging = false;

    private NetworkTransform networkTransform;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravity;
        currentSpeed = swimSpeed;

        networkTransform = GetComponent<NetworkTransform>();

        stamina = GetComponent<PlayerStamina>();

        if (stamina == null)
        {
            Debug.LogError("PlayerStamina component missing!");
        }

        if (cameraPlayer != null)
        {
            cameraShake = cameraPlayer.GetComponent<CameraShake>();
        }
    }

    public override void OnNetworkSpawn()
    {
        initialSpawnPosition.OnValueChanged += OnSpawnPositionChanged;
        canMove.OnValueChanged += OnCanMoveChanged;

        if (cameraPlayer != null)
            cameraPlayer.gameObject.SetActive(IsOwner);

        if (IsOwner)
        {
            moveActionReference.action.Enable();
            sprintActionReference.action.Enable();

            if (initialSpawnPosition.Value.x != float.MinValue)
            {
                ApplySpawnPosition(initialSpawnPosition.Value);
            }
        }

        swimAnimationSpeed.OnValueChanged += OnSwimAnimationSpeedChanged;

        ApplySwimAnimationSpeed(swimAnimationSpeed.Value);
    }

    public override void OnNetworkDespawn()
    {
        initialSpawnPosition.OnValueChanged -= OnSpawnPositionChanged;
        canMove.OnValueChanged -= OnCanMoveChanged;

        if (IsOwner)
        {
            moveActionReference.action.Disable();
            sprintActionReference.action.Disable();
        }

        swimAnimationSpeed.OnValueChanged -= OnSwimAnimationSpeedChanged;

    }

    private void FixedUpdate()
    {
        if (!IsSpawned || !IsOwner)
            return;

        if (!canMove.Value)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;

            knockbackVelocity = Vector2.zero;

            UpdateSwimSpeedAnimation();

            return;
        }

        ReadMovementInput();

        rb.gravityScale = gravity;

        Vector2 swimmingVelocity = moveInput * currentSpeed;

        if (knockbackVelocity.sqrMagnitude > 0.01f)
        {
            swimmingVelocity *= 0.25f;
        }

        Vector2 finalVelocity = swimmingVelocity + knockbackVelocity;

        rb.MovePosition(rb.position + finalVelocity * Time.fixedDeltaTime);

        knockbackVelocity = Vector2.MoveTowards(knockbackVelocity, Vector2.zero, knockbackDeceleration * Time.fixedDeltaTime);

        UpdateSwimSpeedAnimation();

        Rotate();
    }

    private void LateUpdate()
    {
        if (!IsSpawned || spriteRenderer == null)
            return;

        spriteRenderer.flipY = transform.right.x < 0f;
    }

    private void OnEnable()
    {
        moveActionReference.action.performed += OnMovePerformed;
        moveActionReference.action.canceled += OnMoveCancelled;

        sprintActionReference.action.started += Sprint;
        sprintActionReference.action.canceled += SprintStop;
    }

    private void OnDisable()
    {
        moveActionReference.action.performed -= OnMovePerformed;
        moveActionReference.action.canceled -= OnMoveCancelled;

        sprintActionReference.action.started -= Sprint;
        sprintActionReference.action.canceled -= SprintStop;
    }

    public void AssignSpawnPosition(Vector3 position)
    {
        if (!IsServer)
            return;

        initialSpawnPosition.Value = position;

        Debug.Log($"Assigned spawn position for player {OwnerClientId}: {position}");
    }

    private void OnSpawnPositionChanged(Vector3 previous, Vector3 current)
    {

        if (!IsOwner) return;

        ApplySpawnPosition(current);
    }

    private void ApplySpawnPosition(Vector3 position)
    {
        if (!IsOwner)
            return;

        rb.position = position;
        networkTransform.Teleport(position, transform.rotation, transform.localScale);

        moveInput = Vector2.zero;
        keyboardInput = Vector2.zero;
        keyboardSprinting = false;

        isDragging = false;
        currentSpeed = swimSpeed;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        knockbackVelocity = Vector2.zero;

        activeKelp.Clear();
        kelpMultiplier = 1f;

        if (IsServer)
        {
            hasAppliedSpawn.Value = true;
        }
        else
        {
            ConfirmSpawnServerRpc();
        }
    }

    [ServerRpc]
    private void ConfirmSpawnServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong senderId = rpcParams.Receive.SenderClientId;

        if (senderId != OwnerClientId)
            return;

        hasAppliedSpawn.Value = true;
    }

    public bool HasAppliedSpawn()
    {

        return hasAppliedSpawn.Value;
    }

    public bool IsAtSpawnPosition()
    {
        if (initialSpawnPosition.Value.x == float.MinValue)
            return false;

        return Vector3.Distance(transform.position, initialSpawnPosition.Value) < 0.05f;
    }

    private void OnCanMoveChanged(bool previous, bool current)
    {
        Debug.Log($"Client {OwnerClientId}: canMove changed to {current}. " +$"IsOwner: {IsOwner}, IsServer: {IsServer}");
    }


    // MOVEMENT /////////////

    private void OnMovePerformed(InputAction.CallbackContext ctx)
    {
        if (!IsOwner)
            return;

        keyboardInput = ctx.ReadValue<Vector2>();
    }

    private void OnMoveCancelled(InputAction.CallbackContext ctx)
    {
        if (!IsOwner)
            return;

        keyboardInput = Vector2.zero;
    }

    private void Sprint(InputAction.CallbackContext ctx)
    {
        if (!IsOwner)
            return;

        keyboardSprinting = true;
    }

    private void SprintStop(InputAction.CallbackContext ctx)
    {
        if (!IsOwner)
            return;

        keyboardSprinting = false;
    }

    private void Rotate()
    {
        if (moveInput != Vector2.zero)
        {
            float targetAngle = Mathf.Atan2(moveInput.y,moveInput.x) * Mathf.Rad2Deg;
             
            float newAngle = Mathf.LerpAngle(rb.rotation,targetAngle,rotationSpeed * Time.fixedDeltaTime);    
        rb.MoveRotation(newAngle);
        }
    }

    public void DraggedObject(bool check)
    {
        if (!IsOwner)
            return;

        isDragging = check;
    }
    public void EnableMovement()
    {
        if (!IsServer)
            return;

        canMove.Value = true;
    }

    public void DisableMovement()
    {
        if (!IsServer || !IsSpawned)
            return;

        canMove.Value = false;
    }

    public void ApplyFishHit(Vector2 attackerPosition)
    {
        if (!IsServer || !IsSpawned)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return;

        Vector2 direction = (Vector2)transform.position - attackerPosition;

        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = -(Vector2)transform.right;
        }

        direction.Normalize();

        ReceiveFishHitRpc(direction);
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    private void ReceiveFishHitRpc(Vector2 direction)
    {
        if (!IsSpawned || !IsOwner)
            return;

        knockbackVelocity = direction * knockbackStrength;

        if (cameraShake != null)
        {
            cameraShake.Shake();
        }
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsSpawned || !IsOwner)
            return;

        if (collision.GetComponent<Kelp>() == null)
            return;

        activeKelp.Add(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!IsSpawned || !IsOwner)
            return;

        if (collision.GetComponent<Kelp>() == null)
            return;

        activeKelp.Add(collision);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!IsSpawned || !IsOwner)
            return;

        activeKelp.Remove(collision);
    }

    private void UpdateKelpMultiplier()
    {
        kelpMultiplier = 1f;

        activeKelp.RemoveWhere(collider => collider == null || !collider.isActiveAndEnabled);

        foreach (Collider2D collider in activeKelp)
        {
            Kelp kelp = collider.GetComponent<Kelp>();

            if (kelp == null || !kelp.isActiveAndEnabled || kelp.IsCut)
                continue;

            if (bodyCollider == null || !bodyCollider.Distance(collider).isOverlapped)
                continue;

            kelpMultiplier = Mathf.Min(kelpMultiplier, kelp.SpeedMultiplier);
        }
    }

    private void ReadMovementInput()
    {
        Vector2 mobileInput = Vector2.zero;
        bool mobileSprinting = false;

        if (MobileControls.Instance != null)
        {
            mobileInput = MobileControls.Instance.MoveDirection;
            mobileSprinting = MobileControls.Instance.IsSprinting;
        }

        if (mobileInput.sqrMagnitude > 0.01f)
            moveInput = mobileInput;
        else
            moveInput = keyboardInput;

        moveInput = Vector2.ClampMagnitude(moveInput, 1f);

        bool hasMovement = moveInput.sqrMagnitude > 0.01f;

        bool wantsToSprint = (keyboardSprinting || mobileSprinting) && hasMovement && !isDragging;

        bool isSprinting = stamina != null && stamina.ProcessSprint(wantsToSprint, Time.fixedDeltaTime);

        if (isDragging)
        {
            currentSpeed = swimPenalty;
        }
        else if (isSprinting)
        {
            currentSpeed = swimFastSpeed;
        }
        else
        {
            currentSpeed = swimSpeed;
        }

        UpdateKelpMultiplier();

        currentSpeed *= kelpMultiplier;
    }

    private void UpdateSwimSpeedAnimation()
    {
        if (!IsSpawned || !IsOwner)
            return;

        float animationSpeed = 0f;

        if (canMove.Value && moveInput.sqrMagnitude > 0.01f)
        {
            animationSpeed = (currentSpeed / Mathf.Max(swimSpeed, 0.01f)) * moveInput.magnitude;
        }

        animationSpeed = Mathf.Round(animationSpeed * 20f) / 20f;

        if (!Mathf.Approximately(swimAnimationSpeed.Value, animationSpeed))
        {
            swimAnimationSpeed.Value = animationSpeed;
        }
    }

    private void OnSwimAnimationSpeedChanged(float previous, float current)
    {
        ApplySwimAnimationSpeed(current);
    }

    private void ApplySwimAnimationSpeed(float animationSpeed)
    {
        if (animator == null)
            return;

        animator.SetFloat(SwimSpeedHash, animationSpeed);
    }

    public void SetDrowning(bool drowning)
    {
        if (animator == null)
            return;

        animator.SetBool(DrowningHash, drowning);
    }

}
