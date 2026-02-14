using UnityEngine;
using UnityEngine.AI;
using Unity.MLAgents;
using System.Collections.Generic;
using Unity.AI.Navigation;

/// <summary>
/// Vision-based puzzle environment with NavMesh support and communication rewards.
/// </summary>
public class PuzzleEnvironmentVision : MonoBehaviour
{
    [Header("Arena Settings")]
    [SerializeField] private Vector3 arenaSize = new Vector3(15f, 1f, 15f);
    [SerializeField] private float spawnHeight = 0.5f;

    [Header("Agent References")]
    [SerializeField] private CoopAgentVision agent1;
    [SerializeField] private CoopAgentVision agent2;

    [Header("Puzzle Element References")]
    [SerializeField] private PressurePlate pressurePlate1;
    [SerializeField] private PressurePlate pressurePlate2;
    [SerializeField] private Door door;
    [SerializeField] private Goal goal;
    [SerializeField] private NavMeshSurface navMeshSurface;

    [Header("Spawn Points")]
    [SerializeField] private Transform[] agent1SpawnPoints;
    [SerializeField] private Transform[] agent2SpawnPoints;

    [Header("Episode Settings")]
    [SerializeField] private int maxStepsPerEpisode = 15000;
    [SerializeField] private float cooperationHoldDuration = 0.5f;

    [Header("Reward Settings")]
    [SerializeField] private float bothPlatesActiveReward = 2f;
    [SerializeField] private float reachOwnPlateReward = 1.5f;
    [SerializeField] private float bothPlatesHeldReward = 3.0f;
    [SerializeField] private float doorOpenReward = 8f;
    [SerializeField] private float goalReachedReward = 15.0f;
    [SerializeField] private float timePenalty = -0.0001f;
    [SerializeField] private float timeoutPenalty = -0.5f;
    [SerializeField] private float plateProgressRewardK = 5.0f;
    [SerializeField] private float goalProgressRewardK = 8.0f;
    [SerializeField] private float explorationReward = 0.01f;
    [SerializeField] private float communicationCoordinationReward = 0.2f;
    [SerializeField] private float secondActivatorStayPenaltyPerSecond = -1.0f;
    [SerializeField] private float firstActivatorLeavePenalty = -3.0f;
    [SerializeField] private float secondActivatorLeaveReward = 4.0f;
    [SerializeField] private float secondActivatorReturnPenalty = -5.0f;

    [Header("Domain Randomization")]
    [SerializeField] private bool randomizePuzzleElements = true;
    [SerializeField] private float plateMinSeparation = 4f;
    [SerializeField] private float elementMargin = 2f;
    [SerializeField] private float plateMinDistanceFromGoal = 5f;

    [Header("Debug Visualization")]
    [SerializeField] private bool showDebugGizmos = true;
    [SerializeField] private bool showExplorationGrid = true;
    [SerializeField] private bool showDistanceShaping = true;
    [SerializeField] private bool showCommunication = true;
    [SerializeField] private bool showCooperationState = true;
    [SerializeField] private bool showEpisodeStats = true;
    [SerializeField] private bool showNavMeshPaths = true;

    // State tracking
    private int currentStep;
    private float cooperationTimer;
    private bool bothPlatesHeldRewardGiven;
    private bool doorOpenRewardGiven;
    private bool agent1ReachedPlate;
    private bool agent2ReachedPlate;
    private bool wasBothActive;
    private int lastActivator = 0;
    private int firstActivator = 0;
    private int firstActivatorPlate = 0; // 1 or 2
    private int lastActivatorPlate = 0; // 1 or 2
    private bool secondActivatorLeftToSearch = false;
    private bool doorOpenedThisEpisode = false;
    private float plate1HoldTime = 0f;
    private float plate2HoldTime = 0f;
    private bool platesRandomizedThisEpisode = false;

    // Distance tracking
    private float lastDistToPlate1 = -1f;
    private float lastDistToPlate2 = -1f;
    private float lastDistToGoalAgent1 = -1f;
    private float lastDistToGoalAgent2 = -1f;

    // Exploration tracking (for curiosity-like rewards)
    private HashSet<Vector2Int> agent1VisitedCells = new HashSet<Vector2Int>();
    private HashSet<Vector2Int> agent2VisitedCells = new HashSet<Vector2Int>();
    private const float cellSize = 1f;

    // Store initial positions
    private Vector3 initialPlate1Pos;
    private Vector3 initialPlate2Pos;
    private Vector3 initialDoorPos;
    private Vector3 initialGoalPos;

    // Debug statistics
    private int totalEpisodes = 0;
    private int successfulEpisodes = 0;
    private float cumulativeRewardAgent1 = 0f;
    private float cumulativeRewardAgent2 = 0f;
    private float episodeStartTime;
    private List<float> recentEpisodeLengths = new List<float>();
    private const int maxRecentEpisodes = 20;

    // Public state accessors
    public bool IsPlate1Active => pressurePlate1 != null && pressurePlate1.IsActive;
    public bool IsPlate2Active => pressurePlate2 != null && pressurePlate2.IsActive;
    public bool IsDoorOpen => door != null && door.IsOpen;
    public bool IsGoalAccessible => IsDoorOpen;

    private List<CoopAgentVision> agents = new List<CoopAgentVision>();

    private void Start()
    {
        StoreInitialPositions();
        InitializeEnvironment();
        episodeStartTime = Time.time;
    }

    private void StoreInitialPositions()
    {
        if (door != null) initialDoorPos = door.transform.localPosition;
        if (goal != null) initialGoalPos = goal.transform.localPosition;
    }

    private void InitializeEnvironment()
    {
        agents.Clear();
        if (agent1 != null) agents.Add(agent1);
        if (agent2 != null) agents.Add(agent2);

        if (agent1 != null && agent2 != null)
        {
            agent1.SetReferences(this, agent2, 1);
            agent2.SetReferences(this, agent1, 2);
        }

        // Subscribe to events
        if (pressurePlate1 != null) pressurePlate1.OnStateChanged += OnPlate1StateChanged;
        if (pressurePlate2 != null) pressurePlate2.OnStateChanged += OnPlate2StateChanged;
        if (goal != null) goal.OnGoalReached += OnGoalReached;

        ResetEnvironment();
    }

    private void OnDestroy()
    {
        if (pressurePlate1 != null) pressurePlate1.OnStateChanged -= OnPlate1StateChanged;
        if (pressurePlate2 != null) pressurePlate2.OnStateChanged -= OnPlate2StateChanged;
        if (goal != null) goal.OnGoalReached -= OnGoalReached;
    }

    private void FixedUpdate()
    {
        currentStep++;

        if (currentStep >= maxStepsPerEpisode)
        {
            OnEpisodeTimeout();
            return;
        }

        // Time penalty
        DistributeReward(timePenalty);

        // Cooperation tracking
        UpdateCooperationState();

        // Distance-based shaping
        UpdateDistanceShaping();

        // Exploration rewards
        UpdateExplorationRewards();

        // Communication coordination rewards
        UpdateCommunicationRewards();

        // Plate occupancy timers and role-based penalties/rewards
        UpdatePlateOccupancyAndRoleRewards();

        // Door state
        UpdateDoorState();
    }

    private void UpdatePlateOccupancyAndRoleRewards()
    {
        // Update hold timers
        if (IsPlate1Active)
        {
            plate1HoldTime += Time.fixedDeltaTime;
        }
        else
        {
            plate1HoldTime = 0f;
        }

        if (IsPlate2Active)
        {
            plate2HoldTime += Time.fixedDeltaTime;
        }
        else
        {
            plate2HoldTime = 0f;
        }

        // Penalize second activator for remaining on their plate while door is open
        if (IsDoorOpen)
        {
            if (lastActivator == 1 && IsPlate1Active)
            {
                agent1?.AddRewardExternal(secondActivatorStayPenaltyPerSecond * Time.fixedDeltaTime);
            }
            if (lastActivator == 2 && IsPlate2Active)
            {
                agent2?.AddRewardExternal(secondActivatorStayPenaltyPerSecond * Time.fixedDeltaTime);
            }
        }
    }

    private void UpdateDistanceShaping()
    {
        // Agent 1 -> Plate 1
        if (agent1 != null && pressurePlate1 != null && !agent1ReachedPlate)
        {
            float dist = Vector3.Distance(agent1.transform.position, pressurePlate1.transform.position);
            if (lastDistToPlate1 < 0f) lastDistToPlate1 = dist;
            float delta = lastDistToPlate1 - dist;
            if (Mathf.Abs(delta) > 1e-6f)
            {
                agent1.AddRewardExternal(plateProgressRewardK * delta);
            }
            lastDistToPlate1 = dist;
        }

        // Agent 2 -> Plate 2
        if (agent2 != null && pressurePlate2 != null && !agent2ReachedPlate)
        {
            float dist = Vector3.Distance(agent2.transform.position, pressurePlate2.transform.position);
            if (lastDistToPlate2 < 0f) lastDistToPlate2 = dist;
            float delta = lastDistToPlate2 - dist;
            if (Mathf.Abs(delta) > 1e-6f)
            {
                agent2.AddRewardExternal(plateProgressRewardK * delta);
            }
            lastDistToPlate2 = dist;
        }

        // Goal shaping when door is open
        if (IsDoorOpen && goal != null)
        {
            if (agent1 != null)
            {
                float dist = Vector3.Distance(agent1.transform.position, goal.transform.position);
                if (lastDistToGoalAgent1 < 0f) lastDistToGoalAgent1 = dist;
                float delta = lastDistToGoalAgent1 - dist;
                if (Mathf.Abs(delta) > 1e-6f)
                {
                    agent1.AddRewardExternal(goalProgressRewardK * delta);
                }
                lastDistToGoalAgent1 = dist;
            }

            if (agent2 != null)
            {
                float dist = Vector3.Distance(agent2.transform.position, goal.transform.position);
                if (lastDistToGoalAgent2 < 0f) lastDistToGoalAgent2 = dist;
                float delta = lastDistToGoalAgent2 - dist;
                if (Mathf.Abs(delta) > 1e-6f)
                {
                    agent2.AddRewardExternal(goalProgressRewardK * delta);
                }
                lastDistToGoalAgent2 = dist;
            }
        }
    }

    private void UpdateExplorationRewards()
    {
        // Reward agents for visiting new grid cells
        if (agent1 != null)
        {
            Vector2Int cell1 = GetGridCell(agent1.transform.position);
            if (!agent1VisitedCells.Contains(cell1))
            {
                agent1VisitedCells.Add(cell1);
                agent1.AddRewardExternal(explorationReward);
            }
        }

        if (agent2 != null)
        {
            Vector2Int cell2 = GetGridCell(agent2.transform.position);
            if (!agent2VisitedCells.Contains(cell2))
            {
                agent2VisitedCells.Add(cell2);
                agent2.AddRewardExternal(explorationReward);
            }
        }
    }

    private Vector2Int GetGridCell(Vector3 position)
    {
        return new Vector2Int(
            Mathf.FloorToInt(position.x / cellSize),
            Mathf.FloorToInt(position.z / cellSize)
        );
    }

    private void UpdateCommunicationRewards()
    {
        if (agent1 == null || agent2 == null) return;

        var msg1 = agent1.GetCurrentMessage();
        var msg2 = agent2.GetCurrentMessage();

        // Reward coordinated communication
        // Example: One says "GoingToPlate1", other says "GoingToPlate2" = good coordination
        bool coordinated = false;

        if (msg1 == CoopAgentVision.AgentMessage.GoingToPlate1 && 
            msg2 == CoopAgentVision.AgentMessage.GoingToPlate2)
        {
            coordinated = true;
        }
        else if (msg1 == CoopAgentVision.AgentMessage.GoingToPlate2 && 
                 msg2 == CoopAgentVision.AgentMessage.GoingToPlate1)
        {
            coordinated = true;
        }
        else if (msg1 == CoopAgentVision.AgentMessage.OnPlate && 
                 msg2 == CoopAgentVision.AgentMessage.GoingToGoal && IsDoorOpen)
        {
            coordinated = true;
        }
        else if (msg2 == CoopAgentVision.AgentMessage.OnPlate && 
                 msg1 == CoopAgentVision.AgentMessage.GoingToGoal && IsDoorOpen)
        {
            coordinated = true;
        }

        if (coordinated)
        {
            DistributeReward(communicationCoordinationReward);
        }
    }

    private void UpdateCooperationState()
    {
        bool bothActive = IsPlate1Active && IsPlate2Active;

        if (bothActive)
        {
            cooperationTimer += Time.fixedDeltaTime;

            if (!wasBothActive && cooperationTimer >= 0.2f)
            {
                DistributeReward(bothPlatesActiveReward);
                wasBothActive = true;
            }

            if (!bothPlatesHeldRewardGiven && cooperationTimer >= cooperationHoldDuration)
            {
                DistributeReward(bothPlatesHeldReward);
                bothPlatesHeldRewardGiven = true;
            }
        }
        else
        {
            cooperationTimer = 0f;
            wasBothActive = false;
        }
    }

    private void UpdateDoorState()
    {
        if (door == null) return;
        if (!door.IsOpen)
        {
            if (IsPlate1Active && IsPlate2Active)
            {
                door.Open();

                // Rebake NavMesh when door opens (if using NavMesh)
                if (navMeshSurface != null)
                {
                    navMeshSurface.BuildNavMesh();
                }

                // Give the door-open reward only once per episode
                if (!doorOpenedThisEpisode)
                {
                    DistributeReward(doorOpenReward);
                    doorOpenedThisEpisode = true;
                }
            }
        }
        else
        {
            if (!IsPlate1Active && !IsPlate2Active)
            {
                door.Close();

                // Rebake NavMesh when door closes
                if (navMeshSurface != null)
                {
                    navMeshSurface.BuildNavMesh();
                }

                // Do not reset doorOpenedThisEpisode here so reward is only given once per episode
            }
        }
    }

    private void OnPlate1StateChanged(bool isActive)
    {
        int activator = GetNearestAgentIndex(pressurePlate1 != null ? pressurePlate1.transform.position : transform.position);

        if (isActive)
        {
            // Give reach-plate reward to whichever agent stepped on it (only once per agent)
            if (activator == 1 && !agent1ReachedPlate)
            {
                agent1?.AddRewardExternal(reachOwnPlateReward);
                agent1ReachedPlate = true;
            }
            else if (activator == 2 && !agent2ReachedPlate)
            {
                agent2?.AddRewardExternal(reachOwnPlateReward);
                agent2ReachedPlate = true;
            }

            // If the other plate is not active, this is the first activator
            if (!IsPlate2Active)
            {
                firstActivator = activator;
                firstActivatorPlate = 1;
            }
            else
            {
                // Other plate already active -> this is the second activator
                lastActivator = activator;
                lastActivatorPlate = 1;
                secondActivatorLeftToSearch = false;
            }

            // If door is open and the second activator returns to a plate, penalize
            if (IsDoorOpen && activator != 0 && activator == lastActivator && secondActivatorLeftToSearch)
            {
                if (activator == 1) agent1?.AddRewardExternal(secondActivatorReturnPenalty);
                if (activator == 2) agent2?.AddRewardExternal(secondActivatorReturnPenalty);
                secondActivatorLeftToSearch = false;
            }
        }
        else
        {
            // Plate released: if this was the first activator's plate and they left before goal, penalize
            if (firstActivatorPlate == 1 && firstActivator != 0)
            {
                if (firstActivator == 1) agent1?.AddRewardExternal(firstActivatorLeavePenalty);
                else if (firstActivator == 2) agent2?.AddRewardExternal(firstActivatorLeavePenalty);
                // Clear first activator assignment to avoid repeated penalties
                firstActivator = 0;
                firstActivatorPlate = 0;
            }

            // If this was the second activator's plate and they left while door is open, reward them for searching
            if (lastActivatorPlate == 1 && lastActivator != 0)
            {
                if (IsDoorOpen)
                {
                    if (lastActivator == 1) agent1?.AddRewardExternal(secondActivatorLeaveReward);
                    else if (lastActivator == 2) agent2?.AddRewardExternal(secondActivatorLeaveReward);
                    secondActivatorLeftToSearch = true;
                }
                // Clear lastActivatorPlate so we don't double-handle
                lastActivatorPlate = 0;
            }
        }
    }

    private void OnPlate2StateChanged(bool isActive)
    {
        int activator = GetNearestAgentIndex(pressurePlate2 != null ? pressurePlate2.transform.position : transform.position);

        if (isActive)
        {
            if (activator == 1 && !agent1ReachedPlate)
            {
                agent1?.AddRewardExternal(reachOwnPlateReward);
                agent1ReachedPlate = true;
            }
            else if (activator == 2 && !agent2ReachedPlate)
            {
                agent2?.AddRewardExternal(reachOwnPlateReward);
                agent2ReachedPlate = true;
            }

            if (!IsPlate1Active)
            {
                firstActivator = activator;
                firstActivatorPlate = 2;
            }
            else
            {
                lastActivator = activator;
                lastActivatorPlate = 2;
                secondActivatorLeftToSearch = false;
            }

            if (IsDoorOpen && activator != 0 && activator == lastActivator && secondActivatorLeftToSearch)
            {
                if (activator == 1) agent1?.AddRewardExternal(secondActivatorReturnPenalty);
                if (activator == 2) agent2?.AddRewardExternal(secondActivatorReturnPenalty);
                secondActivatorLeftToSearch = false;
            }
        }
        else
        {
            if (firstActivatorPlate == 2 && firstActivator != 0)
            {
                if (firstActivator == 1) agent1?.AddRewardExternal(firstActivatorLeavePenalty);
                else if (firstActivator == 2) agent2?.AddRewardExternal(firstActivatorLeavePenalty);
                firstActivator = 0;
                firstActivatorPlate = 0;
            }

            if (lastActivatorPlate == 2 && lastActivator != 0)
            {
                if (IsDoorOpen)
                {
                    if (lastActivator == 1) agent1?.AddRewardExternal(secondActivatorLeaveReward);
                    else if (lastActivator == 2) agent2?.AddRewardExternal(secondActivatorLeaveReward);
                    secondActivatorLeftToSearch = true;
                }
                lastActivatorPlate = 0;
            }
        }
    }

    public void OnGoalReached(CoopAgentVision agent)
    {
        successfulEpisodes++;
        DistributeReward(goalReachedReward);
        EndAllEpisodes();
    }

    public void OnAgentFell(CoopAgentVision agent)
    {
        EndAllEpisodes();
    }

    private void OnEpisodeTimeout()
    {
        DistributeReward(timeoutPenalty);
        EndAllEpisodes();
    }

    private void DistributeReward(float reward)
    {
        foreach (var agent in agents)
        {
            agent?.AddRewardExternal(reward);
        }
    }

    private void EndAllEpisodes()
    {
        // Track episode statistics
        totalEpisodes++;
        float episodeDuration = Time.time - episodeStartTime;
        recentEpisodeLengths.Add(currentStep);
        if (recentEpisodeLengths.Count > maxRecentEpisodes)
        {
            recentEpisodeLengths.RemoveAt(0);
        }

        foreach (var agent in agents)
        {
            agent?.EndEpisodeExternal();
        }
        ResetEnvironment();
    }

    public void ResetEnvironment()
    {
        currentStep = 0;
        cooperationTimer = 0f;
        bothPlatesHeldRewardGiven = false;
        doorOpenRewardGiven = false;
        agent1ReachedPlate = false;
        agent2ReachedPlate = false;
        lastDistToPlate1 = -1f;
        lastDistToPlate2 = -1f;
        lastDistToGoalAgent1 = -1f;
        lastDistToGoalAgent2 = -1f;
        episodeStartTime = Time.time;

        // Clear exploration tracking
        agent1VisitedCells.Clear();
        agent2VisitedCells.Clear();

        // Reset puzzle elements
        pressurePlate1?.ResetPlate();
        pressurePlate2?.ResetPlate();
        door?.Close();

        // Allow plates to be randomized for the new episode
        platesRandomizedThisEpisode = false;

        if (randomizePuzzleElements && !platesRandomizedThisEpisode)
        {
            RandomizePuzzleLayout();
        }

        RandomizeAgentPositions();

        // Rebake NavMesh after randomization
        if (navMeshSurface != null)
        {
            navMeshSurface.BuildNavMesh();
        }

        // Initialize distance trackers
        if (agent1 != null && pressurePlate1 != null)
            lastDistToPlate1 = Vector3.Distance(agent1.transform.position, pressurePlate1.transform.position);
        if (agent2 != null && pressurePlate2 != null)
            lastDistToPlate2 = Vector3.Distance(agent2.transform.position, pressurePlate2.transform.position);

        // Reset per-episode door-open tracking so reward can be given again next episode
        doorOpenedThisEpisode = false;
        // Clear activator assignments and occupancy flags/timers
        firstActivator = 0;
        lastActivator = 0;
        firstActivatorPlate = 0;
        lastActivatorPlate = 0;
        secondActivatorLeftToSearch = false;
        plate1HoldTime = 0f;
        plate2HoldTime = 0f;
    }

    private void RandomizeAgentPositions()
    {
        if (agent1 != null)
        {
            agent1.transform.localPosition = GetRandomSpawnPosition(agent1SpawnPoints);
            agent1.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        if (agent2 != null)
        {
            agent2.transform.localPosition = GetRandomSpawnPosition(agent2SpawnPoints);
            agent2.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }
    }

    private Vector3 GetRandomSpawnPosition(Transform[] spawnPoints)
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            return spawnPoints[Random.Range(0, spawnPoints.Length)].localPosition;
        }

        float margin = 2f;
        float x = Random.Range(-arenaSize.x / 2 + margin, arenaSize.x / 2 - margin);
        float z = Random.Range(-arenaSize.z / 2 + margin, arenaSize.z / 2 - margin);
        return new Vector3(x, spawnHeight, z);
    }

    private int GetNearestAgentIndex(Vector3 platePosition)
    {
        float d1 = float.MaxValue;
        float d2 = float.MaxValue;
        if (agent1 != null) d1 = Vector3.Distance(agent1.transform.position, platePosition);
        if (agent2 != null) d2 = Vector3.Distance(agent2.transform.position, platePosition);

        if (d1 == float.MaxValue && d2 == float.MaxValue) return 0;
        return d1 <= d2 ? 1 : 2;
    }

    private void RandomizePuzzleLayout()
    {
        // Ensure we only randomize once per episode
        if (platesRandomizedThisEpisode) return;

        float halfX = arenaSize.x / 2 - elementMargin;
        float halfZ = arenaSize.z / 2 - elementMargin;

        Vector3 plate1Pos = Vector3.zero, plate2Pos = Vector3.zero;
        Vector3 goalPos = goal != null ? goal.transform.localPosition : Vector3.zero;
        int attempts = 0;
        const int maxAttempts = 200;

        do
        {
            plate1Pos = new Vector3(Random.Range(-halfX, halfX), 0.1f, Random.Range(-halfZ, halfZ));
            plate2Pos = new Vector3(Random.Range(-halfX, halfX), 0.1f, Random.Range(-halfZ, halfZ));
            attempts++;
        }
        while ((Vector3.Distance(plate1Pos, plate2Pos) < plateMinSeparation
               || Vector3.Distance(plate1Pos, goalPos) < plateMinDistanceFromGoal
               || Vector3.Distance(plate2Pos, goalPos) < plateMinDistanceFromGoal)
               && attempts < maxAttempts);

        if (attempts >= maxAttempts)
        {
            Debug.LogWarning($"RandomizePuzzleLayout: failed to find valid plate positions after {maxAttempts} attempts. Using last candidates.");
        }

        if (pressurePlate1 != null) pressurePlate1.transform.localPosition = plate1Pos;
        if (pressurePlate2 != null) pressurePlate2.transform.localPosition = plate2Pos;

        platesRandomizedThisEpisode = true;
    }

    /// <summary>
    /// Checks if an agent is currently on any pressure plate.
    /// </summary>
    public bool IsAgentOnPlate(CoopAgentVision agent)
    {
        if (agent == null) return false;
        
        if (agent == agent1) return IsPlate1Active;
        if (agent == agent2) return IsPlate2Active;
        
        return false;
    }

    public Vector3 NormalizePosition(Vector3 position)
    {
        return new Vector3(
            position.x / (arenaSize.x / 2),
            position.y,
            position.z / (arenaSize.z / 2)
        );
    }

    public Vector3 GetPlate1RelativePosition(Vector3 fromPosition)
    {
        if (pressurePlate1 == null) return Vector3.zero;
        return NormalizePosition(pressurePlate1.transform.localPosition - fromPosition);
    }

    public Vector3 GetPlate2RelativePosition(Vector3 fromPosition)
    {
        if (pressurePlate2 == null) return Vector3.zero;
        return NormalizePosition(pressurePlate2.transform.localPosition - fromPosition);
    }

    public Vector3 GetGoalRelativePosition(Vector3 fromPosition)
    {
        if (goal == null) return Vector3.zero;
        return NormalizePosition(goal.transform.localPosition - fromPosition);
    }

    #region Debug Visualization

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!showDebugGizmos) return;

        // Draw arena bounds
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, arenaSize);

        if (!Application.isPlaying) return;

        // Draw exploration grid
        if (showExplorationGrid)
        {
            DrawExplorationGrid();
        }

        // Draw distance shaping lines
        if (showDistanceShaping)
        {
            DrawDistanceShaping();
        }

        // Draw cooperation state
        if (showCooperationState)
        {
            DrawCooperationState();
        }

        // Draw communication bubbles
        if (showCommunication)
        {
            DrawCommunication();
        }
    }

    private void DrawExplorationGrid()
    {
        float gridAlpha = 0.3f;
        Vector3 basePos = transform.position;

        // Draw Agent 1 visited cells (blue)
        Gizmos.color = new Color(0.2f, 0.4f, 1f, gridAlpha);
        foreach (var cell in agent1VisitedCells)
        {
            Vector3 cellCenter = new Vector3(
                cell.x * cellSize + cellSize / 2,
                0.05f,
                cell.y * cellSize + cellSize / 2
            );
            Gizmos.DrawCube(basePos + cellCenter, new Vector3(cellSize * 0.9f, 0.1f, cellSize * 0.9f));
        }

        // Draw Agent 2 visited cells (red)
        Gizmos.color = new Color(1f, 0.3f, 0.2f, gridAlpha);
        foreach (var cell in agent2VisitedCells)
        {
            // Skip if already drawn by agent 1
            if (agent1VisitedCells.Contains(cell)) continue;
            
            Vector3 cellCenter = new Vector3(
                cell.x * cellSize + cellSize / 2,
                0.05f,
                cell.y * cellSize + cellSize / 2
            );
            Gizmos.DrawCube(basePos + cellCenter, new Vector3(cellSize * 0.9f, 0.1f, cellSize * 0.9f));
        }

        // Draw overlapping cells (purple)
        Gizmos.color = new Color(0.7f, 0.2f, 0.9f, gridAlpha);
        foreach (var cell in agent1VisitedCells)
        {
            if (agent2VisitedCells.Contains(cell))
            {
                Vector3 cellCenter = new Vector3(
                    cell.x * cellSize + cellSize / 2,
                    0.05f,
                    cell.y * cellSize + cellSize / 2
                );
                Gizmos.DrawCube(basePos + cellCenter, new Vector3(cellSize * 0.9f, 0.1f, cellSize * 0.9f));
            }
        }
    }

    private void DrawDistanceShaping()
    {
        float lineHeight = 0.5f;

        // Agent 1 -> Plate 1 (if not reached)
        if (agent1 != null && pressurePlate1 != null && !agent1ReachedPlate)
        {
            Gizmos.color = new Color(0.2f, 0.8f, 0.2f, 0.6f);
            Vector3 start = agent1.transform.position + Vector3.up * lineHeight;
            Vector3 end = pressurePlate1.transform.position + Vector3.up * lineHeight;
            Gizmos.DrawLine(start, end);
            
            // Draw distance label position
            Vector3 mid = (start + end) / 2;
            Gizmos.DrawWireSphere(mid, 0.2f);
        }

        // Agent 2 -> Plate 2 (if not reached)
        if (agent2 != null && pressurePlate2 != null && !agent2ReachedPlate)
        {
            Gizmos.color = new Color(0.8f, 0.2f, 0.2f, 0.6f);
            Vector3 start = agent2.transform.position + Vector3.up * lineHeight;
            Vector3 end = pressurePlate2.transform.position + Vector3.up * lineHeight;
            Gizmos.DrawLine(start, end);
            
            Vector3 mid = (start + end) / 2;
            Gizmos.DrawWireSphere(mid, 0.2f);
        }

        // Goal shaping (when door is open)
        if (IsDoorOpen && goal != null)
        {
            Gizmos.color = new Color(1f, 0.84f, 0f, 0.8f); // Gold
            
            if (agent1 != null)
            {
                Vector3 start = agent1.transform.position + Vector3.up * lineHeight;
                Vector3 end = goal.transform.position + Vector3.up * lineHeight;
                DrawDashedLine(start, end, 0.5f);
            }
            
            if (agent2 != null)
            {
                Vector3 start = agent2.transform.position + Vector3.up * lineHeight;
                Vector3 end = goal.transform.position + Vector3.up * lineHeight;
                DrawDashedLine(start, end, 0.5f);
            }
        }
    }

    private void DrawDashedLine(Vector3 start, Vector3 end, float dashLength)
    {
        Vector3 direction = (end - start).normalized;
        float distance = Vector3.Distance(start, end);
        int dashCount = Mathf.FloorToInt(distance / (dashLength * 2));

        for (int i = 0; i < dashCount; i++)
        {
            Vector3 dashStart = start + direction * (i * dashLength * 2);
            Vector3 dashEnd = dashStart + direction * dashLength;
            Gizmos.DrawLine(dashStart, dashEnd);
        }
    }

    private void DrawCooperationState()
    {
        if (pressurePlate1 == null || pressurePlate2 == null) return;

        // Draw cooperation connection when both plates active
        if (IsPlate1Active && IsPlate2Active)
        {
            // Pulsing color based on cooperation timer
            float pulse = Mathf.Sin(Time.time * 5f) * 0.3f + 0.7f;
            Gizmos.color = new Color(0f, 1f, 0.5f, pulse);

            Vector3 plate1Pos = pressurePlate1.transform.position + Vector3.up * 2f;
            Vector3 plate2Pos = pressurePlate2.transform.position + Vector3.up * 2f;
            
            // Draw arc between plates
            Gizmos.DrawLine(plate1Pos, plate2Pos);
            
            // Draw cooperation progress ring around plates
            float progress = Mathf.Clamp01(cooperationTimer / cooperationHoldDuration);
            DrawProgressRing(pressurePlate1.transform.position + Vector3.up * 0.5f, 1f, progress, Color.green);
            DrawProgressRing(pressurePlate2.transform.position + Vector3.up * 0.5f, 1f, progress, Color.green);
        }

        // Draw individual plate states
        Gizmos.color = IsPlate1Active ? Color.green : Color.red;
        Gizmos.DrawWireSphere(pressurePlate1.transform.position + Vector3.up * 0.3f, 0.5f);

        Gizmos.color = IsPlate2Active ? Color.green : Color.red;
        Gizmos.DrawWireSphere(pressurePlate2.transform.position + Vector3.up * 0.3f, 0.5f);

        // Draw door state
        if (door != null)
        {
            Gizmos.color = IsDoorOpen ? new Color(0f, 1f, 0f, 0.5f) : new Color(1f, 0f, 0f, 0.5f);
            Gizmos.DrawCube(door.transform.position + Vector3.up * 1.5f, new Vector3(0.5f, 3f, 0.5f));
        }
    }

    private void DrawProgressRing(Vector3 center, float radius, float progress, Color color)
    {
        int segments = 32;
        float angleStep = 360f / segments;
        int filledSegments = Mathf.FloorToInt(progress * segments);

        Gizmos.color = color;
        for (int i = 0; i < filledSegments; i++)
        {
            float angle1 = i * angleStep * Mathf.Deg2Rad;
            float angle2 = (i + 1) * angleStep * Mathf.Deg2Rad;
            
            Vector3 p1 = center + new Vector3(Mathf.Cos(angle1), 0, Mathf.Sin(angle1)) * radius;
            Vector3 p2 = center + new Vector3(Mathf.Cos(angle2), 0, Mathf.Sin(angle2)) * radius;
            
            Gizmos.DrawLine(p1, p2);
        }

        // Draw unfilled portion dimmer
        Gizmos.color = new Color(color.r, color.g, color.b, 0.2f);
        for (int i = filledSegments; i < segments; i++)
        {
            float angle1 = i * angleStep * Mathf.Deg2Rad;
            float angle2 = (i + 1) * angleStep * Mathf.Deg2Rad;
            
            Vector3 p1 = center + new Vector3(Mathf.Cos(angle1), 0, Mathf.Sin(angle1)) * radius;
            Vector3 p2 = center + new Vector3(Mathf.Cos(angle2), 0, Mathf.Sin(angle2)) * radius;
            
            Gizmos.DrawLine(p1, p2);
        }
    }

    private void DrawCommunication()
    {
        float bubbleHeight = 2.5f;
        float bubbleRadius = 0.4f;

        if (agent1 != null)
        {
            var msg1 = agent1.GetCurrentMessage();
            Vector3 bubblePos1 = agent1.transform.position + Vector3.up * bubbleHeight;
            
            Gizmos.color = GetMessageColor(msg1);
            Gizmos.DrawWireSphere(bubblePos1, bubbleRadius);
            
            if (msg1 != CoopAgentVision.AgentMessage.None)
            {
                // Draw message indicator line
                Gizmos.DrawLine(agent1.transform.position + Vector3.up * 1f, bubblePos1 - Vector3.up * bubbleRadius);
            }
        }

        if (agent2 != null)
        {
            var msg2 = agent2.GetCurrentMessage();
            Vector3 bubblePos2 = agent2.transform.position + Vector3.up * bubbleHeight;
            
            Gizmos.color = GetMessageColor(msg2);
            Gizmos.DrawWireSphere(bubblePos2, bubbleRadius);
            
            if (msg2 != CoopAgentVision.AgentMessage.None)
            {
                Gizmos.DrawLine(agent2.transform.position + Vector3.up * 1f, bubblePos2 - Vector3.up * bubbleRadius);
            }
        }

        // Draw communication link if both are sending messages
        if (agent1 != null && agent2 != null)
        {
            var msg1 = agent1.GetCurrentMessage();
            var msg2 = agent2.GetCurrentMessage();
            
            if (msg1 != CoopAgentVision.AgentMessage.None && msg2 != CoopAgentVision.AgentMessage.None)
            {
                Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
                Vector3 bubblePos1 = agent1.transform.position + Vector3.up * bubbleHeight;
                Vector3 bubblePos2 = agent2.transform.position + Vector3.up * bubbleHeight;
                DrawDashedLine(bubblePos1, bubblePos2, 0.3f);
            }
        }
    }

    private Color GetMessageColor(CoopAgentVision.AgentMessage message)
    {
        switch (message)
        {
            case CoopAgentVision.AgentMessage.None:
                return new Color(0.5f, 0.5f, 0.5f, 0.3f);
            case CoopAgentVision.AgentMessage.GoingToPlate1:
                return new Color(0.2f, 0.8f, 0.2f, 0.8f);
            case CoopAgentVision.AgentMessage.GoingToPlate2:
                return new Color(0.2f, 0.2f, 0.8f, 0.8f);
            case CoopAgentVision.AgentMessage.OnPlate:
                return new Color(0f, 1f, 0.5f, 0.8f);
            case CoopAgentVision.AgentMessage.GoingToGoal:
                return new Color(1f, 0.84f, 0f, 0.8f);
            case CoopAgentVision.AgentMessage.NeedHelp:
                return new Color(1f, 0f, 0f, 0.8f);
            default:
                return Color.white;
        }
    }
#endif
#if UNITY_EDITOR
    /// <summary>
    /// Runtime debug GUI for statistics.
    /// </summary>
    private void OnGUI()
    {
        if (!showEpisodeStats || !Application.isPlaying) return;

        GUIStyle boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.fontSize = 14;
        boxStyle.normal.textColor = Color.white;

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 12;
        labelStyle.normal.textColor = Color.white;

        // Statistics panel
        float panelWidth = 280f;
        float panelHeight = 320f;
        Rect panelRect = new Rect(10, 10, panelWidth, panelHeight);

        GUI.Box(panelRect, "Environment Statistics", boxStyle);

        float y = 35f;
        float lineHeight = 18f;
        float leftMargin = 20f;

        // Episode info
        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            $"Episode: {totalEpisodes}", labelStyle);
        y += lineHeight;

        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            $"Step: {currentStep} / {maxStepsPerEpisode}", labelStyle);
        y += lineHeight;

        float progress = (float)currentStep / maxStepsPerEpisode;
        GUI.HorizontalScrollbar(new Rect(leftMargin, y, panelWidth - 40, 15), 0, progress, 0, 1);
        y += 20f;

        // Success rate
        float successRate = totalEpisodes > 0 ? (float)successfulEpisodes / totalEpisodes * 100f : 0f;
        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            $"Success Rate: {successRate:F1}% ({successfulEpisodes}/{totalEpisodes})", labelStyle);
        y += lineHeight;

        // Average episode length
        float avgLength = 0f;
        if (recentEpisodeLengths.Count > 0)
        {
            foreach (float len in recentEpisodeLengths) avgLength += len;
            avgLength /= recentEpisodeLengths.Count;
        }
        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            $"Avg Steps (last {recentEpisodeLengths.Count}): {avgLength:F0}", labelStyle);
        y += lineHeight + 10f;

        // State indicators
        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            "--- Current State ---", labelStyle);
        y += lineHeight;

        Color plate1Color = IsPlate1Active ? Color.green : Color.red;
        Color plate2Color = IsPlate2Active ? Color.green : Color.red;
        Color doorColor = IsDoorOpen ? Color.green : Color.red;

        GUI.contentColor = plate1Color;
        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            $"● Plate 1: {(IsPlate1Active ? "ACTIVE" : "inactive")}", labelStyle);
        y += lineHeight;

        GUI.contentColor = plate2Color;
        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            $"● Plate 2: {(IsPlate2Active ? "ACTIVE" : "inactive")}", labelStyle);
        y += lineHeight;

        GUI.contentColor = doorColor;
        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            $"● Door: {(IsDoorOpen ? "OPEN" : "closed")}", labelStyle);
        y += lineHeight;

        GUI.contentColor = Color.white;

        // Cooperation timer
        if (IsPlate1Active && IsPlate2Active)
        {
            GUI.contentColor = Color.cyan;
            GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
                $"⏱ Cooperation: {cooperationTimer:F2}s / {cooperationHoldDuration:F1}s", labelStyle);
            y += lineHeight;
        }

        GUI.contentColor = Color.white;
        y += 10f;

        // Exploration stats
        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            "--- Exploration ---", labelStyle);
        y += lineHeight;

        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            $"Agent 1 cells visited: {agent1VisitedCells.Count}", labelStyle);
        y += lineHeight;

        GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
            $"Agent 2 cells visited: {agent2VisitedCells.Count}", labelStyle);
        y += lineHeight + 10f;

        // Communication status
        if (agent1 != null && agent2 != null)
        {
            GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
                "--- Communication ---", labelStyle);
            y += lineHeight;

            var msg1 = agent1.GetCurrentMessage();
            var msg2 = agent2.GetCurrentMessage();

            GUI.contentColor = GetMessageColor(msg1);
            GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
                $"Agent 1: {msg1}", labelStyle);
            y += lineHeight;

            GUI.contentColor = GetMessageColor(msg2);
            GUI.Label(new Rect(leftMargin, y, panelWidth - 20, lineHeight), 
                $"Agent 2: {msg2}", labelStyle);
        }

        GUI.contentColor = Color.white;
    }
#endif
    #endregion
}