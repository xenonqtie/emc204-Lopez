using UnityEngine;

public class TrackZone : MonoBehaviour
{
    public enum ZoneType { FinishLine, Checkpoint, OutOfBounds }

    [SerializeField] private ZoneType zoneType;
    [Tooltip("Only used when Zone Type is Checkpoint. Must be sequential: 0, 1, 2...")]
    [SerializeField] private int checkpointIndex;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<CarThrust>() == null) return;

        if (zoneType == ZoneType.Checkpoint)
        {
            GameManager.Instance.ReachCheckpoint(checkpointIndex, transform);
        }
        else if (zoneType == ZoneType.FinishLine)
        {
            GameManager.Instance.CrossFinishLine();
        }
        else if (zoneType == ZoneType.OutOfBounds)
        {
            GameManager.Instance.RespawnAtLastCheckpoint();
        }
    }
}