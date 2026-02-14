using UnityEngine;
using Unity.MLAgents.Sensors;

/// <summary>
/// Processes ray perception results and updates agent visibility state.
/// Attach this alongside RayPerceptionSensorComponent3D.
/// </summary>
[RequireComponent(typeof(RayPerceptionSensorComponent3D))]
public class RayPerceptionDetector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CoopAgentVision agent;

    [Header("Detection Settings")]
    [SerializeField] private float detectionUpdateInterval = 0.1f;

    private RayPerceptionSensorComponent3D raySensor;
    private float lastUpdateTime;

    // Detected object positions
    private Vector3 detectedPlate1Pos;
    private Vector3 detectedPlate2Pos;
    private Vector3 detectedGoalPos;
    private Vector3 detectedDoorPos;
    private Vector3 detectedPartnerPos;

    private void Awake()
    {
        raySensor = GetComponent<RayPerceptionSensorComponent3D>();
        
        if (agent == null)
        {
            agent = GetComponent<CoopAgentVision>();
        }
    }

    private void FixedUpdate()
    {
        if (Time.time - lastUpdateTime >= detectionUpdateInterval)
        {
            UpdateDetection();
            lastUpdateTime = Time.time;
        }
    }

    /// <summary>
    /// Performs manual raycasts to detect objects and update agent visibility.
    /// This supplements the automatic ray sensor observations.
    /// </summary>
    private void UpdateDetection()
    {
        if (agent == null || raySensor == null) return;

        // Get ray perception input from the sensor configuration
        var rayInput = raySensor.GetRayPerceptionInput();
        
        // Reset visibility flags
        bool seePlate1 = false, seePlate2 = false, seeGoal = false, seeDoor = false, seePartner = false;

        // Perform raycasts matching the sensor configuration
        int numRays = rayInput.Angles.Count;
        float rayLength = rayInput.RayLength;
        Vector3 startPos = transform.position + Vector3.up * raySensor.StartVerticalOffset;

        for (int i = 0; i < numRays; i++)
        {
            float angle = rayInput.Angles[i];
            Vector3 direction = Quaternion.Euler(0, angle, 0) * transform.forward;
            Vector3 endOffset = Vector3.up * raySensor.EndVerticalOffset;

            RaycastHit hit;
            if (Physics.Raycast(startPos, direction + endOffset.normalized * 0.1f, out hit, rayLength))
            {
                string tag = hit.collider.tag;
                Vector3 hitPos = hit.point;

                switch (tag)
                {
                    case "PressurePlate1":
                        seePlate1 = true;
                        detectedPlate1Pos = hit.collider.transform.position;
                        break;
                    case "PressurePlate2":
                        seePlate2 = true;
                        detectedPlate2Pos = hit.collider.transform.position;
                        break;
                    case "Goal":
                        seeGoal = true;
                        detectedGoalPos = hit.collider.transform.position;
                        break;
                    case "Door":
                        seeDoor = true;
                        detectedDoorPos = hit.collider.transform.position;
                        break;
                    case "Agent":
                        seePartner = true;
                        detectedPartnerPos = hit.collider.transform.position;
                        break;
                }
            }
        }

        // Update agent visibility state
        agent.UpdateVisibility("PressurePlate1", detectedPlate1Pos, seePlate1);
        agent.UpdateVisibility("PressurePlate2", detectedPlate2Pos, seePlate2);
        agent.UpdateVisibility("Goal", detectedGoalPos, seeGoal);
        agent.UpdateVisibility("Door", detectedDoorPos, seeDoor);
        agent.UpdateVisibility("Agent", detectedPartnerPos, seePartner);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (raySensor == null) return;

        var rayInput = raySensor.GetRayPerceptionInput();
        Vector3 startPos = transform.position + Vector3.up * raySensor.StartVerticalOffset;

        Gizmos.color = Color.yellow;
        foreach (float angle in rayInput.Angles)
        {
            Vector3 direction = Quaternion.Euler(0, angle, 0) * transform.forward;
            Gizmos.DrawRay(startPos, direction * rayInput.RayLength);
        }
    }
#endif
}