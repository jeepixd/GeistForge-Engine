using UnityEngine;

/// <summary>
/// Controls visual-only rotor rotation and downward nozzle spray particles
/// for the agricultural sprayer drone prefab.
/// </summary>
public class SprayerDroneVisuals : MonoBehaviour
{
    [Header("Rotors")]
    [SerializeField] private Transform[] rotors = new Transform[0];
    [SerializeField, Min(0f)] private float rotorRpm = 1200f;

    [Header("Spray Nozzles")]
    [SerializeField] private ParticleSystem[] nozzleSystems = new ParticleSystem[0];
    [SerializeField] private bool startSpraying = true;
    [SerializeField, Min(0f)] private float sprayRatePerNozzle = 45f;

    public bool IsSpraying { get; private set; }
    public float RotorRpm => rotorRpm;

    public int ActiveParticleCount
    {
        get
        {
            int total = 0;
            if (nozzleSystems == null) return 0;
            for (int i = 0; i < nozzleSystems.Length; i++)
            {
                if (nozzleSystems[i] != null) total += nozzleSystems[i].particleCount;
            }
            return total;
        }
    }

    public int RotorCount => rotors != null ? rotors.Length : 0;
    public int NozzleCount => nozzleSystems != null ? nozzleSystems.Length : 0;

    private void Start()
    {
        SetSpraying(startSpraying);
    }

    private void Update()
    {
        if (rotors == null || rotorRpm <= 0f) return;
        float degreesPerSecond = (rotorRpm / 60f) * 360f;
        Vector3 spinAxis = transform.up;

        for (int i = 0; i < rotors.Length; i++)
        {
            Transform rotor = rotors[i];
            if (rotor == null) continue;
            // Alternate spin direction across arms like a real hexacopter.
            float direction = (i % 2 == 0) ? 1f : -1f;
            rotor.Rotate(spinAxis, direction * degreesPerSecond * Time.deltaTime, Space.World);
        }
    }

    public void SetSpraying(bool enabled)
    {
        IsSpraying = enabled;
        if (nozzleSystems == null) return;

        for (int i = 0; i < nozzleSystems.Length; i++)
        {
            ParticleSystem ps = nozzleSystems[i];
            if (ps == null) continue;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = enabled;
            emission.rateOverTime = sprayRatePerNozzle;

            if (enabled)
            {
                if (!ps.isPlaying) ps.Play();
            }
            else
            {
                ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    public void ConfigureReferences(Transform[] assignedRotors, ParticleSystem[] assignedNozzles)
    {
        rotors = assignedRotors;
        nozzleSystems = assignedNozzles;
    }
}
