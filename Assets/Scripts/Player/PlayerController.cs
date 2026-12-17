using System.Text.RegularExpressions;
using QFSW.QC;
using Unity.Netcode;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    public float walkSpeed = 9f;

    public float standingHeight;

    public float sprintSpeed = 18f;

    public float currentSpeed = 0f;

    public float baseWeaponSpeed;

    public float itemSpeedBuff = 0f;
    public float gravity = -15.32f;
    public float jumpHeight = 3f;

    public bool matchStarted = true;


    public CharacterController controller;

    public Transform groundcheck;
    public float groundDistance = 0.4f;
    public LayerMask groundMask;

    [SerializeField] private Camera playerCamera;

    [SerializeField] private AudioListener playerListener;

    private Animator animator;

    private CharacterControllerWater waterController;
    Vector3 velocity;
    bool isGrounded;

    public float groundCheckRadius = 0.2f; 
    void Start()
    {
        currentSpeed = walkSpeed;
        animator = GetComponentInChildren<Animator>();
        waterController = GetComponent<CharacterControllerWater>();
        Debug.Log($"the bool matchStarted is {matchStarted}");

    }

    // Update is called once per frame
    void Update()
    {
        if (!IsOwner || matchStarted == false)
        {
            return;
        }
        if(controller == null)
        {
            return;
        }
        bool inWater = waterController != null && waterController.enabled && waterController.inWater;
        isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0 && !inWater)
        {
            velocity.y = -2f;
        }
        if (Input.GetKey(KeyCode.LeftShift) && !inWater)
        {
            if (Input.GetKey(KeyCode.LeftControl))
            {
                currentSpeed = walkSpeed + itemSpeedBuff + baseWeaponSpeed;
            }

            else
            {
                currentSpeed = sprintSpeed + itemSpeedBuff + baseWeaponSpeed;
            }
        }

        else
        {
            currentSpeed = walkSpeed + itemSpeedBuff + baseWeaponSpeed;
        }

        if (inWater)
        {
            currentSpeed = 2.8f;
        }

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        Vector3 movement = new Vector3(x, 0f, z).normalized;

        bool isMoving = movement.magnitude > 0.1f;
        
        Vector3 move = transform.right * x + transform.forward * z;

        controller.Move(move * currentSpeed * Time.deltaTime);

        if (!inWater && Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            animator.SetTrigger("hasJumped");   
        }
        if (inWater)
        {
            // CharacterControllerWater owns vertical movement while submerged.
            velocity.y = 0f;
        }
        else
        {
            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
        }

        if (isMoving && isGrounded && animator && !inWater)
        {
            animator.SetBool("isWalking", true);

            float animationMultiplier = currentSpeed / walkSpeed;
            animator.SetFloat("animSpeed", animationMultiplier);
        }
        else if(animator != null)
        {
            animator.SetBool("isWalking", false);
        }
    }
    
    // This function draws a helpful visual sphere in the Scene view
    // so you can see your groundCheck area.
    void OnDrawGizmos()
    {
        if (groundcheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundcheck.position, groundCheckRadius);
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsOwner)
        {
            if(playerCamera != null)
            {
                playerCamera.enabled = false;
            }

            if (playerListener != null)
            {
                playerListener.enabled = false;
            }
        }
    }
    
}
