using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Character Controller - Handles player input, movement, animation, and character state
/// </summary>
public class CharacterController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 10f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private CharacterController characterRigidbody;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private bool useRootMotion = false;

    [Header("States")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float groundDrag = 5f;
    [SerializeField] private LayerMask groundLayer;

    private Vector3 moveDirection = Vector3.zero;
    private Vector3 currentVelocity = Vector3.zero;
    private bool isGrounded = false;
    private bool isMoving = false;
    private bool isSprinting = false;
    private bool isAiming = false;
    private bool canMove = true;
    private float currentSpeed = 0f;
    private Rigidbody rb;
    private PlayerManager playerManager;

    // Animation parameters
    private int hashMovement = Animator.StringToHash("Movement");
    private int hashSprinting = Animator.StringToHash("IsSprinting");
    private int hashAiming = Animator.StringToHash("IsAiming");
    private int hashJumping = Animator.StringToHash("IsJumping");

    // Events
    public delegate void CharacterStateChangedHandler(string stateName);
    public event CharacterStateChangedHandler OnCharacterStateChanged;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        playerManager = PlayerManager.Instance;
        animator = GetComponentInChildren<Animator>();

        if (rb != null)
        {
            rb.freezeRotation = true;
        }
    }

    private void Update()
    {
        if (!canMove) return;

        HandleInput();
        CheckGrounded();
        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        if (!canMove) return;
        ApplyMovement();
    }

    private void HandleInput()
    {
        // Movement input
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        // Calculate move direction
        moveDirection = (transform.forward * vertical + transform.right * horizontal).normalized;
        isMoving = moveDirection.magnitude > 0.1f;

        // Sprint input (Shift)
        isSprinting = Input.GetKey(KeyCode.LeftShift) && isMoving;
        currentSpeed = isSprinting ? sprintSpeed : walkSpeed;

        // Aim input (Right mouse button)
        isAiming = Input.GetMouseButton(1);

        // Jump input (Space)
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            Jump();
        }

        // Rotation based on mouse
        RotateCharacter();
    }

    private void RotateCharacter()
    {
        // If aiming, rotate towards mouse
        if (isAiming)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            Plane groundPlane = new Plane(Vector3.up, transform.position);

            if (groundPlane.Raycast(ray, out float distance))
            {
                Vector3 targetPoint = ray.origin + ray.direction * distance;
                Vector3 directionToTarget = (targetPoint - transform.position).normalized;
                Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }
        else
        {
            // If moving, rotate in direction of movement
            if (isMoving)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }
    }

    private void ApplyMovement()
    {
        if (rb == null) return;

        // Apply movement
        Vector3 newVelocity = moveDirection * currentSpeed;
        newVelocity.y = rb.velocity.y; // Preserve vertical velocity
        rb.velocity = newVelocity;

        // Apply drag
        if (isMoving)
        {
            rb.drag = groundDrag * 0.5f;
        }
        else
        {
            rb.drag = groundDrag;
        }
    }

    private void CheckGrounded()
    {
        RaycastHit hit;
        isGrounded = Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out hit, 0.2f, groundLayer);
    }

    private void Jump()
    {
        if (rb == null) return;
        rb.velocity = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        animator.SetBool(hashJumping, true);
    }

    private void UpdateAnimation()
    {
        if (animator == null) return;

        // Update movement animation
        float movementBlend = isMoving ? (isSprinting ? 1f : 0.5f) : 0f;
        animator.SetFloat(hashMovement, movementBlend);
        animator.SetBool(hashSprinting, isSprinting);
        animator.SetBool(hashAiming, isAiming);
        animator.SetBool(hashJumping, !isGrounded);
    }

    public void SetCanMove(bool can)
    {
        canMove = can;
        if (!can)
        {
            moveDirection = Vector3.zero;
            isMoving = false;
            isSprinting = false;
        }
    }

    public bool IsMoving => isMoving;
    public bool IsSprinting => isSprinting;
    public bool IsAiming => isAiming;
    public bool IsGrounded => isGrounded;
    public Vector3 MoveDirection => moveDirection;
    public float CurrentSpeed => currentSpeed;

    public void PlayAttackAnimation(int attackType = 0)
    {
        OnCharacterStateChanged?.Invoke("Attack");
        // Animation logic will be handled by state machine
    }

    public void PlayDeathAnimation()
    {
        SetCanMove(false);
        OnCharacterStateChanged?.Invoke("Death");
    }
}
