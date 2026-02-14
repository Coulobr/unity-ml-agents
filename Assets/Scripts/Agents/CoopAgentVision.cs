using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>
/// Vision-based Cooperative Agent using ray perception, NavMesh navigation, and communication.
/// Observation Space: ~35 values (local perception, no global knowledge)
/// Action Space: 3 discrete branches (movement, rotation, communication)
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CoopAgentVision : Agent
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 200f;
    [SerializeField] private float navMeshSampleDistance = 1f;

    [Header("References")]
    [SerializeField] private PuzzleEnvironmentVision environment;
    [SerializeField] private CoopAgentVision otherAgent;

    [Header("Collision")]
    [SerializeField] private float collisionPenalty = 0.3f;
    [SerializeField] private float collisionCooldown = 0.5f;
    private float lastCollisionTime = -999f;

    [Header("Communication")]
    [SerializeField] private float communicationReward = 0.05f;
    
    // Communication message types
    public enum AgentMessage
    {
        None = 0,
        GoingToPlate1 = 1,
        GoingToPlate2 = 2,
        OnPlate = 3,
        GoingToGoal = 4,
        NeedHelp = 5
    }

    // Component references
    private Rigidbody rb;
    private NavMeshPath navPath;
    private int currentPathIndex;

    // Agent identification
    [HideInInspector] public int agentId;

    // Communication state
    private AgentMessage currentMessage = AgentMessage.None;
    private AgentMessage receivedMessage = AgentMessage.None;
    private AgentMessage lastSentMessage = AgentMessage.None;

    // Memory for partial observability (remembers last known positions)
    private Vector3 lastKnownPlate1Pos;
    private Vector3 lastKnownPlate2Pos;
    private Vector3 lastKnownGoalPos;
    private Vector3 lastKnownDoorPos;
    private float plate1MemoryConfidence = 0f;
    private float plate2MemoryConfidence = 0f;
    private float goalMemoryConfidence = 0f;
    private float doorMemoryConfidence = 0f;
    private const float memoryDecayRate = 0.02f; // Per step

    // Visibility flags (updated by ray sensors)
    private bool canSeePlate1;
    private bool canSeePlate2;
    private bool canSeeGoal;
    private bool canSeeDoor;
    private bool canSeePartner;

    // NavMesh navigation target
    private Vector3 currentNavTarget;
    private bool hasNavTarget;

    /// <summary>
    /// Called once when the agent is first enabled.
    /// </summary>
    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError($"CoopAgentVision {name}: Missing Rigidbody component!");
        }

        // Lock rotation on X and Z axes
        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        navPath = new NavMeshPath();
    }

    /// <summary>
    /// Called at the start of each episode.
    /// </summary>
    public override void OnEpisodeBegin()
    {
        // Reset velocity
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Reset communication
        currentMessage = AgentMessage.None;
        receivedMessage = AgentMessage.None;
        lastSentMessage = AgentMessage.None;

        // Reset memory
        ResetMemory();

        // Reset navigation
        hasNavTarget = false;
        currentPathIndex = 0;
    }

    /// <summary>
    /// Resets the agent's memory of object positions.
    /// </summary>
    private void ResetMemory()
    {
        lastKnownPlate1Pos = Vector3.zero;
        lastKnownPlate2Pos = Vector3.zero;
        lastKnownGoalPos = Vector3.zero;
        lastKnownDoorPos = Vector3.zero;
        plate1MemoryConfidence = 0f;
        plate2MemoryConfidence = 0f;
        goalMemoryConfidence = 0f;
        doorMemoryConfidence = 0f;
    }

    /// <summary>
    /// Collects observations for the neural network.
    /// Ray perception sensors add their own observations automatically.
    /// This method adds: own state, partner info, communication, memory, visibility flags
    /// </summary>
    public override void CollectObservations(VectorSensor sensor)
    {
        if (environment == null)
        {
            // Add dummy observations
            for (int i = 0; i < 35; i++)
            {
                sensor.AddObservation(0f);
            }
            return;
        }

        // === OWN STATE (7 values) ===
        // 1. Normalized position (3)
        Vector3 normalizedPos = environment.NormalizePosition(transform.localPosition);
        sensor.AddObservation(normalizedPos);

        // 2. Normalized velocity (3)
        Vector3 velocity = rb != null ? rb.linearVelocity : Vector3.zero;
        sensor.AddObservation(velocity / moveSpeed);

        // 3. Own facing direction Y angle normalized to [-1, 1] (1)
        float facingAngle = transform.eulerAngles.y / 180f - 1f;
        sensor.AddObservation(facingAngle);

        // === PARTNER INFO (7 values) ===
        if (otherAgent != null)
        {
            // 4. Partner relative position (3) - only if visible
            Vector3 relativePos = otherAgent.transform.localPosition - transform.localPosition;
            if (canSeePartner)
            {
                sensor.AddObservation(environment.NormalizePosition(relativePos));
            }
            else
            {
                sensor.AddObservation(Vector3.zero);
            }

            // 5. Partner velocity (3) - only if visible
            Rigidbody partnerRb = otherAgent.GetComponent<Rigidbody>();
            if (canSeePartner && partnerRb != null)
            {
                sensor.AddObservation(partnerRb.linearVelocity / moveSpeed);
            }
            else
            {
                sensor.AddObservation(Vector3.zero);
            }

            // 6. Partner facing direction (1) - only if visible
            if (canSeePartner)
            {
                float partnerFacing = otherAgent.transform.eulerAngles.y / 180f - 1f;
                sensor.AddObservation(partnerFacing);
            }
            else
            {
                sensor.AddObservation(0f);
            }
        }
        else
        {
            sensor.AddObservation(Vector3.zero); // relative pos
            sensor.AddObservation(Vector3.zero); // velocity
            sensor.AddObservation(0f);           // facing
        }

        // === COMMUNICATION (6 values - one-hot encoded received message) ===
        for (int i = 0; i < 6; i++)
        {
            sensor.AddObservation((int)receivedMessage == i ? 1f : 0f);
        }

        // === VISIBILITY FLAGS (5 values) ===
        sensor.AddObservation(canSeePlate1 ? 1f : 0f);
        sensor.AddObservation(canSeePlate2 ? 1f : 0f);
        sensor.AddObservation(canSeeGoal ? 1f : 0f);
        sensor.AddObservation(canSeeDoor ? 1f : 0f);
        sensor.AddObservation(canSeePartner ? 1f : 0f);

        // === MEMORY WITH CONFIDENCE (8 values) ===
        // Plate 1 memory (direction + confidence)
        if (plate1MemoryConfidence > 0.1f)
        {
            Vector3 memDir1 = (lastKnownPlate1Pos - transform.localPosition).normalized;
            sensor.AddObservation(new Vector2(memDir1.x, memDir1.z));
        }
        else
        {
            sensor.AddObservation(Vector2.zero);
        }
        sensor.AddObservation(plate1MemoryConfidence);

        // Plate 2 memory (direction + confidence)
        if (plate2MemoryConfidence > 0.1f)
        {
            Vector3 memDir2 = (lastKnownPlate2Pos - transform.localPosition).normalized;
            sensor.AddObservation(new Vector2(memDir2.x, memDir2.z));
        }
        else
        {
            sensor.AddObservation(Vector2.zero);
        }
        sensor.AddObservation(plate2MemoryConfidence);

        // === ENVIRONMENT STATE (2 values) ===
        // These come from plate detection, not omniscient knowledge
        sensor.AddObservation(environment.IsPlate1Active ? 1f : 0f);
        sensor.AddObservation(environment.IsPlate2Active ? 1f : 0f);

        // Total: 7 + 7 + 6 + 5 + 8 + 2 = 35 values
        // Ray sensors add additional observations automatically (~75-105 values depending on config)
    }

    /// <summary>
    /// Receives actions from the neural network.
    /// Branch 0: Movement (0=none, 1=forward, 2=backward)
    /// Branch 1: Rotation (0=none, 1=left, 2=right)
    /// Branch 2: Communication (0=none, 1=GoingToPlate1, 2=GoingToPlate2, 3=OnPlate, 4=GoingToGoal, 5=NeedHelp)
    /// </summary>
    public override void OnActionReceived(ActionBuffers actions)
    {
        if (rb == null) return;

        // Get discrete actions
        int moveAction = actions.DiscreteActions[0];
        int rotateAction = actions.DiscreteActions[1];
        int commAction = actions.DiscreteActions[2];

        // === MOVEMENT ===
        float moveInput = 0f;
        if (moveAction == 1) moveInput = 1f;
        else if (moveAction == 2) moveInput = -1f;

        // === ROTATION ===
        float rotateInput = 0f;
        if (rotateAction == 1) rotateInput = -1f;
        else if (rotateAction == 2) rotateInput = 1f;

        // Apply movement
        Vector3 moveDirection = transform.forward * moveInput * moveSpeed;
        rb.linearVelocity = new Vector3(moveDirection.x, rb.linearVelocity.y, moveDirection.z);

        // Apply rotation
        transform.Rotate(0f, rotateInput * rotationSpeed * Time.fixedDeltaTime, 0f);

        // === COMMUNICATION ===
        AgentMessage newMessage = (AgentMessage)commAction;
        if (newMessage != currentMessage)
        {
            currentMessage = newMessage;
            BroadcastMessage();
        }

        // Decay memory each step
        DecayMemory();
    }

    /// <summary>
    /// Broadcasts current message to partner agent.
    /// </summary>
    private void BroadcastMessage()
    {
        if (otherAgent != null && currentMessage != AgentMessage.None)
        {
            otherAgent.ReceiveMessage(currentMessage);

            // Reward for meaningful communication (message matches action)
            if (IsCommunicationCoherent())
            {
                AddReward(communicationReward);
            }
        }

        lastSentMessage = currentMessage;
    }

    /// <summary>
    /// Checks if communication matches agent's actual behavior.
    /// </summary>
    private bool IsCommunicationCoherent()
    {
        switch (currentMessage)
        {
            case AgentMessage.OnPlate:
                return environment.IsAgentOnPlate(this);
            case AgentMessage.GoingToGoal:
                return environment.IsDoorOpen;
            default:
                return true;
        }
    }

    /// <summary>
    /// Receives a message from partner agent.
    /// </summary>
    public void ReceiveMessage(AgentMessage message)
    {
        receivedMessage = message;
    }

    /// <summary>
    /// Decays memory confidence over time.
    /// </summary>
    private void DecayMemory()
    {
        plate1MemoryConfidence = Mathf.Max(0f, plate1MemoryConfidence - memoryDecayRate);
        plate2MemoryConfidence = Mathf.Max(0f, plate2MemoryConfidence - memoryDecayRate);
        goalMemoryConfidence = Mathf.Max(0f, goalMemoryConfidence - memoryDecayRate);
        doorMemoryConfidence = Mathf.Max(0f, doorMemoryConfidence - memoryDecayRate);
    }

    /// <summary>
    /// Called by RayPerceptionSensor callback or custom detection to update visibility.
    /// </summary>
    public void UpdateVisibility(string tag, Vector3 position, bool visible)
    {
        switch (tag)
        {
            case "PressurePlate1":
                canSeePlate1 = visible;
                if (visible)
                {
                    lastKnownPlate1Pos = position;
                    plate1MemoryConfidence = 1f;
                }
                break;
            case "PressurePlate2":
                canSeePlate2 = visible;
                if (visible)
                {
                    lastKnownPlate2Pos = position;
                    plate2MemoryConfidence = 1f;
                }
                break;
            case "Goal":
                canSeeGoal = visible;
                if (visible)
                {
                    lastKnownGoalPos = position;
                    goalMemoryConfidence = 1f;
                }
                break;
            case "Door":
                canSeeDoor = visible;
                if (visible)
                {
                    lastKnownDoorPos = position;
                    doorMemoryConfidence = 1f;
                }
                break;
            case "Agent":
                canSeePartner = visible;
                break;
        }
    }

    /// <summary>
    /// Computes a NavMesh path to the target position.
    /// Returns the next waypoint to move toward.
    /// </summary>
    public Vector3 GetNavMeshDirection(Vector3 targetPosition)
    {
        NavMeshHit hit;
        Vector3 sourcePos = transform.position;

        // Sample positions on NavMesh
        if (!NavMesh.SamplePosition(sourcePos, out hit, navMeshSampleDistance, NavMesh.AllAreas))
        {
            return (targetPosition - sourcePos).normalized;
        }
        sourcePos = hit.position;

        if (!NavMesh.SamplePosition(targetPosition, out hit, navMeshSampleDistance, NavMesh.AllAreas))
        {
            return (targetPosition - sourcePos).normalized;
        }
        Vector3 targetOnMesh = hit.position;

        // Calculate path
        if (NavMesh.CalculatePath(sourcePos, targetOnMesh, NavMesh.AllAreas, navPath))
        {
            if (navPath.corners.Length > 1)
            {
                // Return direction to next corner
                Vector3 nextCorner = navPath.corners[1];
                return (nextCorner - transform.position).normalized;
            }
        }

        // Fallback: direct path
        return (targetPosition - transform.position).normalized;
    }

    /// <summary>
    /// Manual control for testing.
    /// </summary>
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var discreteActions = actionsOut.DiscreteActions;
        var keyboard = Keyboard.current;

        if (keyboard == null)
        {
            discreteActions[0] = 0;
            discreteActions[1] = 0;
            discreteActions[2] = 0;
            return;
        }

        // Movement
        discreteActions[0] = 0;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            discreteActions[0] = 1;
        else if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            discreteActions[0] = 2;

        // Rotation
        discreteActions[1] = 0;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            discreteActions[1] = 1;
        else if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            discreteActions[1] = 2;

        // Communication (number keys 1-5)
        discreteActions[2] = 0;
        if (keyboard.digit1Key.isPressed) discreteActions[2] = 1;
        else if (keyboard.digit2Key.isPressed) discreteActions[2] = 2;
        else if (keyboard.digit3Key.isPressed) discreteActions[2] = 3;
        else if (keyboard.digit4Key.isPressed) discreteActions[2] = 4;
        else if (keyboard.digit5Key.isPressed) discreteActions[2] = 5;
    }

    /// <summary>
    /// Called by environment to set references.
    /// </summary>
    public void SetReferences(PuzzleEnvironmentVision env, CoopAgentVision other, int id)
    {
        environment = env;
        otherAgent = other;
        agentId = id;
    }

    public void AddRewardExternal(float reward) => AddReward(reward);
    public void EndEpisodeExternal() => EndEpisode();
    public AgentMessage GetCurrentMessage() => currentMessage;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("FallZone"))
        {
            environment?.OnAgentFell(this);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
        {
            if (Time.time - lastCollisionTime > collisionCooldown)
            {
                AddReward(-collisionPenalty);
                lastCollisionTime = Time.time;
            }
        }
    }

#if UNITY_EDITOR
    [Header("Debug Visualization")]
    [SerializeField] private bool showRaycastDebug = true;
    [SerializeField] private bool showMemoryDebug = true;
    [SerializeField] private bool showNavPathDebug = true;
    [SerializeField] private bool showVelocityDebug = true;

    private void OnDrawGizmosSelected()
    {
        // Draw forward direction
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 2f);

        if (!Application.isPlaying) return;

        // Draw velocity vector
        if (showVelocityDebug && rb != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawRay(transform.position + Vector3.up * 0.5f, rb.linearVelocity);
            
            // Speed indicator
            float speed = rb.linearVelocity.magnitude;
            Gizmos.color = speed > moveSpeed * 0.5f ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f + rb.linearVelocity, 0.1f);
        }

        // Draw NavMesh path
        if (showNavPathDebug && navPath != null && navPath.corners.Length > 1)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < navPath.corners.Length - 1; i++)
            {
                Gizmos.DrawLine(navPath.corners[i] + Vector3.up * 0.2f, 
                               navPath.corners[i + 1] + Vector3.up * 0.2f);
                Gizmos.DrawWireSphere(navPath.corners[i] + Vector3.up * 0.2f, 0.15f);
            }
            Gizmos.DrawWireSphere(navPath.corners[navPath.corners.Length - 1] + Vector3.up * 0.2f, 0.25f);
        }

        // Draw memory targets with confidence
        if (showMemoryDebug)
        {
            // Plate 1 memory
            if (plate1MemoryConfidence > 0.1f)
            {
                Gizmos.color = new Color(0, 1, 0, plate1MemoryConfidence * 0.8f);
                Gizmos.DrawLine(transform.position + Vector3.up * 0.3f, lastKnownPlate1Pos + Vector3.up * 0.3f);
                Gizmos.DrawWireSphere(lastKnownPlate1Pos + Vector3.up * 0.3f, 0.3f * plate1MemoryConfidence);
            }

            // Plate 2 memory
            if (plate2MemoryConfidence > 0.1f)
            {
                Gizmos.color = new Color(0, 0, 1, plate2MemoryConfidence * 0.8f);
                Gizmos.DrawLine(transform.position + Vector3.up * 0.3f, lastKnownPlate2Pos + Vector3.up * 0.3f);
                Gizmos.DrawWireSphere(lastKnownPlate2Pos + Vector3.up * 0.3f, 0.3f * plate2MemoryConfidence);
            }

            // Goal memory
            if (goalMemoryConfidence > 0.1f)
            {
                Gizmos.color = new Color(1, 0.84f, 0, goalMemoryConfidence * 0.8f);
                Gizmos.DrawLine(transform.position + Vector3.up * 0.3f, lastKnownGoalPos + Vector3.up * 0.3f);
                Gizmos.DrawWireSphere(lastKnownGoalPos + Vector3.up * 0.3f, 0.3f * goalMemoryConfidence);
            }

            // Door memory
            if (doorMemoryConfidence > 0.1f)
            {
                Gizmos.color = new Color(0.6f, 0.3f, 0.1f, doorMemoryConfidence * 0.8f);
                Gizmos.DrawLine(transform.position + Vector3.up * 0.3f, lastKnownDoorPos + Vector3.up * 0.3f);
                Gizmos.DrawWireSphere(lastKnownDoorPos + Vector3.up * 0.3f, 0.3f * doorMemoryConfidence);
            }
        }

        // Draw visibility indicators
        DrawVisibilityIndicators();

        // Draw communication state
        DrawCommunicationState();
    }

    private void DrawVisibilityIndicators()
    {
        float indicatorRadius = 0.15f;
        float indicatorHeight = 2.2f;
        float spacing = 0.4f;

        Vector3 basePos = transform.position + Vector3.up * indicatorHeight;

        // Visibility dots above agent
        // Plate 1
        Gizmos.color = canSeePlate1 ? Color.green : new Color(0.3f, 0.3f, 0.3f, 0.5f);
        Gizmos.DrawSphere(basePos + transform.right * -spacing * 2, indicatorRadius);

        // Plate 2
        Gizmos.color = canSeePlate2 ? Color.blue : new Color(0.3f, 0.3f, 0.3f, 0.5f);
        Gizmos.DrawSphere(basePos + transform.right * -spacing, indicatorRadius);

        // Door
        Gizmos.color = canSeeDoor ? new Color(0.6f, 0.3f, 0.1f) : new Color(0.3f, 0.3f, 0.3f, 0.5f);
        Gizmos.DrawSphere(basePos, indicatorRadius);

        // Goal
        Gizmos.color = canSeeGoal ? new Color(1f, 0.84f, 0f) : new Color(0.3f, 0.3f, 0.3f, 0.5f);
        Gizmos.DrawSphere(basePos + transform.right * spacing, indicatorRadius);

        // Partner
        Gizmos.color = canSeePartner ? Color.magenta : new Color(0.3f, 0.3f, 0.3f, 0.5f);
        Gizmos.DrawSphere(basePos + transform.right * spacing * 2, indicatorRadius);
    }

    private void DrawCommunicationState()
    {
        if (currentMessage == AgentMessage.None) return;

        Vector3 bubblePos = transform.position + Vector3.up * 2.8f;
        
        // Draw message bubble
        Color msgColor = GetMessageGizmoColor(currentMessage);
        Gizmos.color = msgColor;
        Gizmos.DrawWireSphere(bubblePos, 0.35f);

        // Draw connecting line
        Gizmos.color = new Color(msgColor.r, msgColor.g, msgColor.b, 0.5f);
        Gizmos.DrawLine(transform.position + Vector3.up * 1.5f, bubblePos - Vector3.up * 0.35f);

        // Draw message icon indicator
        Gizmos.color = msgColor;
        switch (currentMessage)
        {
            case AgentMessage.GoingToPlate1:
            case AgentMessage.GoingToPlate2:
                // Arrow pointing forward
                Gizmos.DrawRay(bubblePos, transform.forward * 0.3f);
                break;
            case AgentMessage.OnPlate:
                // Checkmark-like
                Gizmos.DrawSphere(bubblePos, 0.15f);
                break;
            case AgentMessage.GoingToGoal:
                // Star-like
                for (int i = 0; i < 4; i++)
                {
                    float angle = i * 90f * Mathf.Deg2Rad;
                    Vector3 dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    Gizmos.DrawRay(bubblePos, dir * 0.25f);
                }
                break;
            case AgentMessage.NeedHelp:
                // Exclamation
                Gizmos.DrawLine(bubblePos + Vector3.up * 0.15f, bubblePos - Vector3.up * 0.1f);
                Gizmos.DrawSphere(bubblePos - Vector3.up * 0.2f, 0.05f);
                break;
        }
    }

    private Color GetMessageGizmoColor(AgentMessage message)
    {
        switch (message)
        {
            case AgentMessage.GoingToPlate1: return Color.green;
            case AgentMessage.GoingToPlate2: return Color.blue;
            case AgentMessage.OnPlate: return Color.cyan;
            case AgentMessage.GoingToGoal: return new Color(1f, 0.84f, 0f);
            case AgentMessage.NeedHelp: return Color.red;
            default: return Color.gray;
        }
    }
#endif
}