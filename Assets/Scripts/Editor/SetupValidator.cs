using UnityEngine;
using UnityEditor;
using Unity.MLAgents.Policies;
using Unity.MLAgents;

/// <summary>
/// Editor tool to validate ML-Agents training setup.
/// Menu: Tools > ML-Agents > Validate Training Setup
/// </summary>
public class SetupValidator : EditorWindow
{
    private Vector2 scrollPosition;
    private PuzzleEnvironmentVision environment;
    
    [MenuItem("Tools/ML-Agents/Validate Training Setup")]
    public static void ShowWindow()
    {
        var window = GetWindow<SetupValidator>("Setup Validator");
        window.minSize = new Vector2(400, 500);
    }

    private void OnEnable()
    {
        // Try to find PuzzleEnvironment in scene
        environment = FindAnyObjectByType<PuzzleEnvironmentVision>();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("ML-Agents Training Setup Validator", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("This tool checks if your scene is properly configured for training.", MessageType.Info);
        EditorGUILayout.Space(10);

        if (GUILayout.Button("Refresh Validation", GUILayout.Height(30)))
        {
            environment = FindAnyObjectByType<PuzzleEnvironmentVision>();
            Repaint();
        }

        EditorGUILayout.Space(10);
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        // Check 1: PuzzleEnvironment exists
        DrawSectionHeader("1. Environment Manager");
        if (environment == null)
        {
            DrawError("❌ PuzzleEnvironment not found in scene!");
            DrawFix("Create a GameObject and add the PuzzleEnvironment component.");
        }
        else
        {
            DrawSuccess("✓ PuzzleEnvironment found");
            ValidateEnvironmentReferences();
        }

        EditorGUILayout.Space(10);

        // Check 2: Agents
        DrawSectionHeader("2. Agent Configuration");
        ValidateAgents();

        EditorGUILayout.Space(10);

        // Check 3: Puzzle Elements
        DrawSectionHeader("3. Puzzle Elements");
        ValidatePuzzleElements();

        EditorGUILayout.Space(10);

        // Check 4: Tags
        DrawSectionHeader("4. Tags & Layers");
        ValidateTags();

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(10);
        if (GUILayout.Button("Open Setup Guide", GUILayout.Height(25)))
        {
            Application.OpenURL("file:///" + Application.dataPath + "/../UNITY_SETUP_GUIDE.md");
        }
    }

    private void ValidateEnvironmentReferences()
    {
        SerializedObject so = new SerializedObject(environment);
        
        CheckReference(so, "agent1", "Agent1");
        CheckReference(so, "agent2", "Agent2");
        CheckReference(so, "pressurePlate1", "Pressure Plate 1");
        CheckReference(so, "pressurePlate2", "Pressure Plate 2");
        CheckReference(so, "door", "Door");
        CheckReference(so, "goal", "Goal");
    }

    private void ValidateAgents()
    {
        var agents = FindObjectsByType<CoopAgentVision>(FindObjectsSortMode.None);
        
        if (agents.Length == 0)
        {
            DrawError("❌ No agents found in scene!");
            DrawFix("Add CoopAgent components to your agent GameObjects.");
            return;
        }

        if (agents.Length < 2)
        {
            DrawWarning($"⚠ Only {agents.Length} agent found. Need 2 for cooperative training.");
        }
        else if (agents.Length == 2)
        {
            DrawSuccess($"✓ Found {agents.Length} agents");
        }
        else
        {
            DrawWarning($"⚠ Found {agents.Length} agents (expected 2)");
        }

        EditorGUILayout.Space(5);
        
        foreach (var agent in agents)
        {
            EditorGUILayout.LabelField($"Agent: {agent.name}", EditorStyles.miniLabel);
            EditorGUI.indentLevel++;
            
            ValidateAgentComponent(agent);
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(3);
        }
    }

    private void ValidateAgentComponent(CoopAgentVision agent)
    {
        // Check BehaviorParameters
        var bp = agent.GetComponent<BehaviorParameters>();
        if (bp == null)
        {
            DrawError("  ❌ Missing BehaviorParameters component");
        }
        else
        {
            if (bp.BehaviorName != "CoopPuzzle")
            {
                DrawError($"  ❌ Behavior Name is '{bp.BehaviorName}' (should be 'CoopPuzzle')");
            }
            else
            {
                DrawSuccess("  ✓ Behavior Name correct");
            }

            if (bp.BrainParameters.VectorObservationSize != 22)
            {
                DrawError($"  ❌ Vector Observation Size is {bp.BrainParameters.VectorObservationSize} (should be 22)");
            }
            else
            {
                DrawSuccess("  ✓ Observation size correct (22)");
            }

            var actionSpec = bp.BrainParameters.ActionSpec;
            if (actionSpec.NumDiscreteActions != 2)
            {
                DrawError($"  ❌ Discrete branches: {actionSpec.NumDiscreteActions} (should be 2)");
            }
            else
            {
                bool branchSizeCorrect = true;
                for (int i = 0; i < actionSpec.NumDiscreteActions; i++)
                {
                    if (actionSpec.BranchSizes[i] != 3)
                    {
                        DrawError($"  ❌ Branch {i} size: {actionSpec.BranchSizes[i]} (should be 3)");
                        branchSizeCorrect = false;
                    }
                }
                if (branchSizeCorrect)
                {
                    DrawSuccess("  ✓ Action space correct (2 branches, 3 options each)");
                }
            }
        }

        // Check DecisionRequester
        var dr = agent.GetComponent<DecisionRequester>();
        if (dr == null)
        {
            DrawError("  ❌ Missing DecisionRequester component - AGENTS WON'T MOVE!");
            DrawFix("  Add DecisionRequester component and set Decision Period to 5");
        }
        else
        {
            DrawSuccess($"  ✓ DecisionRequester present (period: {dr.DecisionPeriod})");
            if (dr.DecisionPeriod == 0)
            {
                DrawWarning("  ⚠ Decision Period is 0 - agents won't request decisions!");
            }
        }

        // Check Rigidbody
        var rb = agent.GetComponent<Rigidbody>();
        if (rb == null)
        {
            DrawError("  ❌ Missing Rigidbody component");
        }
        else
        {
            if (rb.isKinematic)
            {
                DrawWarning("  ⚠ Rigidbody is Kinematic - physics won't work!");
            }
            else
            {
                DrawSuccess("  ✓ Rigidbody configured");
            }
        }
    }

    private void ValidatePuzzleElements()
    {
        var plates = FindObjectsByType<PressurePlate>(FindObjectsSortMode.None);
        var doors = FindObjectsByType<Door>(FindObjectsSortMode.None);
        var goals = FindObjectsByType<Goal>(FindObjectsSortMode.None);

        // Pressure Plates
        if (plates.Length < 2)
        {
            DrawError($"❌ Only {plates.Length} pressure plate(s) found (need 2)");
        }
        else
        {
            DrawSuccess($"✓ Found {plates.Length} pressure plates");
            foreach (var plate in plates)
            {
                var collider = plate.GetComponent<Collider>();
                if (collider != null && !collider.isTrigger)
                {
                    DrawWarning($"  ⚠ {plate.name} collider is not a trigger!");
                }
            }
        }

        // Door
        if (doors.Length == 0)
        {
            DrawError("❌ No door found");
        }
        else if (doors.Length == 1)
        {
            DrawSuccess("✓ Found door");
        }
        else
        {
            DrawWarning($"⚠ Found {doors.Length} doors (expected 1)");
        }

        // Goal
        if (goals.Length == 0)
        {
            DrawError("❌ No goal found");
        }
        else if (goals.Length == 1)
        {
            DrawSuccess("✓ Found goal");
            var collider = goals[0].GetComponent<Collider>();
            if (collider != null && !collider.isTrigger)
            {
                DrawWarning("  ⚠ Goal collider is not a trigger!");
            }
        }
        else
        {
            DrawWarning($"⚠ Found {goals.Length} goals (expected 1)");
        }
    }

    private void ValidateTags()
    {
        // Check if FallZone tag exists
        bool fallZoneExists = false;
        try
        {
            GameObject.FindGameObjectWithTag("FallZone");
            fallZoneExists = true;
        }
        catch
        {
            // Tag doesn't exist or no GameObject has it
        }

        if (fallZoneExists)
        {
            DrawSuccess("✓ FallZone tag configured");
        }
        else
        {
            DrawInfo("ℹ FallZone tag not found (optional)");
            DrawFix("Add if you want agents to fail when falling off platform");
        }
    }

    private void CheckReference(SerializedObject so, string propertyName, string displayName)
    {
        var prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            if (prop.objectReferenceValue == null)
            {
                DrawError($"  ❌ {displayName} reference not set");
            }
            else
            {
                DrawSuccess($"  ✓ {displayName} reference set");
            }
        }
    }

    // Visual helper methods
    private void DrawSectionHeader(string text)
    {
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
        EditorGUILayout.Space(3);
    }

    private void DrawSuccess(string text)
    {
        var style = new GUIStyle(EditorStyles.label);
        style.normal.textColor = new Color(0f, 0.7f, 0f);
        EditorGUILayout.LabelField(text, style);
    }

    private void DrawError(string text)
    {
        var style = new GUIStyle(EditorStyles.label);
        style.normal.textColor = new Color(0.9f, 0f, 0f);
        style.fontStyle = FontStyle.Bold;
        EditorGUILayout.LabelField(text, style);
    }

    private void DrawWarning(string text)
    {
        var style = new GUIStyle(EditorStyles.label);
        style.normal.textColor = new Color(0.9f, 0.6f, 0f);
        EditorGUILayout.LabelField(text, style);
    }

    private void DrawInfo(string text)
    {
        var style = new GUIStyle(EditorStyles.label);
        style.normal.textColor = new Color(0.3f, 0.5f, 0.9f);
        EditorGUILayout.LabelField(text, style);
    }

    private void DrawFix(string text)
    {
        var style = new GUIStyle(EditorStyles.miniLabel);
        style.wordWrap = true;
        style.normal.textColor = Color.gray;
        EditorGUILayout.LabelField("  → " + text, style);
    }
}
