using UnityEngine;
using System;
using System.Collections.Generic;
using Unity.VisualScripting;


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
    [Range(0.0f, 1.0f)] public float attackMode = 0.0f;
    [Header("swarm roster & target")]
    public Transform playerTarget;
    public List<GCRLDroneAgent> drones = new List<GCRLDroneAgent>();

    [Header("role profiles (GCRL Standoff shells")]
    public SwarmRoleProfile strikerProfile = new SwarmRoleProfile(1.5f, 0.5f, 1.0f);
    public SwarmRoleProfile flankerProfile = new SwarmRoleProfile(3.5f, 1.2f, 0.0f);
    public SwarmRoleProfile overwatchProfile = new SwarmRoleProfile(7.5f, 4.0f, 0.0f);



    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
