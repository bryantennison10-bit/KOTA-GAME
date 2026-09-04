using UnityEngine;

/// <summary>
/// Trigger component for Start/Finish line and Halfway checkpoint.
/// </summary>
public class RaceCheckpoint : MonoBehaviour
{
    public enum CheckpointType
    {
        StartFinishLine,
        HalfwayCheckpoint
    }

    [SerializeField] private CheckpointType type = CheckpointType.StartFinishLine;

    private void OnTriggerEnter(Collider other)
    {
        // Only trigger for player car
        if (other.CompareTag("Player") || other.GetComponentInParent<CarController>() != null)
        {
            var car = other.GetComponentInParent<CarController>();
            if (car != null && car.CompareTag("Player"))
            {
                if (type == CheckpointType.StartFinishLine)
                {
                    if (RaceManager.Instance != null) RaceManager.Instance.OnFinishLineCrossed();
                }
                else if (type == CheckpointType.HalfwayCheckpoint)
                {
                    if (RaceManager.Instance != null) RaceManager.Instance.OnHalfwayCheckpointCrossed();
                }
            }
        }
    }
}