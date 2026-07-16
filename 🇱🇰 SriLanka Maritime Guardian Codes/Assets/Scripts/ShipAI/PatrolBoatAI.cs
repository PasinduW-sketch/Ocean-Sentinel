using System.Collections.Generic;
using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Navy Patrol Boat behavior.
    /// Follows designated military routes, intercepts targets, and acts on operational manual overrides.
    /// </summary>
    public class PatrolBoatAI : ShipAgent
    {
        [Header("Patrol Configuration")]
        public string assignedPatrolSector = "Sector Alpha";
        public List<Vector2> basePatrolRoute = new List<Vector2>();
        
        [Header("Security Intercept Parameters")]
        public ShipAgent interceptTarget = null;
        public float interceptDistanceThreshold = 15f;

        private List<Vector2> savedPatrolRoute = new List<Vector2>();
        private int savedWaypointIndex = -1;
        private bool isIntercepting = false;

        public bool IsIntercepting => isIntercepting;

        protected override void Start()
        {
            vesselType = VesselType.Patrol;
            maxSpeedKnots = 26f;
            targetSpeedKnots = 16f;
            fuelBurnRatePerHour = 3.0f;
            turnRateDegreesPerSec = 12f;
            
            base.Start();

            InitializePatrolRoute();
            ResumePatrol();
        }

        protected override void Update()
        {
            base.Update();

            if (isIntercepting)
            {
                UpdateInterceptLocation();
            }
        }

        private void InitializePatrolRoute()
        {
            if (basePatrolRoute.Count == 0 && MaritimeMap.Instance != null)
            {
                basePatrolRoute = MaritimeMap.Instance.GetPatrolSectorRoute(assignedPatrolSector);
            }
        }

        /// <summary>
        /// Command the patrol vessel to intercept an intruder ship.
        /// </summary>
        public void StartIntercept(ShipAgent target)
        {
            if (target == null) return;

            // If we are already intercepting someone else, don't override unless higher threat
            if (isIntercepting && target == interceptTarget) return;

            // Save our current route to resume later
            if (!isIntercepting)
            {
                savedPatrolRoute = new List<Vector2>(waypoints);
                savedWaypointIndex = currentWaypointIndex;
            }

            interceptTarget = target;
            isIntercepting = true;
            operationalState = "INTERCEPTING TARGET";
            targetSpeedKnots = maxSpeedKnots; // Go full speed!

            // Navigate immediately to target's current location
            RerouteToSingleDestination(new Vector2((float)target.longitude, (float)target.latitude), "Intruder Track");
        }

        private void UpdateInterceptLocation()
        {
            if (interceptTarget == null)
            {
                CancelIntercept();
                return;
            }

            // Periodically refresh the intercept destination to chase the moving intruder
            Vector2 targetCoords = new Vector2((float)interceptTarget.longitude, (float)interceptTarget.latitude);
            
            // Check if we are close enough to "intercept" / investigate
            float distance = Vector3.Distance(transform.position, interceptTarget.transform.position);
            if (distance <= interceptDistanceThreshold)
            {
                TriggerBoardingAction();
                return;
            }

            // Update destination coordinate if it moved significantly
            if (waypoints.Count > 0)
            {
                waypoints[0] = targetCoords;
            }
            else
            {
                RerouteToSingleDestination(targetCoords, "Intruder Track");
            }
        }

        private void TriggerBoardingAction()
        {
            operationalState = "Boarding / Investigating";
            targetSpeedKnots = 0f;
            isIntercepting = false;

            // Log details and alert target about inspection
            if (FleetManager.Instance != null)
            {
                FleetManager.Instance.LogAlert(
                    $"Boarding party dispatched by {vesselName} to inspect {interceptTarget.vesselName}.",
                    ThreatLevel.Medium,
                    this
                );
            }

            // Instruct the target to slow down or halt for investigation
            var targetUnknown = interceptTarget.GetComponent<UnknownVesselAI>();
            if (targetUnknown != null)
            {
                targetUnknown.OrderToHalt(6f);
            }

            // Finish boarding investigation in 6 seconds and resume patrol
            Invoke(nameof(ResumePatrol), 6f);
        }

        public void CancelIntercept()
        {
            isIntercepting = false;
            interceptTarget = null;
            ResumePatrol();
        }

        private void ResumePatrol()
        {
            interceptTarget = null;
            isIntercepting = false;
            operationalState = "Patrol Cruise";
            targetSpeedKnots = maxSpeedKnots * 0.6f;

            if (savedPatrolRoute.Count > 0)
            {
                waypoints = new List<Vector2>(savedPatrolRoute);
                currentWaypointIndex = savedWaypointIndex >= 0 ? savedWaypointIndex : 0;
            }
            else if (basePatrolRoute.Count > 0)
            {
                SetWaypointPath(basePatrolRoute, assignedPatrolSector);
            }
            else
            {
                // Fallback wandering
                Vector2 centerCoords = MaritimeMap.Instance != null ? MaritimeMap.Instance.GetPortCoordinate("Trincomalee") : new Vector2(81.2f, 8.5f);
                RerouteToSingleDestination(centerCoords + new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f)), "Sector Patrol");
            }
        }

        protected override void OnRouteComplete()
        {
            if (isIntercepting)
            {
                // Reached position, but target isn't there or boarding didn't trigger, cancel
                CancelIntercept();
            }
            else
            {
                // Looping patrol routes
                if (basePatrolRoute.Count > 0)
                {
                    currentWaypointIndex = 0; // Restart loop
                    operationalState = "Patrol Loop";
                }
                else
                {
                    base.OnRouteComplete();
                }
            }
        }
    }
}
