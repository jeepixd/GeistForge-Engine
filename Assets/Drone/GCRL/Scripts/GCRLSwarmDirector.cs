using UnityEngine;

public class GCRLSwarmDirector : MonoBehaviour
{
    public enum DroneRole
    {
        Overwatch,
        Flanker,
        Striker
    }

    [System.Serializable] public struct SwarmRoleProfile
    {
        public float goalDist;
        public float goalHeight;
        [Range(0f, 1f)] public float aggression;

        public SwarmRoleProfile(float goalDist, float goalHeight, float aggression)
        {
            this.goalDist = goalDist;
            this.goalHeight = goalHeight;
            this.aggression = aggression;
        }
    }

    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
