using System.Collections.Generic;
using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Unknown Vessel behavior class.
    /// Wanders unpredictably, violates shipping rules, and enters restricted security zones.
    /// </summary>
    public class UnknownVesselAI : ShipAgent
    {
        [Header("Suspicion Settings")]
        public float loiterTimerMax = 12f;
        public bool isSuspiciousBehaviorActive = true;
        
        private float loiterTimer = 0f;
        private bool isHalted = false;
        private float haltTimer = 0f;
        private float haltDuration = 0f;
        private Vector2 currentRandomTarget;

        protected override void Start()
        {
            vesselType = VesselType.Unknown;
            maxSpeedKnots = 18f;
            targetSpeedKnots = 10f;
            fuelBurnRatePerHour = 1.2f;
            turnRateDegreesPerSec = 14f;

            base.Start();
            
            WanderUnpredictably();
        }

        protected override void Update()
        {
            if (isHalted)
            {
                haltTimer += Time.deltaTime;
                if (haltTimer >= haltDuration)
                {
                    ResumeFromHalt();
                }
                else
                {
                    // Remain stopped
                    currentSpeedKnots = Mathf.MoveTowards(currentSpeedKnots, 0f, Time.deltaTime * 3f);
                    transform.Translate(Vector3.forward * (currentSpeedKnots * 0.514f) * Time.deltaTime);
                    SyncCoordinatesWithPosition();
                    return; // Bypass standard base.Update() logic while halted
                }
            }

            base.Update();

            // Periodic checking of wandering
            if (waypoints.Count == 0 || currentWaypointIndex == -1)
            {
                loiterTimer += Time.deltaTime;
                if (loiterTimer >= loiterTimerMax)
                {
                    loiterTimer = 0f;
                    WanderUnpredictably();
                }
            }
        }

        private void WanderUnpredictably()
        {
            if (isHalted) return;

            operationalState = "Unidentified Track";
            targetSpeedKnots = Random.Range(6f, maxSpeedKnots);

            // Generate a random geographic point inside our map boundaries (Sri Lanka region)
            float minLon = 79.2f;
            float maxLon = 82.3f;
            float minLat = 5.4f;
            float maxLat = 10.2f;

            // Introduce high probability of wandering near restricted military zones
            if (isSuspiciousBehaviorActive && Random.value > 0.4f && MaritimeMap.Instance != null)
            {
                // Head near a restricted zone
                Vector2 zoneCenter = MaritimeMap.Instance.restrictedZoneCenter;
                float radius = MaritimeMap.Instance.restrictedZoneRadiusInDegrees;
                
                // Position close to or inside the zone
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float offset = Random.Range(0f, radius * 1.5f);
                currentRandomTarget = zoneCenter + new Vector2(Mathf.Cos(angle) * offset, Mathf.Sin(angle) * offset);
                destinationName = "Suspicious Heading";
            }
            else
            {
                currentRandomTarget = new Vector2(Random.Range(minLon, maxLon), Random.Range(minLat, maxLat));
                destinationName = "Wandering Trace";
            }

            RerouteToSingleDestination(currentRandomTarget, destinationName);
        }

        /// <summary>
        /// Command the vessel to stop immediately (called by Patrol boats during intercept).
        /// </summary>
        public void OrderToHalt(float duration)
        {
            isHalted = true;
            haltTimer = 0f;
            haltDuration = duration;
            operationalState = "HALTED BY NAVY";
            targetSpeedKnots = 0f;
        }

        private void ResumeFromHalt()
        {
            isHalted = false;
            operationalState = "Resuming Track";
            WanderUnpredictably();
        }

        protected override void OnRouteComplete()
        {
            operationalState = "Loitering / Drifting";
            targetSpeedKnots = 0f;
            loiterTimer = 0f;
        }
    }
}
