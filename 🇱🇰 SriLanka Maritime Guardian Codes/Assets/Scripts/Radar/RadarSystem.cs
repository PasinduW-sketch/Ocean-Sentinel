using System.Collections.Generic;
using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Implements radar sweeping and detection. 
    /// Tracks all targets within range, drives visual sweep angles, and outputs blip relative vectors for the UI overlay.
    /// </summary>
    public class RadarSystem : MonoBehaviour
    {
        public static RadarSystem Instance { get; private set; }

        [Header("Radar Specifications")]
        public float detectionRadius = 150f; // Range in Unity world units
        public float sweepSpeedDegreesPerSec = 90f;
        public bool mountOnPatrolShip = false;
        public ShipAgent parentShip = null;

        [Header("Detected Telemetry")]
        public List<ShipAgent> detectedVessels = new List<ShipAgent>();

        private float currentSweepAngle = 0f;
        private float scanCooldown = 0.5f;
        private float scanTimer = 0f;

        public float CurrentSweepAngle => currentSweepAngle;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
        }

        private void Update()
        {
            // 1. Rotate sweep line angle
            float timeMult = WeatherManager.Instance != null ? WeatherManager.Instance.SimulationSpeed : 1f;
            currentSweepAngle = (currentSweepAngle + sweepSpeedDegreesPerSec * Time.deltaTime * timeMult) % 360f;

            // If mounted on a ship, follow it
            if (mountOnPatrolShip && parentShip != null)
            {
                transform.position = parentShip.transform.position;
            }

            // 2. Perform sensor scans
            scanTimer += Time.deltaTime;
            if (scanTimer >= scanCooldown)
            {
                scanTimer = 0f;
                PerformRadarScan();
            }
        }

        private void PerformRadarScan()
        {
            detectedVessels.Clear();

            // Perform check in a sphere around radar position
            Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRadius);
            foreach (var col in colliders)
            {
                ShipAgent ship = col.GetComponent<ShipAgent>();
                if (ship != null && ship.gameObject != this.gameObject)
                {
                    // Weather affects detection radius (e.g. storm or heavy fog reduces sensor range)
                    float activeRange = detectionRadius;
                    if (WeatherManager.Instance != null)
                    {
                        activeRange *= WeatherManager.Instance.GetRadarRangeMultiplier();
                    }

                    float dist = Vector3.Distance(transform.position, ship.transform.position);
                    if (dist <= activeRange)
                    {
                        detectedVessels.Add(ship);
                    }
                }
            }
        }

        /// <summary>
        /// Converts the relative world position of a detected target into normalized coordinates (-1 to 1) 
        /// matching the UI radar circular scope vector bounds.
        /// </summary>
        public Vector2 GetRelativeTargetPosition(ShipAgent ship)
        {
            Vector3 relativePos = ship.transform.position - transform.position;
            
            // Normalize relative to maximum detection radius
            float x = relativePos.x / detectionRadius;
            float y = relativePos.z / detectionRadius; // Z is forward/north in Unity, maps to Y in 2D UI
            
            // Clamped within circular bounds
            Vector2 relativeVec = new Vector2(x, y);
            if (relativeVec.magnitude > 1f)
            {
                relativeVec = relativeVec.normalized;
            }
            return relativeVec;
        }

        private void OnDrawGizmosSelected()
        {
            // Draw radar boundary circle in Editor view
            Gizmos.color = new Color(0f, 0.8f, 0.8f, 0.15f);
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}
