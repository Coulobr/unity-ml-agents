using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using UnityEngine;

public class FirstAgent : Agent
{
    override public void Initialize()
    {
        // Initialization code here
    }

    override public void OnEpisodeBegin()
    {
        // Code to reset the environment at the beginning of each episode
    }

    override public void CollectObservations(Unity.MLAgents.Sensors.VectorSensor sensor)
    {
        // Code to collect observations from the environment
    }
    public override void OnActionReceived(ActionBuffers actions)
    {
        base.OnActionReceived(actions);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        base.Heuristic(actionsOut);
    }

    override public void WriteDiscreteActionMask(IDiscreteActionMask actionMask)
    {
        // Code to mask certain actions if necessary
    }
}
