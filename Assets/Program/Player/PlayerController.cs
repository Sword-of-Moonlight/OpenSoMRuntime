using System.Collections.Generic;

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [field: Header("Configuration (General)")]
    [field: Tooltip("Height of the character in metres")]
    [field: SerializeField] public float CharacterHeight { get; set; } = 1.6F;
    [field: Tooltip("Radius of the character in metres")]
    [field: SerializeField] public float CharacterRadius { get; set; } = 0.3F;
    [field: Tooltip("Collision group for the character to be a part of")]
    [field: SerializeField] public uint PhysicsColliderGroup { get; private set; } = (1 << 2);
    [field: Tooltip("Collision group for the character to collide against")]
    [field: SerializeField] public uint PhysicsCollisionGroup { get; private set; } = (1 << 0);
    [field: Tooltip("The maximum allowed number of collision bounces used during resolution")]
    [field: SerializeField] public int MaxCollisionBounces { get; private set; } = 4;
    [field: Tooltip("The maximum allowed number of iterations used to push the character out of geometry")]
    [field: SerializeField] public int MaxDepenetrationIterations { get; private set; } = 4;
    [field: Tooltip("Gap kept between the character and the world, in metres")]
    [field: SerializeField] public float CollisionSkinWidth { get; private set; } = 0.01F;

    /**
     * General data...
    **/
    BlobAssetReference<Unity.Physics.Collider> capsuleCollider;
    EntityQuery physicsWorldQuery;
    bool physicsWorldQueryCreated = false;
    PhysicsWorld physicsWorld;
    bool hasPhysicsWorld = false;


    [field: Header("Configuration (Look)")]
    [field: Tooltip("Look speed in degrees per second")]
    [field: SerializeField] public float LookSpeed { get; private set; } = 90F;
    [field: Tooltip("Look sensitivity as a multiplier (applied only to mouse input)")]
    [field: SerializeField] public float LookSensitivity { get; private set; } = 0.5F;
    [field: Tooltip("Maximum look down (-pitch) angle")]
    [field: SerializeField] public float LookMinPitch { get; private set; } = -80F;
    [field: Tooltip("Maximum look up (+pitch) angle")]
    [field: SerializeField] public float LookMaxPitch { get; private set; } = 80F;
    [field: Tooltip("The amount of inertia applied to looking")]
    [field: SerializeField] public float LookInertia { get; private set; } = 0.08F;

    /**
     * Look data...
    **/
    InputAction lookAction;
    Vector3 lookRotation = Vector3.zero;
    Vector2 lookInputTarget = Vector2.zero;
    Vector2 lookInputCurrent = Vector2.zero;
    Vector2 lookDampingVelocity = Vector2.zero;


    [field: Header("Configuration (Move)")]
    [field: Tooltip("Maximum walking speed")]
    [field: SerializeField] public float WalkSpeed { get; private set; } = 3.5F;
    [field: Tooltip("Maximum dashing speed")]
    [field: SerializeField] public float DashSpeed { get; private set; } = 7.0F;
    [field: Tooltip("If dashing is allowed (SYS.DAT)")]
    [field: SerializeField] public bool DashEnabled { get; private set; } = true;
    [field: Tooltip("The maximum angle of slope that can be walked on without sliding down")]
    [field: SerializeField] public float MaxSlopeAngle { get; private set; } = 45F;
    [field: SerializeField] public float MoveInertia { get; private set; } = 0.08F;
    [field: Tooltip("Maximum height of a step/stair the player can step onto automatically")]
    [field: SerializeField] public float StepOffset { get; private set; } = 0.5F;
    [field: Tooltip("Height changes below this are not smoothed when smooth stepping is enabled")]
    [field: SerializeField] public float StepSmoothMinHeight { get; private set; } = 0.05F;
    [field: Tooltip("Speed the camera catches up after a step when smooth stepping is enabled, in metres per second")]
    [field: SerializeField] public float StepSmoothSpeed { get; private set; } = 3.0F;
    [field: Tooltip("Gravity acceleration, only used when fall acceleration is enabled")]
    [field: SerializeField] public float Gravity { get; private set; } = 9.8F;
    [field: Tooltip("Speed of falling when using acceleration")]
    [field: SerializeField] public float MaxFallSpeed { get; private set; } = 100.0F;
    [field: Tooltip("Speed of falling when not using fall acceleration")]
    [field: SerializeField] public float MaxFallSpeedFixed { get; private set; } = 1.0F;
    [field: Tooltip("Time to wait for the physics world to provide ground under a teleported player before letting them fall")]
    [field: SerializeField] public float SpawnSnapTimeout { get; private set; } = 2.0F;

    /**
     * Move data...
    **/
    InputAction moveAction;
    InputAction dashAction;
    Vector2 moveInputCurrent    = Vector2.zero;
    Vector2 moveInputDampingVelocity = Vector2.zero;
    float moveSpeedCurrent = 0F;
    float moveSpeedDampingVelocity = 0F;
    bool spawnSnapPending = false;
    float spawnSnapTimer = 0F;
    Vector3 cameraBaseLocalPosition = Vector3.zero;
    float cameraStepOffset = 0F;

    [field: Header("Configuration (Debug)")]
    [field: SerializeField] public bool ShowDebugGizmos { get; private set; } = true;
    [field: SerializeField] public Color GroundedColor { get; private set; } = Color.green;
    [field: SerializeField] public Color AirborneColor { get; private set; } = Color.red;


    [field: Header("References (Internal)")]
    [field: SerializeField] public Camera Camera { get; private set; } = null;
    [field: SerializeField] public PlayerStateMachine StateMachine { get; private set; } = null;
    [field: SerializeField] public InputActionMap PlayerActionMap { get; private set; } = null;


    readonly HashSet<object> inputLockTokens = new HashSet<object>();


    /**
     * General properties
    **/
    public bool IsGrounded { get; set; } = false;
    public Vector3 GroundNormal { get; private set; } = Vector3.zero;

    /// <summary>If anything is currently locking player input </summary>
    public bool IsInputLocked => inputLockTokens.Count > 0;

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// </summary>
    void Start()
    {
        StateMachine = new PlayerStateMachine(this);

        // Grab our action map...
        PlayerActionMap = GameManager.Instance.InputActions.FindActionMap("Player");

        // We'll also hook in here to grab our actions
        lookAction = PlayerActionMap.FindAction("Look");
        moveAction = PlayerActionMap.FindAction("Move");
        dashAction = PlayerActionMap.FindAction("Dash");

        // Store where the camera sits, so we can offset it when smooth stepping
        cameraBaseLocalPosition = Camera.transform.localPosition;

        // Construct the player capsule blob once for physics sweeps
        CreateCollider();
    }

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// </summary>
    void OnDestroy()
    {
        if (capsuleCollider.IsCreated)
            capsuleCollider.Dispose();
    }

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// </summary>
    void Update()
    {
        hasPhysicsWorld = TryGetPhysicsWorld(out physicsWorld);

        // We can only move once the physics world exists, and any pending teleport has found the ground...
        if (hasPhysicsWorld && (!spawnSnapPending || TrySpawnSnap()))
        {
            // Push out of anything we ended up inside of
            Depenetrate();

            // Tick the state machine, which performs the movement
            StateMachine.Tick();
        }

        // Turning is processed outside of the input being applied, so inertia can be used
        TurnInternal();

        // Smooth stepping camera
        UpdateCameraStepOffset();
    }

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// </summary>
    void OnDrawGizmos()
    {
        if (!ShowDebugGizmos)
            return;

        Gizmos.color = IsGrounded ? GroundedColor : AirborneColor;

        // Draw Capsule
        Vector3 bottom = transform.position + (Vector3.up * CharacterRadius);
        Vector3 top = transform.position + (Vector3.up * Mathf.Max(CharacterRadius, CharacterHeight - CharacterRadius));

        Gizmos.DrawWireSphere(bottom, CharacterRadius);
        Gizmos.DrawWireSphere(top, CharacterRadius);
        Gizmos.DrawLine(bottom + (Vector3.forward * CharacterRadius), top + (Vector3.forward * CharacterRadius));
        Gizmos.DrawLine(bottom + (Vector3.back * CharacterRadius), top + (Vector3.back * CharacterRadius));
        Gizmos.DrawLine(bottom + (Vector3.left * CharacterRadius), top + (Vector3.left * CharacterRadius));
        Gizmos.DrawLine(bottom + (Vector3.right * CharacterRadius), top + (Vector3.right * CharacterRadius));

        // Draw Ground normal
        if (IsGrounded)
            Gizmos.DrawLine(transform.position, transform.position + GroundNormal);
    }

    /// <summary>
    /// Initializes player parameters from SoM data.
    /// </summary>
    public void Initialize(SoMProjectData projectData)
    {
        LookSpeed = projectData.playerTurnSpeed;

        WalkSpeed   = projectData.playerWalkSpeed;
        DashSpeed   = projectData.playerDashSpeed;
        DashEnabled = projectData.enableDash;
    }

    /// <summary>
    /// Locks player input so it is not used.
    /// </summary>
    public void LockInput(object token)
    {
        if (token == null)
            return;

        if (inputLockTokens.Count == 0)
        {
            // Clear movement data...
            lookInputTarget          = Vector2.zero;
            lookInputCurrent         = Vector2.zero;
            lookDampingVelocity      = Vector2.zero;
            moveInputCurrent         = Vector2.zero;
            moveInputDampingVelocity = Vector2.zero;
            moveSpeedCurrent         = 0F;
            moveSpeedDampingVelocity = 0F;

            // Disable player input...
            PlayerActionMap.Disable();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        }

        inputLockTokens.Add(token);
    }

    /// <summary>
    /// Unlock the player input
    /// </summary>
    public void UnlockInput(object token)
    {
        if (token == null || !inputLockTokens.Contains(token))
            return;

        if (inputLockTokens.Count > 0)
        {
            PlayerActionMap.Enable();

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        inputLockTokens.Remove(token);
    }

    /// <summary>
    /// Reads 2D look vector (X = Horizontal turn, Y = Vertical pitch).
    /// When it is a mouse input, lookSensitivity is applied.
    /// </summary>
    public Vector2 ReadLookInput()
    {
        if (lookAction == null)
            return Vector2.zero;

        Vector2 lookValue = lookAction.ReadValue<Vector2>();

        if (lookAction.activeControl?.device is Mouse)
            lookValue *= LookSensitivity;

        return lookValue;
    }

    /// <summary>
    /// Reads 2D movement vector (X = Strafe, Y = Forward/Backward)
    /// </summary>
    public Vector2 ReadMoveInput() =>
        moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;

    /// <summary>
    /// Reads dash value. Always false when dashing is disabled by the project
    /// </summary>
    public bool ReadDashInput() =>
        DashEnabled && dashAction != null && dashAction.IsPressed();

    /// <summary>
    /// Apply a look input to the player controller
    /// </summary>
    public void Turn(Vector2 input) =>
        lookInputTarget = input;

    /// <summary>
    /// Immediately moves the player to a specific position, and bearing.<br/>
    /// The player is placed onto the ground beneath the position once the physics world can provide it.
    /// </summary>
    public void Teleport(Vector3 position, Vector3 rotation)
    {
        // Set current pitch from rotation... Also set this on the camera.
        lookRotation = rotation;
        transform.localRotation        = Quaternion.Euler(0F, lookRotation.x, 0F);
        Camera.transform.localRotation = Quaternion.Euler(lookRotation.y, 0F, 0F);

        // Set transform position
        transform.position = position;

        // Reset motion
        moveInputCurrent         = Vector2.zero;
        moveInputDampingVelocity = Vector2.zero;
        moveSpeedCurrent         = 0F;
        moveSpeedDampingVelocity = 0F;
        cameraStepOffset         = 0F;

        // The physics world may not contain the map yet, so hold the player until we find the ground
        spawnSnapPending = true;
        spawnSnapTimer   = 0F;

        StateMachine?.Restart(PlayerState.Grounded);
    }

    /// <summary>
    /// Internal processing function for turn.
    /// </summary>
    void TurnInternal()
    {
        // We want optional inertia handling
        // When look inertia is zero or below, we just use the raw input value.
        if (LookInertia <= 0F)
            lookInputCurrent = lookInputTarget;
        else
            lookInputCurrent = Vector2.SmoothDamp(lookInputCurrent, lookInputTarget, ref lookDampingVelocity, LookInertia);

        // Calculate our look delta values now, using the smoothed input
        float deltaYaw = (lookInputCurrent.x * LookSpeed) * Time.deltaTime;
        float deltaPitch = (lookInputCurrent.y * LookSpeed) * Time.deltaTime;

        // Apply yaw rotation to the character body
        lookRotation.x += deltaYaw;
        transform.localRotation = Quaternion.Euler(0f, lookRotation.x, 0f);

        // Apply pitch rotation to the camera transform
        lookRotation.y = Mathf.Clamp(lookRotation.y - deltaPitch, LookMinPitch, LookMaxPitch);
        Camera.transform.localRotation = Quaternion.Euler(lookRotation.y, 0f, 0f);
    }

    /// <summary>
    /// Smooths the move input and speed, and returns the horizontal displacement for this frame.
    /// </summary>
    public Vector3 CalculateHorizontalDisplacement(Vector2 input, float speed)
    {
        // Smooth input
        if (MoveInertia <= 0f)
        {
            moveInputCurrent = input;
            moveSpeedCurrent = speed;
        }
        else
        {
            moveInputCurrent = Vector2.SmoothDamp(moveInputCurrent, input, ref moveInputDampingVelocity, MoveInertia);
            moveSpeedCurrent = Mathf.SmoothDamp(moveSpeedCurrent, speed, ref moveSpeedDampingVelocity, MoveInertia);

            if (input == Vector2.zero && moveInputCurrent.sqrMagnitude < 1e-6F)
            {
                moveInputCurrent         = Vector2.zero;
                moveInputDampingVelocity = Vector2.zero;
            }
        }

        // Calculate the horizontal movement...
        Vector3 localDir = new Vector3(moveInputCurrent.x, 0f, moveInputCurrent.y);
        Vector3 worldDir = transform.TransformDirection(localDir);

        if (worldDir.sqrMagnitude > 1f)
            worldDir.Normalize();

        return worldDir * (moveSpeedCurrent * Time.deltaTime);
    }

    /// <summary>
    /// Moves the capsule, sliding along anything which blocks it.
    /// </summary>
    public Vector3 SlideMove(Vector3 position, Vector3 displacement, bool allowStep)
    {
        Vector3 lastWallNormal = Vector3.zero;

        for (int i = 0; i < MaxCollisionBounces; ++i)
        {
            float length = displacement.magnitude;
            if (length < 1e-5F)
                break;

            Vector3 direction = displacement / length;

            // Nothing in the way, mmmmmmmm
            bool blocked = SweepMove(position, direction, length, out float travel, out ColliderCastHit hit);
            position += direction * travel;

            if (!blocked || travel >= length)
                break;

            // nothing in the way, _yeah_, mmmmmmmmmm
            Vector3 remaining = direction * (length - travel);

            Vector3 normal = hit.SurfaceNormal;

            if (IsWalkable(normal))
                remaining = Vector3.ProjectOnPlane(remaining, normal).normalized * remaining.magnitude;
            else
            {
                // Is this a step we can climb onto?
                if (allowStep && TryStepUp(ref position, remaining, hit))
                    break;

                // Treat the surface as a vertical wall, so we can't climb steep surfaces by sliding up them
                Vector3 wallNormal = new Vector3(normal.x, 0F, normal.z);

                if (wallNormal.sqrMagnitude < 1e-6F)
                {
                    // Ceiling or floor facing straight at us, slide along it as is
                    remaining = Vector3.ProjectOnPlane(remaining, normal);
                }
                else
                {
                    wallNormal.Normalize();

                    // When we're wedged between two walls, slide along the crease they form
                    if (lastWallNormal != Vector3.zero && Vector3.Dot(wallNormal, lastWallNormal) < 0F)
                    {
                        Vector3 crease = Vector3.Cross(wallNormal, lastWallNormal).normalized;
                        remaining = crease * Vector3.Dot(remaining, crease);
                    }
                    else
                        remaining = Vector3.ProjectOnPlane(remaining, wallNormal);

                    lastWallNormal = wallNormal;
                }
            }

            displacement = remaining;
        }

        return position;
    }

    /// <summary>
    /// Tries to step up onto a ledge which blocked horizontal movement.
    /// </summary>
    bool TryStepUp(ref Vector3 position, Vector3 remaining, ColliderCastHit blockingHit)
    {
        Vector3 horizontal = new Vector3(remaining.x, 0F, remaining.z);
        float horizontalLength = horizontal.magnitude;

        if (horizontalLength < 1e-5F)
            return false;

        Vector3 direction = horizontal / horizontalLength;

        Vector3 probe = (Vector3)blockingHit.Position + (direction * 0.05F);
        probe.y = position.y;

        if (!RaycastWorld(probe + (Vector3.up * (StepOffset + CollisionSkinWidth)), probe, out Unity.Physics.RaycastHit ledgeHit))
            return false;

        float rise = ledgeHit.Position.y - position.y;
        if (rise <= 0F || rise > StepOffset || !IsWalkable(ledgeHit.SurfaceNormal))
            return false;

        // Move up, checking for a ceiling...
        SweepMove(position, Vector3.up, StepOffset, out float upDistance, out _);

        if (upDistance < rise)
            return false;

        Vector3 raised = position + (Vector3.up * upDistance);

        // Move forward
        SweepMove(raised, direction, horizontalLength, out float forwardDistance, out _);
        raised += direction * forwardDistance;

        // Move down onto the ledge
        SweepMove(raised, Vector3.down, upDistance, out float downDistance, out _);
        Vector3 landed = raised + (Vector3.down * downDistance);

        // Did this actually fucking do anything
        float stepHeight = landed.y - position.y;
        if (stepHeight <= 1e-4F)
            return false;

        AddCameraStepOffset(stepHeight);
        position = landed;

        return true;
    }

    /// <summary>
    /// Sticks the player to the ground beneath them
    /// </summary>
    public bool SnapToGround(ref Vector3 position)
    {
        if (!SweepMove(position, Vector3.down, StepOffset, out float drop, out ColliderCastHit hit))
            return false;

        Vector3 groundPosition = position + (Vector3.down * drop);
        if (!IsGround(groundPosition, hit, out Vector3 groundNormal))
            return false;

        if (drop > 0F)
        {
            position.y -= drop;
            AddCameraStepOffset(-drop);
        }

        GroundNormal = groundNormal;

        return true;
    }

    /// <summary>
    /// Moves the player vertically by verticalVelocity
    /// </summary>
    public bool VerticalMove(ref Vector3 position, ref float verticalVelocity)
    {
        Vector3 displacement = Vector3.up * (verticalVelocity * Time.deltaTime);

        for (int i = 0; i < MaxCollisionBounces; ++i)
        {
            float length = displacement.magnitude;
            if (length < 1e-5F)
                break;

            Vector3 direction = displacement / length;

            bool blocked = SweepMove(position, direction, length, out float travel, out ColliderCastHit hit);
            position += direction * travel;

            if (!blocked)
                break;

            // Landed?
            if (IsGround(position, hit, out Vector3 groundNormal))
            {
                GroundNormal     = groundNormal;
                verticalVelocity = 0F;
                return true;
            }

            // Hit a ceiling while moving up, stop rising
            if (hit.SurfaceNormal.y < 0F && verticalVelocity > 0F)
                verticalVelocity = 0F;

            // Slide down anything else
            displacement = Vector3.ProjectOnPlane(direction * (length - travel), hit.SurfaceNormal);
        }

        return false;
    }

    /// <summary>
    /// Pushes the player out of any geometry they are inside of.
    /// </summary>
    void Depenetrate()
    {
        Vector3 position = transform.position;

        for (int i = 0; i < MaxDepenetrationIterations; ++i)
        {
            ColliderDistanceInput distanceInput = new ColliderDistanceInput(capsuleCollider, 0F, new RigidTransform(quaternion.identity, position));

            if (!physicsWorld.CalculateDistance(distanceInput, out DistanceHit hit) || hit.Distance >= 0F)
                break;

            position += (Vector3)hit.SurfaceNormal * (CollisionSkinWidth - hit.Distance);
        }

        transform.position = position;
    }

    /// <summary>
    /// Places a teleported player onto the ground beneath them.
    /// </summary>
    bool TrySpawnSnap()
    {
        Vector3 start = transform.position + (Vector3.up * StepOffset);

        if (SweepMove(start, Vector3.down, StepOffset * 2F, out float drop, out _))
        {
            transform.position = start + (Vector3.down * drop);
            spawnSnapPending = false;
            return true;
        }

        // The map may not be in the physics world yet. Wait a little, then let the player fall.
        spawnSnapTimer += Time.deltaTime;
        if (spawnSnapTimer < SpawnSnapTimeout)
            return false;

        spawnSnapPending = false;
        return true;
    }

    /// <summary>
    /// Offsets the camera against a sudden height change, so it can be smoothed back.
    /// </summary>
    void AddCameraStepOffset(float heightChange)
    {
        if (!GameManager.Instance.Tweaks.DoSmoothStepping || Mathf.Abs(heightChange) < StepSmoothMinHeight)
            return;

        cameraStepOffset = Mathf.Clamp(cameraStepOffset - heightChange, -StepOffset * 2F, StepOffset * 2F);
    }

    /// <summary>
    /// Moves the camera step offset back toward zero, and applies it.
    /// </summary>
    void UpdateCameraStepOffset()
    {
        cameraStepOffset = Mathf.MoveTowards(cameraStepOffset, 0F, StepSmoothSpeed * Time.deltaTime);
        Camera.transform.localPosition = cameraBaseLocalPosition + (Vector3.up * cameraStepOffset);
    }

    /// <summary>
    /// If a surface is shallow enough to walk on.
    /// </summary>
    public bool IsWalkable(Vector3 normal) =>
        Vector3.Angle(normal, Vector3.up) <= MaxSlopeAngle;

    /// <summary>
    /// Check if a downward sweep hit is ground the player can stand on.
    /// </summary>
    bool IsGround(Vector3 position, ColliderCastHit hit, out Vector3 groundNormal)
    {
        groundNormal = hit.SurfaceNormal;

        if (IsWalkable(groundNormal))
            return true;

        // Horizontal direction from the contact toward the middle of the capsule
        Vector3 contact = hit.Position;
        Vector3 toAxis  = new Vector3(position.x - contact.x, 0F, position.z - contact.z);

        if (toAxis.sqrMagnitude < 1e-8F)
            return false;

        toAxis.Normalize();

        const float probeNudge  = 0.02F;
        const float probeHeight = 0.05F;

        Vector3 inside  = contact + (toAxis * probeNudge);
        Vector3 outside = contact - (toAxis * probeNudge);

        // Resting in a crease or on bumpy ground, the surface under us is walkable
        if (RaycastWorld(inside + (Vector3.up * probeHeight), inside + (Vector3.down * probeHeight), out Unity.Physics.RaycastHit insideHit) && IsWalkable(insideHit.SurfaceNormal))
        {
            groundNormal = insideHit.SurfaceNormal;
            return true;
        }

        // Perched on the lip of a walkable surface, such as just after stepping up onto a step.
        // That's only ground if it's a step, the floor on our side of the edge has to be within step height. Otherwise it's a ledge we slide off.
        if (!RaycastWorld(outside + (Vector3.up * probeHeight), outside + (Vector3.down * probeHeight), out Unity.Physics.RaycastHit topHit) || !IsWalkable(topHit.SurfaceNormal))
            return false;

        if (!RaycastWorld(inside + (Vector3.up * probeHeight), inside + (Vector3.down * (StepOffset + probeHeight)), out Unity.Physics.RaycastHit lowerHit) || !IsWalkable(lowerHit.SurfaceNormal))
            return false;

        groundNormal = topHit.SurfaceNormal;
        return true;
    }

    /// <summary>
    /// Creates an unmanaged capsule collider matching player height & radius.
    /// </summary>
    void CreateCollider()
    {
        float innerHeight = Mathf.Max(0.1f, CharacterHeight - (CharacterRadius * 2f));

        CapsuleGeometry geometry = new CapsuleGeometry
        {
            Vertex0 = new float3(0f, CharacterRadius, 0f),
            Vertex1 = new float3(0f, CharacterRadius + innerHeight, 0f),
            Radius  = CharacterRadius
        };

        capsuleCollider = Unity.Physics.CapsuleCollider.Create(geometry, CreateCollisionFilter());
    }

    /// <summary>
    /// Creates the collision filter used by the player for all queries
    /// </summary>
    CollisionFilter CreateCollisionFilter() => new CollisionFilter
    {
        BelongsTo    = PhysicsColliderGroup,
        CollidesWith = PhysicsCollisionGroup,
        GroupIndex   = 0
    };

    /// <summary>
    /// Sweeps the player capsule through the world from origin by displacement.
    /// </summary>
    unsafe bool SweepCapsule(Vector3 origin, Vector3 displacement, out ColliderCastHit closestHit)
    {
        closestHit = default;

        if (!hasPhysicsWorld || displacement.sqrMagnitude < 1e-12F)
            return false;

        ColliderCastInput castInput = new ColliderCastInput
        {
            Collider    = (Unity.Physics.Collider*)capsuleCollider.GetUnsafePtr(),
            Orientation = quaternion.identity,
            Start       = origin,
            End         = origin + displacement
        };

        NativeList<ColliderCastHit> hits = new NativeList<ColliderCastHit>(Allocator.Temp);

        bool found = false;
        float closestFraction = float.MaxValue;
        Vector3 direction = displacement.normalized;

        if (physicsWorld.CastCollider(castInput, ref hits))
        {
            for (int i = 0; i < hits.Length; ++i)
            {
                // Ignore surfaces we're moving away from, or along. The tolerance matters: after sliding along a surface,
                // rounding can leave us moving very slightly into it, which would block us for no reason.
                if (Vector3.Dot(hits[i].SurfaceNormal, direction) > -1e-3F)
                    continue;

                if (hits[i].Fraction < closestFraction)
                {
                    closestFraction = hits[i].Fraction;
                    closestHit      = hits[i];
                    found           = true;
                }
            }
        }

        hits.Dispose();

        return found;
    }

    /// <summary>
    /// Sweeps the player capsule from origin along direction to distance
    /// </summary>
    bool SweepMove(Vector3 origin, Vector3 direction, float distance, out float travel, out ColliderCastHit hit)
    {
        float castDistance = distance + CollisionSkinWidth;

        if (!SweepCapsule(origin, direction * castDistance, out hit))
        {
            travel = distance;
            return false;
        }

        travel = Mathf.Clamp((hit.Fraction * castDistance) - CollisionSkinWidth, 0F, distance);
        return true;
    }

    /// <summary>
    /// Casts a ray through the world using the player collision filter.
    /// </summary>
    bool RaycastWorld(Vector3 start, Vector3 end, out Unity.Physics.RaycastHit hit)
    {
        hit = default;

        if (!hasPhysicsWorld)
            return false;

        return physicsWorld.CastRay(new RaycastInput
        {
            Start  = start,
            End    = end,
            Filter = CreateCollisionFilter()
        }, out hit);
    }

    /// <summary>
    /// Gets the ECS physics world, making sure it is not being written to by physics jobs.
    /// </summary>
    bool TryGetPhysicsWorld(out PhysicsWorld world)
    {
        world = default;

        World defaultWorld = World.DefaultGameObjectInjectionWorld;
        if (defaultWorld == null || !defaultWorld.IsCreated)
            return false;

        // Create the query once, and keep it
        if (!physicsWorldQueryCreated)
        {
            physicsWorldQuery = defaultWorld.EntityManager.CreateEntityQuery(typeof(PhysicsWorldSingleton));
            physicsWorldQueryCreated = true;
        }

        if (!physicsWorldQuery.HasSingleton<PhysicsWorldSingleton>())
            return false;

        // Wait for any physics jobs using the world to finish before we read it
        physicsWorldQuery.CompleteDependency();

        world = physicsWorldQuery.GetSingleton<PhysicsWorldSingleton>().PhysicsWorld;
        return true;
    }
}
