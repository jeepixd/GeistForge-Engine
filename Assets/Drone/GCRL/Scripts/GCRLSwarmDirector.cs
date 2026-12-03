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


    [Header("overwatch Ring Stagger")]
    [Tooltip("Extra distance added per additional overwatch drone so they never clump")]
    public float staggerDistStep = 2.5f;
    [Tooltip("Extra altitude added per additional overwatch drone.")]
    public float staggerHeightStep = 1.2f;

    [Header("tactical timmers & blend speeds")]
    public float strikeDuration = 4.0f;
    public float blendSpeed = 2.5f;
    public float goalBlendSpeed = 4.0f;

    [Header("tactical scoring weight")]
    public LayerMask obstacleMask;
    public float losBonus = 2.0f;
    public float losBlockedPenalty = 5.0f;
    public float blindspotWeight = 1.0f;
    public float distancePenaltyWeight = 0.05f;

    //internal state 
    private float _strikeTimer = 0f;
    private GCRLDroneAgent _currentStriker;
    private readonly Dictionary<GCRLDroneAgent, DroneRole> _roles = new Dictionary<GCRLDroneAgent, DroneRole>();
    public DroneRole GetRole(GCRLDroneAgent drone)
    {
        return _roles.TryGetValue(drone, out var role) ? role : DroneRole.Overwatch;
    }

    
    private float CalculateTacticalScore(GCRLDroneAgent drone)
    {
        if (drone == null || playerTarget == null)
            return -999f;

        Vector3 toDrone = drone.transform.position - playerTarget.transform.position;
        float dist = toDrone.magnitude;
        Vector3 dirToDrone = dist > 0.001f ? (toDrone / dist) : Vector3.zero;

        //blind spot flank bonus (1.0= behind , -1 = directly ahead)
        float flankScore = -Vector3.Dot(playerTarget.forward, dirToDrone);
        bool isBlocked = Physics.Raycast(drone.transform.position, dirToDrone, dist, obstacleMask);
        float losScore = isBlocked ? -losBlockedPenalty : losBonus;
        float distPenalty = dist * distancePenaltyWeight;

        return (flankScore * blindspotWeight) + losBonus - distPenalty;
    }

    private GCRLDroneAgent SelectBestCandidate(GCRLDroneAgent exclude)
    {
        if (exclude == null) return null;
        if(drones == null || drones.Count == 0) return null;

        GCRLDroneAgent bestCandidate = drones[0];
        int bestIndex = 0;
        foreach( var drone in drones)
        {
            if (bestIndex != 0)
            {
                if(CalculateTacticalScore(drone) > CalculateTacticalScore(bestCandidate))
                {
                    bestCandidate = drone;

                }

            }
            bestIndex++;
        }
        return bestCandidate;

    }
    private void Start()
    {
        
    }
    private void Update()
    {
        if(drones == null )
    }
}
