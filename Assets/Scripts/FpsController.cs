using UnityEngine;
using UnityEngine.InputSystem;


// Bazat pe tutorialul FPS movement (Dani), adaptat pentru New Input System + Pass 1 feel
public class FpsController : MonoBehaviour
{
    [Header("Input Actions")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference lookAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private InputActionReference sprintAction;
    [SerializeField] private InputActionReference crouchAction;

    public Vector2 MoveInput { get; private set; }
    public Vector2 LookInput { get; private set; }
    public bool JumpHeld { get; private set; }
    public bool SprintHeld { get; private set; }
    public bool CrouchHeld { get; private set; }

    [Header("Asignables")]
    [SerializeField] public Transform playerCam;
    [SerializeField] private Transform orientation;
    [SerializeField] private Transform Headposition;

    public Transform Orientation => orientation;

    [HideInInspector] public Rigidbody rb;

    [Header("Sensitivity")]
    private float xRotation;
    private float yRotation;
    public float sensitivity = 15f;
    private float sensMultiplier = 1f;

    [Header("Movement")]
    public float moveSpeed = 500f;
    public float maxSpeed = 20f;
    public float sprintspeed = 1000f;
    public bool grounded;
    public LayerMask whatIsGround;

    public float counterMovement = 0.175f;
    private float threshold = 0.01f;
    public float maxSlopeAngle = 35f;

    [Header("Air / Momentum")]
    public float airSteerStrength = 6f;

    [Header("Ground Tax")]
    public float groundSpeedTax = 14f;
    public float groundTaxGrace = 0.12f;

    [Header("Crouch and Slide")]
    [SerializeField] private float crouchScaleHeight = 0.5f;
    private float normalHeight;
    public float crouchspeed = 250f;
    public float slideForce = 400f;
    public float slideCounterMovement = 0.05f;
    private bool isCrouchingState;

    [Header("Jumping")]
    private bool readyToJump = true;
    private float jumpCooldown = 0.25f;
    public float jumpForce = 150f;
    public float coyoteTime = 0.12f;
    
    [Header("Footsteps")]
    public AudioSource walksource;

    public AudioSource effectsSource;
    public AudioClip walkclip;
    public AudioClip slideClip;
    public AudioClip jumpClip;
    public AudioClip landClip;
    public float minSpeed;
    public float minWalkPitch;
    public float maxWalkPitch;
    public float walkPitchLerpSpeed;

    
    [Header("Speed FOV")]
    public GameObject SpeedParticleSystem;
    public bool speedFovEnabled = true;
    public float baseFov = 60f;
    public float maxFov = 78f;
    public float fovSpeedStart = 14f;
    public float fovSpeedFull = 42f;
    public float fovLerpSpeed = 8f;
    [Header("Speed Wind")]
    public AudioSource windSource;
    public float windMinVolume;

    [Header("Animations")]
    public Animator gunContAnimation;
    public float fallAnimDelay = 0.1f;

    // Input state
    [HideInInspector] public float moveX, moveY, mouseX, mouseY, lastMouseX, lastMouseY;
    [HideInInspector] public bool jumping, sprinting, crouching;

    // Sliding / Ground
    private Vector3 normalVector = Vector3.up;
    private bool cancellingGrounded;

    private bool _wasGrounded = true;
    private bool _prevGrounded = true;
    private bool _pendingSlideBoost;
    private float _landingT = 999f;
    private float _landingStrength;
    private float _groundedFor;
    private float _coyoteLeft;
    private float _airborneFor;
    private bool _animForceAir;
    private Camera _cam;

    private void OnEnable()
    {
        EnableAction(moveAction);
        EnableAction(lookAction);
        EnableAction(jumpAction);
        EnableAction(sprintAction);
        EnableAction(crouchAction);
        Reinit();
    }

    private void OnDisable()
    {
        DisableAction(moveAction);
        DisableAction(lookAction);
        DisableAction(jumpAction);
        DisableAction(sprintAction);
        DisableAction(crouchAction);
        ClearInputState();
    }

    /// <summary>Fresh movement/look state after enable (death roll, results UI, etc.).</summary>
    private void Reinit()
    {
        ClearInputState();
        readyToJump = true;
        _coyoteLeft = 0f;
        _landingT = 999f;
        _landingStrength = 0f;
        _groundedFor = 0f;
        _airborneFor = 0f;
        _animForceAir = false;
        _pendingSlideBoost = false;
        _wasGrounded = grounded;
        _prevGrounded = grounded;

        if (walksource != null && walksource.isPlaying)
            walksource.Stop();

        // Viewmodel lives under GunCont — if it was deactivated, hands/gun anims die.
        if (gunContAnimation != null)
        {
            if (!gunContAnimation.gameObject.activeSelf)
                gunContAnimation.gameObject.SetActive(true);
            gunContAnimation.enabled = true;
        }
    }

    private void ClearInputState()
    {
        MoveInput = Vector2.zero;
        LookInput = Vector2.zero;
        JumpHeld = false;
        SprintHeld = false;
        CrouchHeld = false;
        jumping = false;
        sprinting = false;
        moveX = 0f;
        moveY = 0f;
        mouseX = 0f;
        mouseY = 0f;
        lastMouseX = 0f;
        lastMouseY = 0f;
    }

    private PlayerPowerups powerups;

    private float SpeedMultiplier => powerups != null ? Mathf.Max(0.01f, powerups.MovementSpeedMultiplier) : 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        powerups = GetComponent<PlayerPowerups>();
        CacheCamera();
        walksource.clip = walkclip;
    }

    private void Start()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        normalHeight = col != null ? col.height : 2f;

        if (_cam == null)
            CacheCamera();
        if (_cam != null)
            baseFov = _cam.fieldOfView;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void CacheCamera()
    {
        if (playerCam == null)
            return;
        _cam = playerCam.GetComponent<Camera>();
        if (_cam == null)
            _cam = playerCam.GetComponentInChildren<Camera>();
    }

    private void FixedUpdate()
    {
        Movement();
    }

    private void Update()
    {
        States();
        Look();
        UpdateSpeedFov();
        Footsteps();

        lastMouseX = mouseX;
        lastMouseY = mouseY;

        mouseX = 0f;
        mouseY = 0f;

        bool animFalling = _animForceAir || (!grounded && _airborneFor >= fallAnimDelay);
        
        if (gunContAnimation != null)
        {
            gunContAnimation.SetBool("Crouching", crouching);
            gunContAnimation.SetBool("Jump", jumping);
            gunContAnimation.SetBool("Falling", animFalling);
            gunContAnimation.SetBool("Running", sprinting);
        }
        
    }

    private void States()
    {
        MoveInput = moveAction != null && moveAction.action != null
            ? moveAction.action.ReadValue<Vector2>()
            : Vector2.zero;

        LookInput = lookAction != null && lookAction.action != null
            ? lookAction.action.ReadValue<Vector2>()
            : Vector2.zero;

        JumpHeld = jumpAction != null && jumpAction.action != null && jumpAction.action.IsPressed();
        SprintHeld = sprintAction != null && sprintAction.action != null && sprintAction.action.IsPressed();
        CrouchHeld = crouchAction != null && crouchAction.action != null && crouchAction.action.IsPressed();

        jumping = JumpHeld;
        if (JumpHeld)
            Jump();

        crouching = CrouchHeld;
        sprinting = SprintHeld;
        if (crouching && !isCrouchingState)
        {
            StartCrouch();
            isCrouchingState = true;
        }
        else if (!crouching && isCrouchingState)
        {
            StopCrouch();
            isCrouchingState = false;
        }
    }

    private void StartCrouch()
    {
        crouching = true;
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        col.height = crouchScaleHeight;
        transform.position = new Vector3(transform.position.x, transform.position.y - 0.5f, transform.position.z);

        // Slide boost only on ground; if crouch starts in air, wait until landing
        if (grounded)
            TryApplySlideBoost();
        else
            _pendingSlideBoost = true;
    }

    private void StopCrouch()
    {
        crouching = false;
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        if (col != null)
            col.height = normalHeight;

        transform.position = new Vector3(transform.position.x, transform.position.y + 0.5f, transform.position.z);
        _pendingSlideBoost = false;
    }

    private void TryApplySlideBoost()
    {
        _pendingSlideBoost = false;
        if (!grounded || rb == null || rb.isKinematic)
            return;
        if (rb.linearVelocity.magnitude <= 0.5f)
            return;

        rb.AddForce(orientation.forward * slideForce * SpeedMultiplier);
    }

    private void Movement()
    {
        // Extra gravity
        rb.AddForce(Vector3.down * Time.fixedDeltaTime * 10f);

        bool justLanded = grounded && !_prevGrounded;
        if (grounded)
        {
            _groundedFor += Time.fixedDeltaTime;
            _coyoteLeft = coyoteTime;
            _airborneFor = 0f;
            _animForceAir = false;
        }
        else
        {
            _groundedFor = 0f;
            _airborneFor += Time.fixedDeltaTime;
            if (_coyoteLeft > 0f)
                _coyoteLeft -= Time.fixedDeltaTime;
        }

        // Air-crouch → land while still sliding: apply the deferred boost
        if (justLanded && crouching && _pendingSlideBoost)
            TryApplySlideBoost();

        _prevGrounded = grounded;

        Vector2 mag = FindVelRelativeToLook();
        float xMag = mag.x, yMag = mag.y;

        moveX = MoveInput.x;
        moveY = MoveInput.y;

        CounterMovement(moveX, moveY, mag);

        if (readyToJump && jumping && !rb.isKinematic)
            Jump();

        if (crouching && grounded && readyToJump)
        {
            rb.AddForce(Vector3.down * Time.fixedDeltaTime * 3000f);
            return;
        }

        // Air: no wish accel — speed only from gun push / existing momentum. Steer only.
        if (!grounded)
        {
            SteerAirVelocity();
            return;
        }

        // Ground wish accel — gate so we don't push past walk max; tax handles excess from air
        float speedCap = maxSpeed * SpeedMultiplier;
        if (moveX > 0 && xMag > speedCap) moveX = 0;
        if (moveX < 0 && xMag < -speedCap) moveX = 0;
        if (moveY > 0 && yMag > speedCap) moveY = 0;
        if (moveY < 0 && yMag < -speedCap) moveY = 0;

        float curSpeed = moveSpeed * SpeedMultiplier;
        if (sprinting) curSpeed = sprintspeed * SpeedMultiplier;
        if (crouching) curSpeed = crouchspeed * SpeedMultiplier;

        float multiplierV = crouching ? 0f : 1f;

        rb.AddForce(orientation.forward * moveY * curSpeed * Time.fixedDeltaTime * multiplierV);
        rb.AddForce(orientation.right * moveX * curSpeed * Time.fixedDeltaTime);
    }
    
    private void SteerAirVelocity()
    {
        if (Mathf.Abs(moveX) < 0.05f && Mathf.Abs(moveY) < 0.05f)
            return;

        Vector3 wish = (orientation.forward * moveY + orientation.right * moveX);
        if (wish.sqrMagnitude < 0.001f)
            return;
        wish.Normalize();

        Vector3 horiz = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        float speed = horiz.magnitude;
        if (speed < 0.5f)
            return;

        Vector3 steered = Vector3.Slerp(horiz.normalized, wish, airSteerStrength * Time.fixedDeltaTime).normalized * speed;
        rb.linearVelocity = new Vector3(steered.x, rb.linearVelocity.y, steered.z);
    }

    private void Jump()
    {
        bool canJump = (grounded || _coyoteLeft > 0f) && readyToJump;
        if (!canJump)
            return;

        readyToJump = false;
        _coyoteLeft = 0f;
        grounded = false;
        _animForceAir = true;
        _airborneFor = fallAnimDelay;
        
        if (effectsSource != null)
            effectsSource.PlayOneShot(jumpClip);

        rb.AddForce(Vector3.up * jumpForce * 1.5f);
        rb.AddForce(normalVector * jumpForce * 0.5f);

        Vector3 vel = rb.linearVelocity;
        if (rb.linearVelocity.y < 0.5f)
            rb.linearVelocity = new Vector3(vel.x, 0f, vel.z);
        else if (rb.linearVelocity.y > 0f)
            rb.linearVelocity = new Vector3(vel.x, vel.y / 2f, vel.z);

        Invoke(nameof(ResetJump), jumpCooldown);
    }

    private void ResetJump()
    {
        readyToJump = true;
    }

    private void Look()
    {
        mouseX += LookInput.x;
        mouseY += LookInput.y;
        float lookX = mouseX * sensitivity * 0.01f * sensMultiplier;
        float lookY = mouseY * sensitivity * 0.01f * sensMultiplier;

        yRotation += lookX;
        xRotation -= lookY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        if (playerCam != null)
            playerCam.localRotation = Quaternion.Euler(xRotation, yRotation, 0f);
        if (orientation != null)
            orientation.localRotation = Quaternion.Euler(0f, yRotation, 0f);
    }

    /// <summary>Restore upright look after death tumble. Yaw in degrees.</summary>
    public void ResetView(float yawDegrees)
    {
        xRotation = 0f;
        yRotation = yawDegrees;
        if (playerCam != null)
            playerCam.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
        if (orientation != null)
            orientation.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
    }

    private void CounterMovement(float moveX, float moveY, Vector2 mag)
    {
        if (!grounded || jumping) return;

        float speedScale = SpeedMultiplier;
        float brake = moveSpeed * speedScale;
        float speedCap = maxSpeed * speedScale;

        // Slide: low friction — coast on momentum
        if (crouching)
        {
            rb.AddForce(brake * Time.fixedDeltaTime * -rb.linearVelocity.normalized * slideCounterMovement);
            return;
        }

        if ((Mathf.Abs(mag.x) > threshold && Mathf.Abs(moveX) < 0.05f) || (mag.x < -threshold && moveX > 0) || (mag.x > threshold && moveX < 0))
        {
            rb.AddForce(brake * orientation.right * Time.fixedDeltaTime * -mag.x * counterMovement);
        }
        if ((Mathf.Abs(mag.y) > threshold && Mathf.Abs(moveY) < 0.05f) || (mag.y < -threshold && moveY > 0) || (mag.y > threshold && moveY < 0))
        {
            rb.AddForce(brake * orientation.forward * Time.fixedDeltaTime * -mag.y * counterMovement);
        }

        // Walking ground tax: bleed excess speed after a short grace so hop/jump still works
        if (_groundedFor < groundTaxGrace)
            return;

        float horizontalSpeed = new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude;
        if (horizontalSpeed > speedCap)
        {
            float target = Mathf.MoveTowards(horizontalSpeed, speedCap, groundSpeedTax * Time.fixedDeltaTime);
            Vector3 h = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).normalized * target;
            rb.linearVelocity = new Vector3(h.x, rb.linearVelocity.y, h.z);
        }
    }

    private void Footsteps()
    {
        float horizontalSpeed = new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude;
        bool shouldPlay = (grounded && horizontalSpeed > minSpeed) || (grounded && crouching);
        if (!shouldPlay)
        {
            if(walksource.isPlaying)
                walksource.Stop();
            return;
        }

        if (!walksource.isPlaying)
        {
            walksource.UnPause();
            if(!walksource.isPlaying)
                walksource.Play();
        }

        if (crouching && walksource.clip!=slideClip)
        {
            walksource.clip = slideClip;
        } else if(!crouching && walksource.clip!=walkclip) walksource.clip = walkclip;

        float speedRatio = horizontalSpeed / moveSpeed;
        float targetPitch = Mathf.Clamp(speedRatio, minWalkPitch, maxWalkPitch);
        walksource.pitch = Mathf.Lerp(walksource.pitch, targetPitch, Time.deltaTime * walkPitchLerpSpeed);
    }
    

    private void UpdateSpeedFov()
    {
        if (!speedFovEnabled || _cam == null || rb == null)
            return;

        float hSpeed = rb.linearVelocity.magnitude;
        float t = Mathf.InverseLerp(fovSpeedStart, fovSpeedFull, hSpeed);
        if(t>0.05f)
            SpeedParticleSystem.SetActive(true);
        else
        {
            SpeedParticleSystem.SetActive(false);
        }
            
        float target = Mathf.Lerp(baseFov, maxFov, t);
        _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, target, Time.deltaTime * fovLerpSpeed);
        
        windSource.volume = Mathf.Lerp(windSource.volume, Mathf.InverseLerp(windMinVolume, 1f, t), Time.deltaTime * fovLerpSpeed);
    }

    public Vector2 FindVelRelativeToLook()
    {
        float lookAngle = orientation.eulerAngles.y;
        float moveAngle = Mathf.Atan2(rb.linearVelocity.x, rb.linearVelocity.z) * Mathf.Rad2Deg;

        float u = Mathf.DeltaAngle(lookAngle, moveAngle);
        float v = 90f - u;

        float magnitude = rb.linearVelocity.magnitude;
        float yMag = magnitude * Mathf.Cos(u * Mathf.Deg2Rad);
        float xMag = magnitude * Mathf.Cos(v * Mathf.Deg2Rad);

        return new Vector2(xMag, yMag);
    }

    private bool IsFloor(Vector3 v)
    {
        float angle = Vector3.Angle(Vector3.up, v);
        return angle < maxSlopeAngle;
    }

    private void OnCollisionStay(Collision other)
    {
        int layer = other.gameObject.layer;
        if (whatIsGround != (whatIsGround | (1 << layer))) return;

        for (int i = 0; i < other.contactCount; i++)
        {
            Vector3 normal = other.contacts[i].normal;
            if (IsFloor(normal))
            {
                if (!grounded)
                {
                    if (effectsSource != null)
                    {
                        effectsSource.pitch = Random.Range(minWalkPitch, maxWalkPitch);
                        effectsSource.PlayOneShot(landClip);
                    }
                }
                grounded = true;
                cancellingGrounded = false;
                normalVector = normal;

                CancelInvoke(nameof(StopGrounded));
            }
        }

        float delay = 3f;
        if (!cancellingGrounded)
        {
            cancellingGrounded = true;
            
            Invoke(nameof(StopGrounded), Time.fixedDeltaTime * delay);
        }
    }

    private void StopGrounded()
    {
        grounded = false;
    }

    private static void EnableAction(InputActionReference actionRef)
    {
        if (actionRef != null && actionRef.action != null)
            actionRef.action.Enable();
    }

    private static void DisableAction(InputActionReference actionRef)
    {
        if (actionRef != null && actionRef.action != null)
            actionRef.action.Disable();
    }
}
