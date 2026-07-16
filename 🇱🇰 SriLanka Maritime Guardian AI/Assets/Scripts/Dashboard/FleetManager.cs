using System;
using System.Collections.Generic;
using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Singleton database and spawner tracking all vessels, alert histories,
    /// and broadcasting events to the Dashboard UI system.
    /// </summary>
    public class FleetManager : MonoBehaviour
    {
        public static FleetManager Instance { get; private set; }

        [Header("Mock Vessel Prefabs (Optional, will auto-create if empty)")]
        public GameObject cargoPrefab;
        public GameObject patrolPrefab;
        public GameObject fishingPrefab;
        public GameObject unknownPrefab;

        private List<ShipAgent> activeVessels = new List<ShipAgent>();
        private List<AlertMessage> alertLogs = new List<AlertMessage>();

        // Event callbacks for UI Toolkit update hooks
        public event Action onFleetUpdated;
        public event Action<AlertMessage> onAlertLogged;
        public event Action onAlertsCleared;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // Spawn default fleet if nothing is active yet
            if (activeVessels.Count == 0)
            {
                SpawnMockFleet();
            }
        }

        private void SpawnMockFleet()
        {
            // 1. Spawn Patrol Boats
            SpawnVessel<PatrolBoatAI>("SLNS SAYURALA", VesselType.Patrol, new Vector2(79.5f, 7.3f), "Sector Alpha");
            SpawnVessel<PatrolBoatAI>("SLNS SINDURALA", VesselType.Patrol, new Vector2(81.0f, 5.5f), "Sector Bravo");
            SpawnVessel<PatrolBoatAI>("SLNS GAJABAHU", VesselType.Patrol, new Vector2(81.5f, 8.5f), "Sector Charlie");

            // 2. Spawn Cargo Ships
            SpawnVessel<CargoShipAI>("MV COLOMBO QUEEN", VesselType.Cargo, new Vector2(79.8f, 6.9f), "Colombo");
            SpawnVessel<CargoShipAI>("MV HAMBANTOTA STAR", VesselType.Cargo, new Vector2(81.1f, 6.1f), "Hambantota");
            SpawnVessel<CargoShipAI>("MV LANKA GLORY", VesselType.Cargo, new Vector2(81.2f, 8.5f), "Trincomalee");

            // 3. Spawn Fishing Boats
            SpawnVessel<FishingBoatAI>("SEA RAIDER 04", VesselType.Fishing, new Vector2(80.5f, 5.5f), "Zone South");
            SpawnVessel<FishingBoatAI>("WAVE BLAZER 12", VesselType.Fishing, new Vector2(81.9f, 7.2f), "Zone East");
            
            // 4. Spawn Unknown Vessels
            SpawnVessel<UnknownVesselAI>("TARGET ECHO", VesselType.Unknown, new Vector2(79.2f, 7.5f), "Unidentified Track");
            SpawnVessel<UnknownVesselAI>("TARGET SIERRA", VesselType.Unknown, new Vector2(81.7f, 6.0f), "Unidentified Track");
        }

        private void SpawnVessel<T>(string name, VesselType type, Vector2 coords, string detail) where T : ShipAgent
        {
            GameObject prefab = null;
            switch (type)
            {
                case VesselType.Cargo: prefab = cargoPrefab; break;
                case VesselType.Patrol: prefab = patrolPrefab; break;
                case VesselType.Fishing: prefab = fishingPrefab; break;
                case VesselType.Unknown: prefab = unknownPrefab; break;
            }

            GameObject vesselObj;
            if (prefab != null)
            {
                vesselObj = Instantiate(prefab);
            }
            else
            {
                // Create a primitive placeholder cylinder if prefabs aren't bound in Inspector
                vesselObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(vesselObj.GetComponent<CapsuleCollider>()); // replace collider with simple box
                vesselObj.AddComponent<BoxCollider>();
                
                // Set color or material representation
                Renderer rend = vesselObj.GetComponent<Renderer>();
                if (rend != null)
                {
                    Color c = Color.white;
                    switch (type)
                    {
                        case VesselType.Cargo: c = Color.green; break;
                        case VesselType.Patrol: c = Color.cyan; break;
                        case VesselType.Fishing: c = new Color(0.6f, 0.3f, 0.8f); break; // Purple
                        case VesselType.Unknown: c = Color.red; break;
                    }
                    rend.material = new Material(Shader.Find("Standard"));
                    rend.material.color = c;
                }
            }

            vesselObj.name = name;
            
            // Scale and rotate placeholder cylinder to lay flat
            vesselObj.transform.localScale = new Vector3(3f, 1f, 8f);
            
            T agentScript = vesselObj.AddComponent<T>();
            agentScript.vesselName = name;
            agentScript.longitude = coords.x;
            agentScript.latitude = coords.y;
            
            InitializeTelemetryDetails(agentScript, name, type);
            
            // Link LineRenderer navigation scripts
            vesselObj.AddComponent<ShipNavigation>();

            RegisterVessel(agentScript);
        }

        private void InitializeTelemetryDetails(ShipAgent agent, string name, VesselType type)
        {
            if (type == VesselType.Patrol)
            {
                agent.flagRegistry = "🇱🇰 Sri Lanka";
                agent.draftBeam = "3.6m / 11.5m";
                agent.cargoClass = "Offshore Patrol Vessel";
                agent.radioFreq = "Ch 16 (156.8 MHz)";
                agent.satcomLink = "Inmarsat-C";
                agent.comsecInfo = "AES-256 SECURE";
                agent.signalQuality = "96% (-72 dBm)";
                
                if (name == "SLNS SAYURALA")
                {
                    agent.mmsiId = "417222111";
                    agent.imoRef = "IMO 9214411";
                    agent.callSign = "4QNW";
                }
                else if (name == "SLNS SINDURALA")
                {
                    agent.mmsiId = "417222112";
                    agent.imoRef = "IMO 9214422";
                    agent.callSign = "4QNV";
                    agent.draftBeam = "4.0m / 13.6m";
                    agent.signalQuality = "92% (-75 dBm)";
                }
                else // GAJABAHU
                {
                    agent.mmsiId = "417222113";
                    agent.imoRef = "IMO 9214433";
                    agent.callSign = "4QNX";
                    agent.draftBeam = "4.2m / 12.0m";
                    agent.signalQuality = "98% (-69 dBm)";
                }
            }
            else if (type == VesselType.Cargo)
            {
                agent.cargoClass = "Freight Container";
                agent.radioFreq = "Ch 12 (156.6 MHz)";
                agent.satcomLink = "VSAT Link A";
                agent.comsecInfo = "UNENCRYPTED / CLEAR";
                agent.signalQuality = "88% (-79 dBm)";

                if (name == "MV COLOMBO QUEEN")
                {
                    agent.mmsiId = "353136000";
                    agent.imoRef = "IMO 9811000";
                    agent.callSign = "H3RC";
                    agent.flagRegistry = "🇵🇦 Panama";
                    agent.draftBeam = "15.7m / 59.0m";
                }
                else if (name == "MV HAMBANTOTA STAR")
                {
                    agent.mmsiId = "636021888";
                    agent.imoRef = "IMO 9940008";
                    agent.callSign = "D5YL";
                    agent.flagRegistry = "🇱🇷 Liberia";
                    agent.draftBeam = "16.0m / 61.3m";
                    agent.satcomLink = "VSAT Link B";
                    agent.signalQuality = "91% (-77 dBm)";
                }
                else // LANKA GLORY
                {
                    agent.mmsiId = "229988000";
                    agent.imoRef = "IMO 9466001";
                    agent.callSign = "9HA2134";
                    agent.flagRegistry = "🇵🇦 Panama";
                    agent.draftBeam = "12.2m / 43.0m";
                }
            }
            else if (type == VesselType.Fishing)
            {
                agent.flagRegistry = "🇱🇰 Sri Lanka";
                agent.draftBeam = "1.8m / 5.0m";
                agent.cargoClass = "Catch Logged";
                agent.radioFreq = "Ch 16 (156.8 MHz)";
                agent.satcomLink = "VHF Marine-FM";
                agent.comsecInfo = "UNENCRYPTED / CLEAR";
                agent.signalQuality = "84% (-81 dBm)";

                if (name == "SEA RAIDER 04")
                {
                    agent.mmsiId = "417999001";
                    agent.imoRef = "N/A (Local)";
                    agent.callSign = "4QD04";
                }
                else // WAVE BLAZER
                {
                    agent.mmsiId = "417999002";
                    agent.imoRef = "N/A (Local)";
                    agent.callSign = "4QD12";
                }
            }
            else // Unknown
            {
                agent.mmsiId = "UNTRACKED";
                agent.imoRef = "UNREGISTERED";
                agent.callSign = "NONE";
                agent.flagRegistry = "🏳️ Unflagged";
                agent.draftBeam = "0.8m / 3.5m";
                agent.cargoClass = "Unknown Telemetry";
                agent.radioFreq = "UNKNOWN (SILENT)";
                agent.satcomLink = "NO CARRIER";
                agent.comsecInfo = "NO CRYPTO SYNC";
                agent.signalQuality = "44% (-96 dBm)";
            }
        }

        public void RegisterVessel(ShipAgent ship)
        {
            if (!activeVessels.Contains(ship))
            {
                activeVessels.Add(ship);
                onFleetUpdated?.Invoke();
            }
        }

        public void DeregisterVessel(ShipAgent ship)
        {
            if (activeVessels.Contains(ship))
            {
                activeVessels.Remove(ship);
                onFleetUpdated?.Invoke();
            }
        }

        public List<ShipAgent> GetAllVessels()
        {
            return activeVessels;
        }

        public List<AlertMessage> GetAlertLogs()
        {
            return alertLogs;
        }

        /// <summary>
        /// Logs a new security incident alert, timestamps it, and dispatches UI notification updates.
        /// </summary>
        public void LogAlert(string message, ThreatLevel level, ShipAgent source)
        {
            AlertMessage alert = new AlertMessage
            {
                timestamp = DateTime.Now.ToString("HH:mm:ss"),
                messageText = message,
                threatLevel = level,
                sourceVesselName = source != null ? source.vesselName : "System Sensor"
            };

            alertLogs.Add(alert);
            
            // Cap alert buffer size
            if (alertLogs.Count > 50)
            {
                alertLogs.RemoveAt(0);
            }

            onAlertLogged?.Invoke(alert);
        }

        public void ClearAlerts()
        {
            alertLogs.Clear();
            if (ThreatDetector.Instance != null)
            {
                ThreatDetector.Instance.ClearAlertKeys();
            }
            onAlertsCleared?.Invoke();
        }
    }
}
