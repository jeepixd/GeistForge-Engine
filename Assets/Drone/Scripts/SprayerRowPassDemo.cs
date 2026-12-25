using UnityEngine;

/// <summary>
/// Simple visual demo flight controller that moves the sprayer drone back and
/// forth over crop rows, spraying while aligned with a row.
/// </summary>
[RequireComponent(typeof(SprayerDroneVisuals))]
public class SprayerRowPassDemo : MonoBehaviour
{
    [Header("Row Pass Path")]
    [SerializeField] private float[] rowXPositions = { -3f, 0f, 3f };
    [SerializeField] private float rowStartZ = -6f;
    [SerializeField] private float rowEndZ = 6f;
    [SerializeField] private float cruiseHeightY = 2.1f;
    [SerializeField, Min(0.1f)] private float speedMetersPerSec = 2.5f;
    [SerializeField, Min(0.1f)] private float turnSpeedDegPerSec = 180f;

    private SprayerDroneVisuals _visuals;
    private Vector3[] _waypoints;
    private int _currentWaypointIndex;
    private int _direction = 1;

    private void Awake()
    {
        _visuals = GetComponent<SprayerDroneVisuals>();
        BuildWaypoints();
    }

    private void BuildWaypoints()
    {
        if (rowXPositions == null || rowXPositions.Length == 0)
        {
            _waypoints = new[] { new Vector3(0f, cruiseHeightY, rowStartZ) };
            return;
        }

        _waypoints = new Vector3[rowXPositions.Length * 2];
        for (int i = 0; i < rowXPositions.Length; i++)
        {
            bool forward = (i % 2 == 0);
            float x = rowXPositions[i];
            float zA = forward ? rowStartZ : rowEndZ;
            float zB = forward ? rowEndZ : rowStartZ;
            _waypoints[i * 2] = new Vector3(x, cruiseHeightY, zA);
            _waypoints[i * 2 + 1] = new Vector3(x, cruiseHeightY, zB);
        }

        _currentWaypointIndex = _waypoints.Length > 1 ? 1 : 0;
        transform.position = _waypoints[0];
        if (_waypoints.Length > 1)
        {
            Vector3 initialDir = _waypoints[1] - _waypoints[0];
            if (initialDir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(initialDir.normalized, Vector3.up);
            }
        }
    }

    private void Update()
    {
        if (_waypoints == null || _waypoints.Length < 2) return;

        Vector3 target = _waypoints[_currentWaypointIndex];
        Vector3 toTarget = target - transform.position;
        float distance = toTarget.magnitude;

        // Spray when moving along a crop row (Z axis), pause during lateral row shifts.
        bool onCropRow = Mathf.Abs(toTarget.z) > Mathf.Abs(toTarget.x);
        if (_visuals != null && _visuals.IsSpraying != onCropRow)
        {
            _visuals.SetSpraying(onCropRow);
        }

        if (distance <= 0.05f)
        {
            _currentWaypointIndex += _direction;
            if (_currentWaypointIndex >= _waypoints.Length)
            {
                _direction = -1;
                _currentWaypointIndex = _waypoints.Length - 2;
            }
            else if (_currentWaypointIndex < 0)
            {
                _direction = 1;
                _currentWaypointIndex = 1;
            }
            return;
        }

        Vector3 moveDir = toTarget / distance;
        transform.position = Vector3.MoveTowards(transform.position, target, speedMetersPerSec * Time.deltaTime);

        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeedDegPerSec * Time.deltaTime);
        }
    }
}
