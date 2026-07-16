using System.Collections.Generic;
using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Configuration registry representing the Sri Lanka coastal map, ports, shipping lanes,
    /// fishing zones, and restricted military boundaries. Also handles camera views controls.
    /// </summary>
    public class MaritimeMap : MonoBehaviour
    {
        public static MaritimeMap Instance { get; private set; }

        [System.Serializable]
        public struct ZoneData
        {
            public string zoneName;
            public Vector2 centerCoordinate; // X = Lon, Y = Lat
            public float radiusInDegrees;
        }

        [Header("Ports Configuration (Lon, Lat)")]
        public Vector2 colomboPort = new Vector2(79.8612f, 6.9271f);
        public Vector2 hambantotaPort = new Vector2(81.1218f, 6.1248f);
        public Vector2 trincomaleePort = new Vector2(81.2152f, 8.5873f);

        [Header("Zone Bounds (Lon, Lat)")]
        public List<ZoneData> fishingZones = new List<ZoneData>();
        
        [Header("Restricted Base Boundary")]
        public Vector2 restrictedZoneCenter = new Vector2(79.70f, 7.15f); // Near Colombo naval base
        public float restrictedZoneRadiusInDegrees = 0.18f;

        [Header("Camera Control System")]
        public Camera mainCamera;
        public Transform radarRoomCamAnchor;
        
        public enum CameraMode { Satellite, FreeCam, ShipFollow, RadarRoom }
        public CameraMode currentCameraMode = CameraMode.Satellite;
        
        public ShipAgent followTargetShip = null;
        public float cameraMoveSpeed = 50f;
        public float cameraZoomSpeed = 100f;
        public float cameraRotationSpeed = 40f;

        private Vector3 freeCamTargetRotation = new Vector3(45f, 0f, 0f);
        private float followDistance = 40f;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }

            InitializeDefaultMapLayout();
        }

        private void InitializeDefaultMapLayout()
        {
            if (fishingZones.Count == 0)
            {
                fishingZones.Add(new ZoneData { zoneName = "Zone South", centerCoordinate = new Vector2(80.50f, 5.50f), radiusInDegrees = 0.35f });
                fishingZones.Add(new ZoneData { zoneName = "Zone East", centerCoordinate = new Vector2(81.90f, 7.30f), radiusInDegrees = 0.30f });
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
        }

        private void Update()
        {
            HandleCameraControls();
        }

        /// <summary>
        /// Provides waypoint nodes that go around the Sri Lankan coast.
        /// </summary>
        public List<Vector2> GetShippingLane(string fromPort, string toPort)
        {
            List<Vector2> lane = new List<Vector2>();

            // Convert string names to coordinates
            Vector2 start = GetPortCoordinate(fromPort);
            Vector2 end = GetPortCoordinate(toPort);

            lane.Add(start);

            // Generate coast-hugging intermediate waypoints to avoid crossing land
            if ((fromPort == "Colombo" && toPort == "Hambantota") || (fromPort == "Hambantota" && toPort == "Colombo"))
            {
                // Intermediate point at Southwest corner of Sri Lanka
                lane.Add(new Vector2(79.72f, 5.85f)); 
            }
            else if ((fromPort == "Hambantota" && toPort == "Trincomalee") || (fromPort == "Trincomalee" && toPort == "Hambantota"))
            {
                // Intermediate point at Southeast corner of Sri Lanka
                lane.Add(new Vector2(81.85f, 6.45f));
                lane.Add(new Vector2(82.02f, 7.35f));
            }
            else if ((fromPort == "Colombo" && toPort == "Trincomalee") || (fromPort == "Trincomalee" && toPort == "Colombo"))
            {
                // Wrap around south and east coasts
                lane.Add(new Vector2(79.72f, 5.85f));
                lane.Add(new Vector2(81.12f, 6.12f)); // Via Hambantota port approach
                lane.Add(new Vector2(81.85f, 6.45f));
                lane.Add(new Vector2(82.02f, 7.35f));
            }

            lane.Add(end);
            return lane;
        }

        public Vector2 GetPortCoordinate(string portName)
        {
            switch (portName)
            {
                case "Colombo": return colomboPort;
                case "Hambantota": return hambantotaPort;
                case "Trincomalee": return trincomaleePort;
                default: return colomboPort;
            }
        }

        public ZoneData GetFishingZoneData(string zoneName)
        {
            foreach (var zone in fishingZones)
            {
                if (zone.zoneName == zoneName) return zone;
            }
            return fishingZones[0];
        }

        public List<string> GetFishingZoneNames()
        {
            List<string> names = new List<string>();
            foreach (var zone in fishingZones)
            {
                names.Add(zone.zoneName);
            }
            return names;
        }

        public List<Vector2> GetPatrolSectorRoute(string sectorName)
        {
            List<Vector2> route = new List<Vector2>();

            // Generate circular patrolling route loops in territorial waters
            if (sectorName == "Sector Alpha")
            {
                // West sector (Colombo approaches)
                route.Add(new Vector2(79.40f, 7.30f));
                route.Add(new Vector2(79.60f, 7.60f));
                route.Add(new Vector2(79.80f, 7.40f));
                route.Add(new Vector2(79.60f, 7.00f));
            }
            else if (sectorName == "Sector Bravo")
            {
                // South sector (Hambantota lane defense)
                route.Add(new Vector2(80.80f, 5.80f));
                route.Add(new Vector2(81.30f, 5.75f));
                route.Add(new Vector2(81.30f, 5.40f));
                route.Add(new Vector2(80.80f, 5.40f));
            }
            else
            {
                // East sector (Trincomalee approaches)
                route.Add(new Vector2(81.30f, 8.80f));
                route.Add(new Vector2(81.80f, 8.80f));
                route.Add(new Vector2(81.80f, 8.30f));
                route.Add(new Vector2(81.30f, 8.30f));
            }
            return route;
        }

        /// <summary>
        /// Selects the camera layout mode.
        /// </summary>
        public void SetCameraMode(CameraMode mode)
        {
            currentCameraMode = mode;
            if (mainCamera == null) return;

            switch (mode)
            {
                case CameraMode.Satellite:
                    mainCamera.transform.position = new Vector3(0f, 400f, 0f);
                    mainCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    break;
                case CameraMode.FreeCam:
                    mainCamera.transform.position = new Vector3(0f, 150f, -150f);
                    mainCamera.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
                    break;
                case CameraMode.RadarRoom:
                    if (radarRoomCamAnchor != null)
                    {
                        mainCamera.transform.position = radarRoomCamAnchor.position;
                        mainCamera.transform.rotation = radarRoomCamAnchor.rotation;
                    }
                    else
                    {
                        mainCamera.transform.position = new Vector3(0f, 15f, -30f);
                        mainCamera.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
                    }
                    break;
            }
        }

        public void FollowShip(ShipAgent ship)
        {
            followTargetShip = ship;
            SetCameraMode(CameraMode.ShipFollow);
        }

        private void HandleCameraControls()
        {
            if (mainCamera == null) return;

            if (currentCameraMode == CameraMode.ShipFollow)
            {
                if (followTargetShip == null)
                {
                    SetCameraMode(CameraMode.FreeCam);
                    return;
                }

                // Smoothly follow the ship
                Vector3 shipPos = followTargetShip.transform.position;
                Vector3 desiredPos = shipPos - followTargetShip.transform.forward * followDistance + Vector3.up * (followDistance * 0.6f);
                mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, desiredPos, Time.deltaTime * 5f);
                mainCamera.transform.LookAt(shipPos + Vector3.up * 2f);

                // Zoom control during ship follow
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    followDistance = Mathf.Clamp(followDistance - scroll * cameraZoomSpeed * 0.2f, 15f, 150f);
                }
                return;
            }

            if (currentCameraMode == CameraMode.FreeCam)
            {
                // Keyboard movement
                float moveX = Input.GetAxis("Horizontal"); // A/D or Left/Right
                float moveZ = Input.GetAxis("Vertical");   // W/S or Up/Down
                
                Vector3 moveDir = mainCamera.transform.right * moveX + Vector3.Cross(mainCamera.transform.right, Vector3.up) * moveZ;
                moveDir.y = 0f; // Lock height during translation

                mainCamera.transform.position += moveDir * cameraMoveSpeed * Time.deltaTime;

                // Zoom control
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    mainCamera.transform.position += mainCamera.transform.forward * scroll * cameraZoomSpeed * Time.deltaTime * 10f;
                }

                // Rotation control via right click dragging
                if (Input.GetMouseButton(1))
                {
                    float rotX = Input.GetAxis("Mouse X");
                    float rotY = Input.GetAxis("Mouse Y");
                    
                    Vector3 rotation = mainCamera.transform.eulerAngles;
                    rotation.y += rotX * cameraRotationSpeed * Time.deltaTime * 10f;
                    rotation.x = Mathf.Clamp(rotation.x - rotY * cameraRotationSpeed * Time.deltaTime * 10f, 10f, 85f);
                    
                    mainCamera.transform.eulerAngles = rotation;
                }
            }
        }
    }
}
