using System.Collections.Generic;
using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Base class for all simulated vessels in the command center.
    /// Tracks geographic coordinate telemetry, fuel, speed, and path waypoints.
    /// </summary>
    public class ShipAgent : MonoBehaviour
    {
        [Header("Telemetry Identification")]
        public string vesselName = "UNNAMED VESSEL";
        public VesselType vesselType = VesselType.Cargo;

        [Header("Detailed Maritime Telemetry")]
        public string mmsiId = "UNTRACKED";
        public string imoRef = "UNREGISTERED";
        public string callSign = "NONE";
        public string flagRegistry = "🏳️ Unflagged";
        public string draftBeam = "0.8m / 3.5m";
        public string cargoClass = "Unknown Telemetry";

        [Header("Naval Telecom Signals")]
        public string radioFreq = "Ch 16 (156.8 MHz)";
        public string satcomLink = "Inmarsat-C";
        public string comsecInfo = "AES-256 SECURE";
        public string signalQuality = "95% (-72 dBm)";

        [Header("Geographic Coordinates (GPS)")]
        public double latitude = 6.0;   // Sri Lanka Coast bounds roughly 5.9N - 9.9N
        public double longitude = 80.0; // Sri Lanka Coast bounds roughly 79.5E - 82.0E
        public float heading = 0f;      // In degrees (0 = North, 90 = East, etc.)

        [Header("Physical Constraints")]
        public float currentSpeedKnots = 12f;
        public float targetSpeedKnots = 12f;
        public float maxSpeedKnots = 25f;
        public float turnRateDegreesPerSec = 10f;

        [Header("Fuel Management")]
        public float currentFuel = 100f;
        public float maxFuel = 100f;
        public float fuelBurnRatePerHour = 1.5f;

        [Header("Navigation Path")]
        public List<Vector2> waypoints = new List<Vector2>(); // Coordinates (X = Lon, Y = Lat)
        public int currentWaypointIndex = -1;
        public string destinationName = "Wandering";
        
        [Header("Status & History")]
        public string operationalState = "Idle";
        public List<Vector2> routeHistory = new List<Vector2>();
        public float historyUpdateInterval = 10f; // Seconds between history points
        
        private float historyTimer = 0f;
        private bool isSelected = false;

        public bool IsSelected => isSelected;

        protected virtual void Start()
        {
            // Set initial position based on Lat/Lon
            SyncPositionWithCoordinates();
            
            // Record start coordinate to history
            RecordRouteHistory();
        }

        protected virtual void Update()
        {
            // 1. Consume Fuel
            ConsumeFuel(Time.deltaTime);

            // 2. Handle Waypoint Navigation
            NavigateWaypoints();

            // 3. Keep Transform and Coordinates Synced
            SyncCoordinatesWithPosition();
            
            // 4. Update Heading Visuals
            UpdateHeading();

            // 5. Update history
            historyTimer += Time.deltaTime;
            if (historyTimer >= historyUpdateInterval)
            {
                historyTimer = 0f;
                RecordRouteHistory();
            }
        }

        /// <summary>
        /// Translates Unity 3D World position back into Latitude and Longitude coordinates.
        /// </summary>
        public void SyncCoordinatesWithPosition()
        {
            if (CoordinateConverter.Instance != null)
            {
                Vector2 latLon = CoordinateConverter.Instance.UnityToGeographic(transform.position);
                latitude = latLon.y;
                longitude = latLon.x;
            }
        }

        /// <summary>
        /// Translates Latitude and Longitude into Unity 3D space and snaps the transform.
        /// </summary>
        public void SyncPositionWithCoordinates()
        {
            if (CoordinateConverter.Instance != null)
            {
                transform.position = CoordinateConverter.Instance.GeographicToUnity((float)longitude, (float)latitude);
            }
        }

        private void NavigateWaypoints()
        {
            if (currentFuel <= 0f)
            {
                operationalState = "NO FUEL";
                targetSpeedKnots = 0f;
                currentSpeedKnots = Mathf.MoveTowards(currentSpeedKnots, 0f, Time.deltaTime * 0.5f);
                return;
            }

            if (waypoints.Count == 0 || currentWaypointIndex < 0 || currentWaypointIndex >= waypoints.Count)
            {
                // No active coordinates path, drift slightly or stay idle
                currentSpeedKnots = Mathf.MoveTowards(currentSpeedKnots, targetSpeedKnots, Time.deltaTime);
                return;
            }

            Vector2 targetCoordinate = waypoints[currentWaypointIndex];
            Vector3 targetPosition = CoordinateConverter.Instance.GeographicToUnity(targetCoordinate.x, targetCoordinate.y);
            
            // Ignore height differences in flat sea calculations
            targetPosition.y = transform.position.y;

            Vector3 direction = targetPosition - transform.position;
            float distance = direction.magnitude;

            // Arrived at current waypoint threshold
            if (distance < 5.0f)
            {
                currentWaypointIndex++;
                if (currentWaypointIndex >= waypoints.Count)
                {
                    // Finished route
                    currentWaypointIndex = -1;
                    waypoints.Clear();
                    OnRouteComplete();
                }
                return;
            }

            // Interpolate Speed
            currentSpeedKnots = Mathf.MoveTowards(currentSpeedKnots, targetSpeedKnots, Time.deltaTime * 2f);
            float speedMetresPerSec = currentSpeedKnots * 0.514f; // 1 knot = 0.514 m/s
            
            // Adjust Speed depending on weather
            if (WeatherManager.Instance != null)
            {
                speedMetresPerSec *= WeatherManager.Instance.GetSpeedMultiplier(vesselType);
            }

            // Steer towards target waypoint
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnRateDegreesPerSec * Time.deltaTime);

            // Move forward
            transform.Translate(Vector3.forward * speedMetresPerSec * Time.deltaTime);
        }

        private void UpdateHeading()
        {
            // In Unity, North is Vector3.forward (0 deg), East is Vector3.right (90 deg)
            // Calculating standard compass heading from rotation
            float rawAngle = transform.eulerAngles.y;
            heading = (rawAngle + 360f) % 360f;
        }

        private void ConsumeFuel(float deltaTime)
        {
            if (currentFuel > 0f)
            {
                float speedFactor = (currentSpeedKnots / maxSpeedKnots);
                // Fuel burn increases at higher speed ratios
                float actualBurnRate = fuelBurnRatePerHour * (1.0f + speedFactor * speedFactor) / 3600f; 
                
                // Accelerate simulation time mapping
                if (WeatherManager.Instance != null)
                {
                    actualBurnRate *= WeatherManager.Instance.SimulationSpeed;
                }

                currentFuel -= actualBurnRate * deltaTime * 100f; // Scale up consumption for simulation visibility
                if (currentFuel < 0f) currentFuel = 0f;
            }
        }

        private void RecordRouteHistory()
        {
            routeHistory.Add(new Vector2((float)longitude, (float)latitude));
            if (routeHistory.Count > 100)
            {
                routeHistory.RemoveAt(0); // Cap history at 100 points
            }
        }

        protected virtual void OnRouteComplete()
        {
            operationalState = "Arrived / Idle";
            targetSpeedKnots = 0f;
        }

        public void SetWaypointPath(List<Vector2> pathCoordinates, string destName)
        {
            waypoints = new List<Vector2>(pathCoordinates);
            destinationName = destName;
            if (waypoints.Count > 0)
            {
                currentWaypointIndex = 0;
                operationalState = "Navigating";
                targetSpeedKnots = maxSpeedKnots * 0.7f; // Default cruising speed
            }
            else
            {
                currentWaypointIndex = -1;
                operationalState = "Idle";
                targetSpeedKnots = 0f;
            }
        }

        public void RerouteToSingleDestination(Vector2 destinationCoordinate, string destName)
        {
            List<Vector2> singlePointPath = new List<Vector2> { destinationCoordinate };
            SetWaypointPath(singlePointPath, destName);
        }

        public void SelectVessel(bool selected)
        {
            isSelected = selected;
            // Optionally, enable visual components (rings/decals) under the GameObject here
        }

        public void Refuel()
        {
            currentFuel = maxFuel;
            if (operationalState == "NO FUEL")
            {
                operationalState = "Refueled / Idle";
            }
        }

        /// <summary>
        /// Calculates Estimated Time of Arrival (ETA) in simulated minutes.
        /// </summary>
        public string GetETAString()
        {
            if (currentWaypointIndex < 0 || waypoints.Count == 0) return "N/A";
            
            float totalDistance = 0f;
            Vector3 currentPos = transform.position;
            
            for (int i = currentWaypointIndex; i < waypoints.Count; i++)
            {
                Vector3 wpPos = CoordinateConverter.Instance.GeographicToUnity(waypoints[i].x, waypoints[i].y);
                wpPos.y = currentPos.y;
                totalDistance += Vector3.Distance(currentPos, wpPos);
                currentPos = wpPos;
            }

            float speedMetresPerSec = currentSpeedKnots * 0.514f;
            if (speedMetresPerSec <= 0.1f) return "Infinite";

            float timeSec = totalDistance / speedMetresPerSec;
            float minutes = timeSec / 60f;

            // Scale by simulation speed factor
            if (WeatherManager.Instance != null && WeatherManager.Instance.SimulationSpeed > 0)
            {
                minutes /= WeatherManager.Instance.SimulationSpeed;
            }

            if (minutes < 1f) return "Under a min";
            return $"{(int)minutes}m";
        }
    }
}
