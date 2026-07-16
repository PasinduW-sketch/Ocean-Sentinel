using System.Collections.Generic;
using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Rules engine that analyzes fleet positions, coordinates, and velocities.
    /// Detects restricted boundaries intrusion, collision courses, lane blockages, and loitering.
    /// </summary>
    public class ThreatDetector : MonoBehaviour
    {
        public static ThreatDetector Instance { get; private set; }

        [Header("Analysis Constants")]
        public float analysisIntervalSeconds = 1.0f;
        public float collisionDistanceThreshold = 20.0f; // Unity units
        public float loiterSpeedThresholdKnots = 1.5f;

        [Header("Telemetry State")]
        public ThreatLevel globalThreatLevel = ThreatLevel.Low;
        
        private float timer = 0f;
        private HashSet<string> activeAlertKeys = new HashSet<string>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
        }

        private void Update()
        {
            timer += Time.deltaTime;
            
            float timeMult = WeatherManager.Instance != null ? WeatherManager.Instance.SimulationSpeed : 1f;
            if (timer >= (analysisIntervalSeconds / (timeMult > 0f ? timeMult : 1f)))
            {
                timer = 0f;
                AnalyzeMaritimeActivity();
            }
        }

        private void AnalyzeMaritimeActivity()
        {
            if (FleetManager.Instance == null) return;

            List<ShipAgent> activeVessels = FleetManager.Instance.GetAllVessels();
            ThreatLevel maxDetectedLevel = ThreatLevel.Low;
            
            // Check individual and pairwise behaviors
            for (int i = 0; i < activeVessels.Count; i++)
            {
                ShipAgent shipA = activeVessels[i];
                if (shipA.currentFuel <= 0f) continue; // Ignore dead vessels for active behavior threats

                // 1. Restricted Boundary Intrusion Check
                CheckRestrictedZoneIntrusion(shipA, ref maxDetectedLevel);

                // 2. Halts in Shipping Lanes
                CheckUnexpectedHaltInLane(shipA, ref maxDetectedLevel);

                // 3. Pairwise Collision Risks
                for (int j = i + 1; j < activeVessels.Count; j++)
                {
                    ShipAgent shipB = activeVessels[j];
                    CheckCollisionRisk(shipA, shipB, ref maxDetectedLevel);
                }
            }

            // Update Global Threat State
            globalThreatLevel = maxDetectedLevel;
        }

        private void CheckRestrictedZoneIntrusion(ShipAgent ship, ref ThreatLevel maxLevel)
        {
            if (MaritimeMap.Instance == null) return;

            Vector2 shipCoord = new Vector2((float)ship.longitude, (float)ship.latitude);
            Vector2 zoneCenter = MaritimeMap.Instance.restrictedZoneCenter;
            float radius = MaritimeMap.Instance.restrictedZoneRadiusInDegrees;

            float distance = Vector2.Distance(shipCoord, zoneCenter);
            if (distance <= radius)
            {
                // Intrusion!
                string alertKey = $"{ship.vesselName}_restricted_intrusion";

                if (ship.vesselType == VesselType.Unknown)
                {
                    // Intrusion of an unknown ship into a restricted zone is Critical!
                    UpdateMaxThreat(ref maxLevel, ThreatLevel.Critical);
                    
                    if (!activeAlertKeys.Contains(alertKey))
                    {
                        activeAlertKeys.Add(alertKey);
                        FleetManager.Instance.LogAlert(
                            $"CRITICAL: Unidentified vessel {ship.vesselName} penetrated Restricted Naval Zone!",
                            ThreatLevel.Critical,
                            ship
                        );

                        // Automatically dispatch closest patrol boat to intercept!
                        DispatchPatrolBoatToIntercept(ship);
                    }
                }
                else if (ship.vesselType == VesselType.Fishing || ship.vesselType == VesselType.Cargo)
                {
                    // Commercial ships entering restricted zones is a High threat
                    UpdateMaxThreat(ref maxLevel, ThreatLevel.High);
                    
                    if (!activeAlertKeys.Contains(alertKey))
                    {
                        activeAlertKeys.Add(alertKey);
                        FleetManager.Instance.LogAlert(
                            $"WARNING: Commercial vessel {ship.vesselName} strayed into Restricted Zone.",
                            ThreatLevel.High,
                            ship
                        );
                    }
                }
            }
            else
            {
                // Clear key if vessel exited
                activeAlertKeys.Remove($"{ship.vesselName}_restricted_intrusion");
            }
        }

        private void CheckUnexpectedHaltInLane(ShipAgent ship, ref ThreatLevel maxLevel)
        {
            // Only care about cargo ships or vessels in lanes
            if (ship.vesselType == VesselType.Cargo && ship.currentSpeedKnots < loiterSpeedThresholdKnots)
            {
                // Cargo ships shouldn't stop mid-sea unless docked
                if (ship.operationalState != "Docked" && !ship.operationalState.StartsWith("Docked at"))
                {
                    string alertKey = $"{ship.vesselName}_halted_in_lane";
                    UpdateMaxThreat(ref maxLevel, ThreatLevel.Medium);

                    if (!activeAlertKeys.Contains(alertKey))
                    {
                        activeAlertKeys.Add(alertKey);
                        FleetManager.Instance.LogAlert(
                            $"ALERT: Cargo ship {ship.vesselName} stalled in active shipping corridor.",
                            ThreatLevel.Medium,
                            ship
                        );
                    }
                }
            }
            else
            {
                activeAlertKeys.Remove($"{ship.vesselName}_halted_in_lane");
            }
        }

        private void CheckCollisionRisk(ShipAgent shipA, ShipAgent shipB, ref ThreatLevel maxLevel)
        {
            float dist = Vector3.Distance(shipA.transform.position, shipB.transform.position);
            if (dist < collisionDistanceThreshold)
            {
                // Calculate closing speed / vector alignment
                Vector3 relVel = shipA.transform.forward * (shipA.currentSpeedKnots * 0.514f) - 
                                 shipB.transform.forward * (shipB.currentSpeedKnots * 0.514f);
                
                // If closing or already extremely close
                if (dist < collisionDistanceThreshold * 0.5f || Vector3.Dot(relVel, shipB.transform.position - shipA.transform.position) > 0f)
                {
                    string alertKey = $"collision_{shipA.vesselName}_{shipB.vesselName}";
                    
                    ThreatLevel threat = ThreatLevel.High;
                    UpdateMaxThreat(ref maxLevel, threat);

                    if (!activeAlertKeys.Contains(alertKey))
                    {
                        activeAlertKeys.Add(alertKey);
                        FleetManager.Instance.LogAlert(
                            $"COLLISION RISK: {shipA.vesselName} and {shipB.vesselName} close proximity ({dist:F1}m). Adjusting courses.",
                            threat,
                            shipA
                        );
                    }
                }
            }
            else
            {
                activeAlertKeys.Remove($"collision_{shipA.vesselName}_{shipB.vesselName}");
            }
        }

        private void DispatchPatrolBoatToIntercept(ShipAgent intruder)
        {
            List<ShipAgent> vessels = FleetManager.Instance.GetAllVessels();
            PatrolBoatAI closestPatrol = null;
            float closestDist = float.MaxValue;

            foreach (var ship in vessels)
            {
                if (ship.vesselType == VesselType.Patrol)
                {
                    PatrolBoatAI patrol = ship.GetComponent<PatrolBoatAI>();
                    if (patrol != null && !patrol.IsIntercepting)
                    {
                        float dist = Vector3.Distance(patrol.transform.position, intruder.transform.position);
                        if (dist < closestDist)
                        {
                            closestDist = dist;
                            closestPatrol = patrol;
                        }
                    }
                }
            }

            if (closestPatrol != null)
            {
                closestPatrol.StartIntercept(intruder);
                FleetManager.Instance.LogAlert(
                    $"DEPLOYED: {closestPatrol.vesselName} dispatched to intercept intruder {intruder.vesselName}.",
                    ThreatLevel.High,
                    closestPatrol
                );
            }
        }

        private void UpdateMaxThreat(ref ThreatLevel currentMax, ThreatLevel newLevel)
        {
            if ((int)newLevel > (int)currentMax)
            {
                currentMax = newLevel;
            }
        }

        public void ClearAlertKeys()
        {
            activeAlertKeys.Clear();
        }
    }
}
