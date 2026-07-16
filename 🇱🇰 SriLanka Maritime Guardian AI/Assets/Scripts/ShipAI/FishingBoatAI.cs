using System.Collections.Generic;
using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Fishing Boat behavior class.
    /// Operates inside designated fishing zones, returning to port when fuel is low or cargo is full.
    /// </summary>
    public class FishingBoatAI : ShipAgent
    {
        [Header("Fishing State Parameters")]
        public string homePort = "Hambantota";
        public string designatedFishingZone = "Zone South";
        public float fishingDurationSeconds = 60f; // Time spent fishing before return
        public float fuelThresholdPercent = 30f;
        
        private float fishingTimer = 0f;
        private bool isFishing = false;
        private Vector2 activeZoneCenter;
        private float activeZoneRadius;

        protected override void Start()
        {
            vesselType = VesselType.Fishing;
            maxSpeedKnots = 10f;
            targetSpeedKnots = 8f;
            fuelBurnRatePerHour = 0.8f;
            turnRateDegreesPerSec = 15f; // Small boats turn quickly
            
            base.Start();
            
            InitializeFishingZone();
            HeadToFishingZone();
        }

        protected override void Update()
        {
            base.Update();

            if (isFishing)
            {
                fishingTimer += Time.deltaTime;
                if (fishingTimer >= fishingDurationSeconds || (currentFuel / maxFuel * 100f) < fuelThresholdPercent)
                {
                    // Stop fishing and head to port
                    isFishing = false;
                    fishingTimer = 0f;
                    ReturnToPort();
                }
                else if (currentWaypointIndex == -1 || waypoints.Count == 0)
                {
                    // Generate another random fishing coordinate in zone
                    WanderInFishingZone();
                }
            }
            else
            {
                // Check if we need to return to port immediately due to low fuel
                if ((currentFuel / maxFuel * 100f) < fuelThresholdPercent && operationalState != "Returning to Port" && operationalState != "Docked")
                {
                    ReturnToPort();
                }
            }
        }

        private void InitializeFishingZone()
        {
            if (MaritimeMap.Instance != null)
            {
                // Retrieve coordinates boundary of designated fishing zone
                MaritimeMap.ZoneData zone = MaritimeMap.Instance.GetFishingZoneData(designatedFishingZone);
                activeZoneCenter = zone.centerCoordinate;
                activeZoneRadius = zone.radiusInDegrees;
            }
            else
            {
                // Fallback coordinates
                activeZoneCenter = new Vector2(80.5f, 5.5f); // South of Sri Lanka
                activeZoneRadius = 0.2f;
            }
        }

        private void HeadToFishingZone()
        {
            isFishing = false;
            operationalState = "Transit to Fishing Grounds";
            targetSpeedKnots = maxSpeedKnots * 0.8f;
            
            // Navigate directly to the center of the fishing zone
            RerouteToSingleDestination(activeZoneCenter, designatedFishingZone);
        }

        private void WanderInFishingZone()
        {
            isFishing = true;
            operationalState = "Fishing Trawl";
            targetSpeedKnots = maxSpeedKnots * 0.4f; // Trawling is slow speed

            // Pick a random coordinate within radius of active center
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float distance = Random.Range(0f, activeZoneRadius);
            Vector2 randomPoint = activeZoneCenter + new Vector2(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance);

            RerouteToSingleDestination(randomPoint, "Fishing Trawl Area");
        }

        private void ReturnToPort()
        {
            isFishing = false;
            operationalState = "Returning to Port";
            targetSpeedKnots = maxSpeedKnots * 0.9f; // Head back quickly

            Vector2 portCoordinate;
            if (MaritimeMap.Instance != null)
            {
                portCoordinate = MaritimeMap.Instance.GetPortCoordinate(homePort);
            }
            else
            {
                portCoordinate = new Vector2(80.21f, 6.12f); // Hambantota
            }

            RerouteToSingleDestination(portCoordinate, homePort);
        }

        protected override void OnRouteComplete()
        {
            if (operationalState == "Returning to Port")
            {
                operationalState = "Docked";
                targetSpeedKnots = 0f;
                
                // Dock and refuel
                Invoke(nameof(CompleteDockingCycle), 6f);
            }
            else if (operationalState == "Transit to Fishing Grounds")
            {
                // Arrived at fishing grounds, start trawling
                WanderInFishingZone();
            }
        }

        private void CompleteDockingCycle()
        {
            Refuel();
            
            // Randomly pick a new fishing zone occasionally to show dynamic behavior
            if (MaritimeMap.Instance != null)
            {
                var zones = MaritimeMap.Instance.GetFishingZoneNames();
                if (zones.Count > 0)
                {
                    designatedFishingZone = zones[Random.Range(0, zones.Count)];
                    InitializeFishingZone();
                }
            }
            
            HeadToFishingZone();
        }
    }
}
