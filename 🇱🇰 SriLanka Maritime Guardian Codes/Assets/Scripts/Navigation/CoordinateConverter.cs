using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Singleton script converting Latitude and Longitude coordinates to Unity 3D engine world units.
    /// Uses standard Mercator projection scale approximations suitable for Sri Lanka (latitude 6-10N).
    /// </summary>
    public class CoordinateConverter : MonoBehaviour
    {
        public static CoordinateConverter Instance { get; private set; }

        [Header("GIS Origin Center")]
        [Tooltip("Longitude corresponding to Unity X = 0")]
        public float centerLongitude = 80.7f; // Approx longitude center of Sri Lanka
        [Tooltip("Latitude corresponding to Unity Z = 0")]
        public float centerLatitude = 7.9f;   // Approx latitude center of Sri Lanka

        [Header("Physical Scaling")]
        [Tooltip("Unity units per geographic degree of Latitude (~111,000 meters)")]
        public float unitsPerLatitudeDegree = 111120f;
        
        private float unitsPerLongitudeDegree;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                CalculateScaling();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void CalculateScaling()
        {
            // Longitude spacing shrinks as we move away from the equator:
            // dist = 111320 * cos(latitude)
            float latRad = centerLatitude * Mathf.Deg2Rad;
            unitsPerLongitudeDegree = unitsPerLatitudeDegree * Mathf.Cos(latRad);
        }

        /// <summary>
        /// Converts Latitude and Longitude to a 3D Unity position.
        /// </summary>
        /// <param name="longitude">GPS Longitude</param>
        /// <param name="latitude">GPS Latitude</param>
        public Vector3 GeographicToUnity(float longitude, float latitude)
        {
            float x = (longitude - centerLongitude) * unitsPerLongitudeDegree;
            float z = (latitude - centerLatitude) * unitsPerLatitudeDegree;
            return new Vector3(x, 0f, z);
        }

        /// <summary>
        /// Converts a 3D Unity position into geographic coordinates.
        /// Returns Vector2: X = Longitude, Y = Latitude.
        /// </summary>
        public Vector2 UnityToGeographic(Vector3 unityPosition)
        {
            float lon = (unityPosition.x / unitsPerLongitudeDegree) + centerLongitude;
            float lat = (unityPosition.z / unitsPerLatitudeDegree) + centerLatitude;
            return new Vector2(lon, lat);
        }
    }
}
