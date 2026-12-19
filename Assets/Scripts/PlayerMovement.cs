using UnityEngine;
using UnityEngine.InputSystem; // This library provides the InputValue data type. 

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] float runSpeed = 10f;
    [SerializeField] float jumpSpeed = 25f;
    [SerializeField] float climbSpeed = 5f;
    static readonly int IsRunningHash = Animator.StringToHash("isRunning"); // Cache the hash of the "isRunning" parameter in the Animator for better performance.
    static readonly int IsJumpingHash = Animator.StringToHash("isJumping"); // Cache the hash of the "isJumping" parameter in the Animator for better performance.
    static readonly int IsClimbingHash = Animator.StringToHash("isClimbing"); // Cache the hash of the "isClimbing" parameter in the Animator for better performance.

    Vector2 moveInput;
    Rigidbody2D body;
    Animator animator;
    BoxCollider2D feetCollider;
    CapsuleCollider2D bodyCollider;
    int climbingMask;
    float gravityScaleAtStart;
    int groundMask;
    const float coyoteTime = 0.1f; // The amount of time the player can still jump after leaving the ground.
    float lastGroundedTime = float.NegativeInfinity; // The last time the player was grounded. Initialized to negative infinity so that the player can't jump immediately after starting the game.
    bool jumpUsed;

    void Start()
    {
        body = GetComponent<Rigidbody2D>();     // finds the Rigidbody2D component from the GameObject that this script is attached to
        animator = GetComponent<Animator>();    // finds the Animator component from the GameObject that this script is attached to

        feetCollider = GetComponent<BoxCollider2D>();    // finds the BoxCollider2D component from the GameObject that this script is attached to
        bodyCollider = GetComponent<CapsuleCollider2D>();    // finds the CapsuleCollider2D component from the GameObject that this script is attached to

        climbingMask = LayerMask.GetMask("Climbing");
        groundMask = LayerMask.GetMask("Ground");

        gravityScaleAtStart = body.gravityScale;    // Store the initial gravity scale of the Rigidbody2D component for later use.
    }

    void Update()
    {
        bool grounded = IsGrounded(); // Check if the player is grounded

        if (grounded && body.velocity.y <= 0f)
        {
            lastGroundedTime = Time.time; // Update the last grounded time to the current time when the player is touching the ground and not moving upwards.
            jumpUsed = false; // Reset jumpUsed to false when the player is grounded, allowing them to jump again.
        }

        Run();
        FlipSprite();
        ClimbLadder();

        bool onLadder = bodyCollider.IsTouchingLayers(climbingMask); // Check if the player is touching a ladder.   
        bool climbingNow = onLadder && IsMovingVertically(); // Check if the player is climbing by checking if they are on a ladder and moving vertically.  
        bool jumpingNow = !grounded && !onLadder; // Check if the player is jumping by checking if they are not grounded and not on a ladder.

        animator.SetBool(IsJumpingHash, jumpingNow);
        animator.SetBool(IsRunningHash, isMovingHorizontally() && !jumpingNow && !climbingNow); // Set the "isRunning" parameter in the Animator to true when the player is moving horizontally and not jumping or climbing. This will trigger the running animation.\

    }

    // Press D --> Move Action = (1,0) --> Player Input --> OnMove() --> moveInput = (1,0)
    void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    void Run()
    {
        Vector2 playerVelocity = new Vector2(moveInput.x * runSpeed, body.velocity.y);
        body.velocity = playerVelocity;
    }

    void FlipSprite()
    {
        // Mathf.Sign(0) returns 1.
        if (isMovingHorizontally())
        {
            float direction = Mathf.Sign(body.velocity.x);  // Mathf.Sign() returns -1 if the value is negative, 1 if the value is positive.
            transform.localScale = new Vector3(direction, 1f, 1f);  // Flips the sprite based on the direction of movement. If the player is moving left, the sprite will be flipped horizontally.
        }
    }

    bool isMovingHorizontally()
    {
        return Mathf.Abs(body.velocity.x) > Mathf.Epsilon;
    }

    bool IsMovingVertically()
    {
        return Mathf.Abs(body.velocity.y) > Mathf.Epsilon;
    }

    void OnJump(InputValue value)
    {
        // When space is released
        if (!value.isPressed)
        {
            // If the char still rising, decrease speed to half.
            if (body.velocity.y > 0f)
            {
                body.velocity = new Vector2(body.velocity.x, body.velocity.y * 0.5f);
            }

            return;
        }

        // Coyote time control when pressed space: 
        bool withinCoyoteTime = Time.time - lastGroundedTime <= coyoteTime; // Check if the player is within the coyote time window.

        if (!withinCoyoteTime || jumpUsed)
        {
            return;
        }

        // Jumping process
        body.velocity = new Vector2(body.velocity.x, jumpSpeed);    // Set the player's vertical velocity to jumpSpeed when the jump button is pressed. This will make the player jump.

        jumpUsed = true; // Set jumpUsed to true to prevent the player from jumping again until they touch the ground.
        animator.SetBool(IsJumpingHash, true);
    }

    bool IsGrounded()
    {
        return feetCollider.IsTouchingLayers(groundMask);
    }

    void ClimbLadder()
    {
        if (!bodyCollider.IsTouchingLayers(climbingMask))
        {
            body.gravityScale = gravityScaleAtStart; // Reset the gravity scale to its original value when the player is not climbing.
            animator.SetBool(IsClimbingHash, false); // Set the "isClimbing" parameter in the Animator to false when the player is not climbing. This will stop the climbing animation.
            return;
        }

        Vector2 climbVelocity = new Vector2(
            body.velocity.x, moveInput.y * climbSpeed
        );

        body.velocity = climbVelocity;
        body.gravityScale = 0f; // Set the gravity scale to 0 when the player is climbing, so they don't fall while on the ladder.
        animator.SetBool(IsClimbingHash, IsMovingVertically()); // Set the "isClimbing" parameter in the Animator to true when the player is climbing. This will trigger the climbing animation.
    }


}
