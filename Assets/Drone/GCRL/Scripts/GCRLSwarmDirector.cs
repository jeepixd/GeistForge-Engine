using UnityEngine;
using System;
public enum DroneRole
{
    Overwatch,
    Flanker,
    Striker
}

[System.Serializable]
public struct SwarmRoleProfile
{
    [Range(1.5f, 12.0f)] public float goalDist;
    [Range(0.5f, 6.0f)] public float goalHeight;
    [Range(0f, 1f)] public float aggression;

    public SwarmRoleProfile(float goalDist, float goalHeight, float aggression)
    {
        this.goalDist = goalDist;
        this.goalHeight = goalHeight;
        this.aggression = aggression;
    }
}

public class GCRLSwarmDirector : MonoBehaviour
{


    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
