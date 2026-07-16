using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OceanSentinelAI
{
    /// <summary>
    /// Connects Unity's UI Toolkit (UIDocument) to the simulation database.
    /// Manages lists, detailed telemetry sheets, filters, logs, simulation controls,
    /// and updates the circular radar scope.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DashboardController : MonoBehaviour
    {
        private UIDocument uiDocument;
        private VisualElement root;

        // Visual Elements
        private Label titleLabel;
        private Label globalThreatValue;
        private VisualElement globalThreatIndicator;
        private Label simTimeLabel;
        private Label weatherLabel;
        
        private ListView fleetListView;
        private Label totalVesselsCountLabel;
        private Label activeAlertsCountLabel;
        
        private VisualElement radarCircle;
        private VisualElement radarSweepLine;
        private VisualElement radarTargetsContainer;

        private ScrollView alertScrollView;

        // Inspector Details
        private VisualElement inspectorEmptyState;
        private VisualElement inspectorDetails;
        private Label vesselNameVal;
        private Label vesselTypeBadge;
        private Label telemetryMmsiVal;
        private Label telemetryImoVal;
        private Label telemetryCallVal;
        private Label telemetryFlagVal;
        private Label telemetryRadioVal;
        private Label telemetrySatcomVal;
        private Label telemetryComsecVal;
        private Label telemetrySignalVal;
        private Label telemetryStatusVal;
        private Label telemetryLatVal;
        private Label telemetryLonVal;
        private Label telemetrySpeedVal;
        private Label telemetryHeadingVal;
        private Label telemetryDraftVal;
        private Label telemetryCargoVal;
        private Label telemetryDestVal;
        private Label telemetryEtaVal;
        private ProgressBar telemetryFuelBar;
        
        // Command Buttons
        private Button btnReroute;
        private Button btnIntercept;
        private Button btnRecall;

        // Environment Buttons
        private Button btnWeatherCalm;
        private Button btnWeatherRain;
        private Button btnWeatherStorm;
        private Button btnWeatherFog;
        private Slider simSpeedSlider;
        private Label simSpeedValLabel;

        // Selection / State variables
        private ShipAgent selectedShip = null;
        private string activeFilter = "all"; // all, patrol, threat
        private List<ShipAgent> filteredVesselsList = new List<ShipAgent>();
        private float dashboardRefreshTimer = 0f;
        private const float DashboardRefreshInterval = 0.2f; // Refresh rate for text telemetry

        private void OnEnable()
        {
            uiDocument = GetComponent<UIDocument>();
            root = uiDocument.rootVisualElement;

            QueryUIElements();
            SetupEventListeners();
            InitializeLists();
        }

        private void OnDisable()
        {
            if (FleetManager.Instance != null)
            {
                FleetManager.Instance.onFleetUpdated -= RefreshFleetList;
                FleetManager.Instance.onAlertLogged -= AddAlertToFeed;
                FleetManager.Instance.onAlertsCleared -= ClearAlertFeed;
            }
        }

        private void Start()
        {
            if (FleetManager.Instance != null)
            {
                FleetManager.Instance.onFleetUpdated += RefreshFleetList;
                FleetManager.Instance.onAlertLogged += AddAlertToFeed;
                FleetManager.Instance.onAlertsCleared += ClearAlertFeed;
                RefreshFleetList();
            }
        }

        private void Update()
        {
            RotateRadarSweep();
            UpdateRadarBlips();
            
            // Periodic update of numerical texts
            dashboardRefreshTimer += Time.deltaTime;
            if (dashboardRefreshTimer >= DashboardRefreshInterval)
            {
                dashboardRefreshTimer = 0f;
                UpdateSimulationTelemetryText();
            }
        }

        private void QueryUIElements()
        {
            // Global Header
            titleLabel = root.Q<Label>("title-label");
            globalThreatValue = root.Q<Label>("global-threat-value");
            globalThreatIndicator = root.Q<VisualElement>("global-threat-indicator");
            simTimeLabel = root.Q<Label>("sim-time-label");
            weatherLabel = root.Q<Label>("weather-label");

            // Fleet Panel
            fleetListView = root.Q<ListView>("fleet-list-view");
            totalVesselsCountLabel = root.Q<Label>("total-vessels-count");
            activeAlertsCountLabel = root.Q<Label>("active-alerts-count");

            // Radar Viewport
            radarCircle = root.Q<VisualElement>("radar-circle");
            radarSweepLine = root.Q<VisualElement>("radar-sweep-line");
            radarTargetsContainer = root.Q<VisualElement>("radar-targets-container");

            // Alert Logs
            alertScrollView = root.Q<ScrollView>("alert-scroll-view");

            // Inspector Panel
            inspectorEmptyState = root.Q<VisualElement>("inspector-empty-state");
            inspectorDetails = root.Q<VisualElement>("inspector-details");
            vesselNameVal = root.Q<Label>("vessel-name-val");
            vesselTypeBadge = root.Q<Label>("vessel-type-badge");
            telemetryMmsiVal = root.Q<Label>("telemetry-mmsi-val");
            telemetryImoVal = root.Q<Label>("telemetry-imo-val");
            telemetryCallVal = root.Q<Label>("telemetry-call-val");
            telemetryFlagVal = root.Q<Label>("telemetry-flag-val");
            telemetryRadioVal = root.Q<Label>("telemetry-radio-val");
            telemetrySatcomVal = root.Q<Label>("telemetry-satcom-val");
            telemetryComsecVal = root.Q<Label>("telemetry-comsec-val");
            telemetrySignalVal = root.Q<Label>("telemetry-signal-val");
            telemetryStatusVal = root.Q<Label>("telemetry-status-val");
            telemetryLatVal = root.Q<Label>("telemetry-lat-val");
            telemetryLonVal = root.Q<Label>("telemetry-lon-val");
            telemetrySpeedVal = root.Q<Label>("telemetry-speed-val");
            telemetryHeadingVal = root.Q<Label>("telemetry-heading-val");
            telemetryDraftVal = root.Q<Label>("telemetry-draft-val");
            telemetryCargoVal = root.Q<Label>("telemetry-cargo-val");
            telemetryDestVal = root.Q<Label>("telemetry-dest-val");
            telemetryEtaVal = root.Q<Label>("telemetry-eta-val");
            telemetryFuelBar = root.Q<ProgressBar>("telemetry-fuel-bar");

            // Commands
            btnReroute = root.Q<Button>("btn-reroute");
            btnIntercept = root.Q<Button>("btn-intercept");
            btnRecall = root.Q<Button>("btn-recall");

            // Weather & Simulation speed Controls
            btnWeatherCalm = root.Q<Button>("btn-weather-calm");
            btnWeatherRain = root.Q<Button>("btn-weather-rain");
            btnWeatherStorm = root.Q<Button>("btn-weather-storm");
            btnWeatherFog = root.Q<Button>("btn-weather-fog");
            simSpeedSlider = root.Q<Slider>("sim-speed-slider");
            simSpeedValLabel = root.Q<Label>("sim-speed-val-label");
        }

        private void SetupEventListeners()
        {
            // Filters
            root.Q<Button>("btn-filter-all").clicked += () => { SetActiveFilter("all"); };
            root.Q<Button>("btn-filter-patrol").clicked += () => { SetActiveFilter("patrol"); };
            root.Q<Button>("btn-filter-threat").clicked += () => { SetActiveFilter("threat"); };

            // Alerts Clear
            root.Q<Button>("btn-clear-alerts").clicked += () => { FleetManager.Instance?.ClearAlerts(); };

            // Weather
            btnWeatherCalm.clicked += () => { SetActiveWeather("Calm"); };
            btnWeatherRain.clicked += () => { SetActiveWeather("Rain"); };
            btnWeatherStorm.clicked += () => { SetActiveWeather("Storm"); };
            btnWeatherFog.clicked += () => { SetActiveWeather("Fog"); };

            // Sim Speed
            simSpeedSlider.RegisterValueChangedCallback(evt =>
            {
                if (WeatherManager.Instance != null)
                {
                    WeatherManager.Instance.SimulationSpeed = evt.newValue;
                    simSpeedValLabel.text = $"{evt.newValue:F1}x";
                }
            });

            // Action Commands
            btnRecall.clicked += CommandRecallPort;
            btnReroute.clicked += CommandAssignWaypoint;
            btnIntercept.clicked += CommandDispatchIntercept;
        }

        private void InitializeLists()
        {
            // ListView setups
            fleetListView.makeItem = () =>
            {
                VisualElement container = new VisualElement();
                container.AddToClassList("fleet-list-item-container");
                
                VisualElement leftGroup = new VisualElement();
                leftGroup.AddToClassList("fleet-list-item-left");
                
                Label nameLbl = new Label();
                nameLbl.AddToClassList("fleet-list-name");
                nameLbl.name = "item-name";
                
                Label metaLbl = new Label();
                metaLbl.AddToClassList("fleet-list-meta");
                metaLbl.name = "item-meta";

                leftGroup.Add(nameLbl);
                leftGroup.Add(metaLbl);
                
                Label statusBadge = new Label();
                statusBadge.AddToClassList("fleet-list-status");
                statusBadge.name = "item-status";

                container.Add(leftGroup);
                container.Add(statusBadge);
                
                return container;
            };

            fleetListView.bindItem = (element, i) =>
            {
                if (i < 0 || i >= filteredVesselsList.Count) return;

                ShipAgent ship = filteredVesselsList[i];
                Label nameLbl = element.Q<Label>("item-name");
                Label metaLbl = element.Q<Label>("item-meta");
                Label statusBadge = element.Q<Label>("item-status");

                nameLbl.text = ship.vesselName;
                metaLbl.text = $"{ship.vesselType.ToString().ToUpper()} | GPS: {ship.latitude:F2}°N, {ship.longitude:F2}°E";
                
                statusBadge.text = ship.operationalState;
                
                // Clear any old vessel type border tags
                element.RemoveFromClassList("cargo-vessel-border");
                element.RemoveFromClassList("patrol-vessel-border");
                element.RemoveFromClassList("fishing-vessel-border");
                element.RemoveFromClassList("unknown-vessel-border");

                // Assign style categories
                switch (ship.vesselType)
                {
                    case VesselType.Cargo:
                        element.AddToClassList("cargo-vessel-border");
                        statusBadge.style.color = new Color(0.06f, 0.72f, 0.5f); // green
                        break;
                    case VesselType.Patrol:
                        element.AddToClassList("patrol-vessel-border");
                        statusBadge.style.color = new Color(0.2f, 0.74f, 0.97f); // blue
                        break;
                    case VesselType.Fishing:
                        element.AddToClassList("fishing-vessel-border");
                        statusBadge.style.color = new Color(0.66f, 0.33f, 0.96f); // purple
                        break;
                    case VesselType.Unknown:
                        element.AddToClassList("unknown-vessel-border");
                        statusBadge.style.color = new Color(0.93f, 0.27f, 0.27f); // red
                        break;
                }
            };

            fleetListView.selectionChanged += objects =>
            {
                if (objects != null)
                {
                    // Deselect previous
                    if (selectedShip != null)
                    {
                        selectedShip.SelectVessel(false);
                    }

                    foreach (var obj in objects)
                    {
                        selectedShip = obj as ShipAgent;
                        break;
                    }

                    if (selectedShip != null)
                    {
                        selectedShip.SelectVessel(true);
                        ShowInspector(true);
                        
                        // Set camera follow target
                        if (MaritimeMap.Instance != null)
                        {
                            MaritimeMap.Instance.FollowShip(selectedShip);
                        }
                    }
                    else
                    {
                        ShowInspector(false);
                    }
                }
            };
        }

        private void SetActiveFilter(string filter)
        {
            activeFilter = filter;
            
            // Toggle highlight styling of filter buttons
            root.Q<Button>("btn-filter-all").RemoveFromClassList("active-filter");
            root.Q<Button>("btn-filter-patrol").RemoveFromClassList("active-filter");
            root.Q<Button>("btn-filter-threat").RemoveFromClassList("active-filter");

            root.Q<Button>($"btn-filter-{filter}").AddToClassList("active-filter");
            RefreshFleetList();
        }

        private void RefreshFleetList()
        {
            if (FleetManager.Instance == null) return;

            List<ShipAgent> allShips = FleetManager.Instance.GetAllVessels();
            filteredVesselsList.Clear();

            foreach (var ship in allShips)
            {
                if (activeFilter == "all")
                {
                    filteredVesselsList.Add(ship);
                }
                else if (activeFilter == "patrol" && ship.vesselType == VesselType.Patrol)
                {
                    filteredVesselsList.Add(ship);
                }
                else if (activeFilter == "threat" && ship.vesselType == VesselType.Unknown)
                {
                    filteredVesselsList.Add(ship);
                }
            }

            fleetListView.itemsSource = filteredVesselsList;
            fleetListView.RefreshItems();

            totalVesselsCountLabel.text = $"Total Vessels: {allShips.Count}";
            
            int alertCount = 0;
            foreach (var ship in allShips)
            {
                if (ship.vesselType == VesselType.Unknown) alertCount++;
            }
            activeAlertsCountLabel.text = $"Active Alerts: {alertCount}";
        }

        private void ShowInspector(bool show)
        {
            if (show && selectedShip != null)
            {
                inspectorEmptyState.AddToClassList("hidden");
                inspectorDetails.RemoveFromClassList("hidden");
                
                // Set badge colors
                vesselTypeBadge.RemoveFromClassList("patrol-badge");
                vesselTypeBadge.RemoveFromClassList("cargo-badge");
                vesselTypeBadge.RemoveFromClassList("fishing-badge");
                vesselTypeBadge.RemoveFromClassList("unknown-badge");

                vesselTypeBadge.text = selectedShip.vesselType.ToString().ToUpper();
                switch (selectedShip.vesselType)
                {
                    case VesselType.Patrol: vesselTypeBadge.AddToClassList("patrol-badge"); break;
                    case VesselType.Cargo: vesselTypeBadge.AddToClassList("cargo-badge"); break;
                    case VesselType.Fishing: vesselTypeBadge.AddToClassList("fishing-badge"); break;
                    case VesselType.Unknown: vesselTypeBadge.AddToClassList("unknown-badge"); break;
                }

                // Show Intercept option only if inspector ship is Patrol
                if (selectedShip.vesselType == VesselType.Patrol)
                {
                    btnIntercept.RemoveFromClassList("hidden");
                }
                else
                {
                    btnIntercept.AddToClassList("hidden");
                }

                UpdateVesselInspectorValues();
            }
            else
            {
                inspectorEmptyState.RemoveFromClassList("hidden");
                inspectorDetails.AddToClassList("hidden");
            }
        }

        private void UpdateVesselInspectorValues()
        {
            if (selectedShip == null) return;

            vesselNameVal.text = selectedShip.vesselName;
            telemetryMmsiVal.text = selectedShip.mmsiId;
            telemetryImoVal.text = selectedShip.imoRef;
            telemetryCallVal.text = selectedShip.callSign;
            telemetryFlagVal.text = selectedShip.flagRegistry;

            telemetryRadioVal.text = selectedShip.radioFreq;
            telemetrySatcomVal.text = selectedShip.satcomLink;
            telemetryComsecVal.text = selectedShip.comsecInfo;
            telemetrySignalVal.text = selectedShip.signalQuality;

            if (selectedShip.vesselType == VesselType.Patrol)
            {
                telemetryComsecVal.style.color = new Color(0.06f, 0.72f, 0.5f); // green
            }
            else if (selectedShip.vesselType == VesselType.Unknown)
            {
                telemetryComsecVal.style.color = new Color(0.93f, 0.27f, 0.27f); // red
            }
            else
            {
                telemetryComsecVal.style.color = new Color(0.93f, 0.6f, 0.2f); // orange
            }

            telemetryStatusVal.text = selectedShip.operationalState;
            telemetryLatVal.text = $"{selectedShip.latitude:F4}° N";
            telemetryLonVal.text = $"{selectedShip.longitude:F4}° E";
            telemetrySpeedVal.text = $"{selectedShip.currentSpeedKnots:F1} kts";
            telemetryHeadingVal.text = $"{selectedShip.heading:F0}° ({GetCompassDirection(selectedShip.heading)})";
            telemetryDraftVal.text = selectedShip.draftBeam;
            telemetryCargoVal.text = selectedShip.cargoClass;
            telemetryDestVal.text = selectedShip.destinationName;
            telemetryEtaVal.text = selectedShip.GetETAString();
            telemetryFuelBar.value = (selectedShip.currentFuel / selectedShip.maxFuel) * 100f;
            telemetryFuelBar.title = $"{(int)selectedShip.currentFuel}%";
        }

        private string GetCompassDirection(float angle)
        {
            if (angle >= 337.5f || angle < 22.5f) return "N";
            if (angle >= 22.5f && angle < 67.5f) return "NE";
            if (angle >= 67.5f && angle < 112.5f) return "E";
            if (angle >= 112.5f && angle < 157.5f) return "SE";
            if (angle >= 157.5f && angle < 202.5f) return "S";
            if (angle >= 202.5f && angle < 247.5f) return "SW";
            if (angle >= 247.5f && angle < 292.5f) return "W";
            return "NW";
        }

        private void UpdateSimulationTelemetryText()
        {
            // Update time & weather strings
            if (simTimeLabel != null)
            {
                System.DateTime localTime = System.DateTime.Now;
                System.DateTime utcTime = System.DateTime.UtcNow;
                simTimeLabel.text = $"LCL: {localTime:HH:mm:ss} SLST | ZUL: {utcTime:HH:mm:ss} Z";
            }

            if (WeatherManager.Instance != null && weatherLabel != null)
            {
                weatherLabel.text = $"Weather: {WeatherManager.Instance.currentCondition.ToString()} " + 
                                    (WeatherManager.Instance.isNight ? "(NIGHT)" : "(DAY)");
            }

            // Update Threat Display
            if (ThreatDetector.Instance != null && globalThreatValue != null)
            {
                ThreatLevel level = ThreatDetector.Instance.globalThreatLevel;
                globalThreatValue.text = level.ToString().ToUpper();
                
                globalThreatIndicator.RemoveFromClassList("low-threat");
                globalThreatIndicator.RemoveFromClassList("medium-threat");
                globalThreatIndicator.RemoveFromClassList("high-threat");

                switch (level)
                {
                    case ThreatLevel.Low: globalThreatIndicator.AddToClassList("low-threat"); break;
                    case ThreatLevel.Medium: globalThreatIndicator.AddToClassList("medium-threat"); break;
                    case ThreatLevel.High:
                    case ThreatLevel.Critical: 
                        globalThreatIndicator.AddToClassList("high-threat"); break;
                }
            }

            // Refresh selected details
            if (selectedShip != null)
            {
                UpdateVesselInspectorValues();
            }

            // Keep list data synced
            fleetListView.RefreshItems();
        }

        private void SetActiveWeather(string condition)
        {
            btnWeatherCalm.RemoveFromClassList("active-weather");
            btnWeatherRain.RemoveFromClassList("active-weather");
            btnWeatherStorm.RemoveFromClassList("active-weather");
            btnWeatherFog.RemoveFromClassList("active-weather");

            switch (condition)
            {
                case "Calm": btnWeatherCalm.AddToClassList("active-weather"); break;
                case "Rain": btnWeatherRain.AddToClassList("active-weather"); break;
                case "Storm": btnWeatherStorm.AddToClassList("active-weather"); break;
                case "Fog": btnWeatherFog.AddToClassList("active-weather"); break;
            }

            WeatherManager.Instance?.SetWeather(condition);
        }

        private void RotateRadarSweep()
        {
            if (radarSweepLine != null && RadarSystem.Instance != null)
            {
                // Sync visual scanline rotation angle with scanner state
                float angle = RadarSystem.Instance.CurrentSweepAngle;
                radarSweepLine.style.transformOrigin = new StyleTransformOrigin(new Length(0, LengthUnit.Percent), new Length(50, LengthUnit.Percent));
                
                // Apply rotation transform
                radarSweepLine.style.rotate = new Rotate(Angle.Degrees(angle));
            }
        }

        private void UpdateRadarBlips()
        {
            if (radarTargetsContainer == null || RadarSystem.Instance == null) return;

            // Clear old visual blips
            radarTargetsContainer.Clear();

            // Populate current targets
            List<ShipAgent> ships = RadarSystem.Instance.detectedVessels;
            foreach (var ship in ships)
            {
                Vector2 relativePos = RadarSystem.Instance.GetRelativeTargetPosition(ship);
                
                // Map the normalized position coordinates (-1 to 1) relative to radar circle size
                // Radar graphic container is 280px x 280px. Center is (140, 140).
                float pxX = 140f + (relativePos.x * 140f);
                float pxY = 140f - (relativePos.y * 140f); // Invert y since UI layouts are top-left relative

                VisualElement blip = new VisualElement();
                blip.AddToClassList("radar-blip");
                
                switch (ship.vesselType)
                {
                    case VesselType.Cargo: blip.AddToClassList("radar-blip-cargo"); break;
                    case VesselType.Patrol: blip.AddToClassList("radar-blip-patrol"); break;
                    case VesselType.Fishing: blip.AddToClassList("radar-blip-fishing"); break;
                    case VesselType.Unknown: blip.AddToClassList("radar-blip-unknown"); break;
                }

                blip.style.left = pxX;
                blip.style.top = pxY;

                radarTargetsContainer.Add(blip);
            }
        }

        private void AddAlertToFeed(AlertMessage alert)
        {
            VisualElement item = new VisualElement();
            item.AddToClassList("alert-item");

            switch (alert.threatLevel)
            {
                case ThreatLevel.Critical: item.AddToClassList("alert-item-critical"); break;
                case ThreatLevel.High: item.AddToClassList("alert-item-high"); break;
                case ThreatLevel.Medium: item.AddToClassList("alert-item-medium"); break;
                case ThreatLevel.Low: item.AddToClassList("alert-item-low"); break;
            }

            Label timeLbl = new Label();
            timeLbl.AddToClassList("alert-time");
            timeLbl.text = $"[{alert.timestamp}]";

            Label textLbl = new Label();
            textLbl.AddToClassList("alert-text");
            textLbl.text = alert.messageText;

            item.Add(timeLbl);
            item.Add(textLbl);

            alertScrollView.Add(item);

            // Automatically scroll to bottom
            Canvas.ForceUpdateCanvases();
            alertScrollView.scrollOffset = new Vector2(0f, float.MaxValue);
        }

        private void ClearAlertFeed()
        {
            alertScrollView.Clear();
        }

        // Commands Operations

        private void CommandRecallPort()
        {
            if (selectedShip == null) return;
            
            // Command the ship to navigate back to its port
            Vector2 portCoords = colomboPort;
            string portName = "Colombo";

            if (selectedShip.vesselType == VesselType.Fishing)
            {
                var fb = selectedShip.GetComponent<FishingBoatAI>();
                if (fb != null)
                {
                    portName = fb.homePort;
                }
            }
            else if (selectedShip.vesselType == VesselType.Cargo)
            {
                var cs = selectedShip.GetComponent<CargoShipAI>();
                if (cs != null)
                {
                    portName = cs.currentPort;
                }
            }

            if (MaritimeMap.Instance != null)
            {
                portCoords = MaritimeMap.Instance.GetPortCoordinate(portName);
            }

            selectedShip.RerouteToSingleDestination(portCoords, $"Recall: {portName}");
            FleetManager.Instance?.LogAlert($"COMMAND: Recall ordered for {selectedShip.vesselName} to port {portName}.", ThreatLevel.Low, selectedShip);
        }

        private void CommandAssignWaypoint()
        {
            if (selectedShip == null) return;

            // Pick a random waypoint near Sri Lanka to simulate assignment
            float offsetLon = Random.Range(-0.4f, 0.4f);
            float offsetLat = Random.Range(-0.4f, 0.4f);
            Vector2 newWP = new Vector2((float)selectedShip.longitude + offsetLon, (float)selectedShip.latitude + offsetLat);

            selectedShip.RerouteToSingleDestination(newWP, "Manual Sector");
            FleetManager.Instance?.LogAlert($"COMMAND: Custom waypoint assigned to {selectedShip.vesselName}.", ThreatLevel.Low, selectedShip);
        }

        private void CommandDispatchIntercept()
        {
            if (selectedShip == null || selectedShip.vesselType != VesselType.Patrol) return;

            PatrolBoatAI patrolBoat = selectedShip.GetComponent<PatrolBoatAI>();
            if (patrolBoat == null) return;

            // Find an unknown vessel to intercept
            List<ShipAgent> activeList = FleetManager.Instance?.GetAllVessels();
            ShipAgent target = null;
            
            foreach (var ship in activeList)
            {
                if (ship.vesselType == VesselType.Unknown)
                {
                    target = ship;
                    break;
                }
            }

            if (target != null)
            {
                patrolBoat.StartIntercept(target);
                FleetManager.Instance?.LogAlert($"COMMAND: Manual Intercept dispatch. {patrolBoat.vesselName} redirecting to {target.vesselName}.", ThreatLevel.Medium, patrolBoat);
            }
            else
            {
                FleetManager.Instance?.LogAlert("COMMAND ERROR: No suspicious radar targets detected for intercept.", ThreatLevel.Low, null);
            }
        }
    }
}
