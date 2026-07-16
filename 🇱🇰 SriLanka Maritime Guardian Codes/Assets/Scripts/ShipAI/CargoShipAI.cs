using System.Collections.Generic;
using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Cargo ship behavior class. 
    /// Standard operations from port-to-port using shipping lanes, obeying collision rules.
    /// </summary>
    public class CargoShipAI : ShipAgent
    {
        [Header("Cargo Configuration")]
        public string currentPort = "Colombo";
        public string nextDestinationPort = "Hambantota";
        
        [Header("Collision Avoidance")]
        public float obstacleCheckRadius = 15f;
        public float avoidanceStrength = 15f;
        
        private float repathTimer = 0f;
        private const float RepathCooldown = 5f;

        protected override void Start()
        {
            vesselType = VesselType.Cargo;
            maxSpeedKnots = 16f;
            targetSpeedKnots = 12f;
            fuelBurnRatePerHour = 2.0f;
            turnRateDegreesPerSec = 4f; // Large cargo ships turn slowly
            
            base.Start();
            
            if (waypoints.Count == 0)
            {
                RouteToNextPort();
            }
        }

        protected override void Update()
        {
            base.Update();

            // Collision Avoidance check every few frames
            repathTimer += Time.deltaTime;
            if (repathTimer >= 0.5f)
            {
                repathTimer = 0f;
                ApplyCollisionAvoidance();
            }
        }

        private void RouteToNextPort()
        {
            if (MaritimeMap.Instance == null) return;

            // Get shipping lane from currentPort to nextDestinationPort
            List<Vector2> lane = MaritimeMap.Instance.GetShippingLane(currentPort, nextDestinationPort);
            if (lane != null && lane.Count > 0)
            {
                SetWaypointPath(lane, nextDestinationPort);
                operationalState = "Cargo Voyage";
            }
        }

        protected override void OnRouteComplete()
        {
            currentPort = nextDestinationPort;
            
            // Cycle destinations: Colombo -> Hambantota -> Trincomalee -> Colombo...
            if (currentPort == "Colombo")
                nextDestinationPort = "Hambantota";
            else if (currentPort == "Hambantota")
                nextDestinationPort = "Trincomalee";
            else
                nextDestinationPort = "Colombo";

            operationalState = $"Docked at {currentPort}";
            
            // Stay docked for a short simulated duration (e.g. 5 seconds) then set sail
            Invoke(nameof(RefuelAndSetSail), 5f);
        }

        private void RefuelAndSetSail()
        {
            Refuel();
            RouteToNextPort();
        }

        /// <summary>
        /// Simple collision avoidance steering (Starboard avoidance rule)
        /// </summary>
        private void ApplyCollisionAvoidance()
        {
            if (currentWaypointIndex == -1 || waypoints.Count == 0) return;

            // Look ahead for other ships
            RaycastHit hit;
            Vector3 forwardRay = transform.forward * obstacleCheckRadius;
            
            // Layer mask for ships (usually we tag or put ships in a Layer)
            // For general simulation, check sphere collider overlaps
            Collider[] hits = Physics.OverlapSphere(transform.position + transform.forward * (obstacleCheckRadius / 2f), obstacleCheckRadius / 2f);
            
            foreach (var col in hits)
            {
                if (col.gameObject == this.gameObject) continue;

                ShipAgent otherShip = col.GetComponent<ShipAgent>();
                if (otherShip != null)
                {
                    // Collision risk detected!
                    Vector3 toOther = col.transform.position - transform.position;
                    
                    // Starboard rule: Steer to the right (starboard) to avoid head-on colliders
                    float angle = Vector3.Angle(transform.forward, toOther);
                    if (angle < 45f)
                    {
                        // Slow down target speed immediately
                        targetSpeedKnots = maxSpeedKnots * 0.3f;
                        operationalState = "Avoiding Collision";
                        
                        // Steer away
                        Vector3 rightSteer = transform.right * avoidanceStrength;
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(transform.forward + rightSteer), turnRateDegreesPerSec * Time.deltaTime * 2);
                        return;
                    }
                }
            }

            // Resume normal cruising speed if clear
            if (operationalState == "Avoiding Collision")
            {
                operationalState = "Cargo Voyage";
                targetSpeedKnots = maxSpeedKnots * 0.75f;
            }
        }
    }
}
