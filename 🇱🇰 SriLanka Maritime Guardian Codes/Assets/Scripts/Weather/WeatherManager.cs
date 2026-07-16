using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Governs simulation environment factors (Rain, Storm, Fog, Night) and general time-scale.
    /// Modifies physical speed thresholds and sensor ranges accordingly.
    /// </summary>
    public class WeatherManager : MonoBehaviour
    {
        public static WeatherManager Instance { get; private set; }

        public enum WeatherCondition { Calm, Rain, Storm, Fog }

        [Header("Global Time Scale Settings")]
        [Range(0f, 5f)]
        [SerializeField] private float simulationSpeed = 1f;

        [Header("Current Environment Settings")]
        public WeatherCondition currentCondition = WeatherCondition.Calm;
        public bool isNight = false;

        [Header("Scenic Lighting / Fog References")]
        public Light directionalLight; // Sun/Moon light source
        public Color daySunColor = new Color(1f, 0.95f, 0.85f);
        public Color nightMoonColor = new Color(0.12f, 0.2f, 0.35f);
        public Color fogColor = new Color(0.45f, 0.5f, 0.55f);

        public float SimulationSpeed
        {
            get => simulationSpeed;
            set
            {
                simulationSpeed = Mathf.Clamp(value, 0f, 5f);
                Time.timeScale = simulationSpeed;
            }
        }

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
            ApplyWeatherSettings();
        }

        public void SetWeather(string conditionName)
        {
            switch (conditionName.ToLower())
            {
                case "calm":
                    currentCondition = WeatherCondition.Calm;
                    break;
                case "rain":
                    currentCondition = WeatherCondition.Rain;
                    break;
                case "storm":
                    currentCondition = WeatherCondition.Storm;
                    break;
                case "fog":
                    currentCondition = WeatherCondition.Fog;
                    break;
            }
            ApplyWeatherSettings();
        }

        public void SetNightMode(bool night)
        {
            isNight = night;
            ApplyWeatherSettings();
        }

        private void ApplyWeatherSettings()
        {
            // Set Unity global fog options based on state
            RenderSettings.fog = (currentCondition == WeatherCondition.Fog || currentCondition == WeatherCondition.Storm);
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = currentCondition == WeatherCondition.Fog ? 0.05f : 0.02f;

            if (directionalLight != null)
            {
                directionalLight.color = isNight ? nightMoonColor : daySunColor;
                directionalLight.intensity = isNight ? 0.15f : 1.2f;
                
                // Adjust light directions slightly based on storm levels
                if (currentCondition == WeatherCondition.Storm)
                {
                    directionalLight.intensity *= 0.5f; // Dim light during storms
                }
            }
        }

        /// <summary>
        /// Speed penalty multiplier based on ship type and weather.
        /// Small fishing boats suffer heavier penalties during storms.
        /// </summary>
        public float GetSpeedMultiplier(VesselType type)
        {
            if (currentCondition == WeatherCondition.Calm) return 1.0f;
            
            switch (currentCondition)
            {
                case WeatherCondition.Rain:
                    return type == VesselType.Fishing ? 0.85f : 0.95f;
                case WeatherCondition.Storm:
                    if (type == VesselType.Fishing) return 0.45f; // Heavy storm impact on small vessels
                    if (type == VesselType.Cargo) return 0.75f;
                    return 0.85f; // Navy patrol boats handle storms better
                case WeatherCondition.Fog:
                    // Fog requires slower navigating for safety
                    return 0.70f;
                default:
                    return 1.0f;
            }
        }

        /// <summary>
        /// Sensor range reduction factors based on visibility interference.
        /// </summary>
        public float GetRadarRangeMultiplier()
        {
            switch (currentCondition)
            {
                case WeatherCondition.Storm:
                    return 0.65f; // Severe electromagnetic clutter
                case WeatherCondition.Fog:
                    return 0.85f; // Slight radar attenuation, heavy visual impact
                case WeatherCondition.Rain:
                    return 0.90f;
                default:
                    return 1.0f;
            }
        }

        public float GetVisualRangeMultiplier()
        {
            float mult = 1.0f;
            if (isNight) mult *= 0.4f;

            switch (currentCondition)
            {
                case WeatherCondition.Fog:
                    return mult * 0.2f; // Visual extremely restricted
                case WeatherCondition.Storm:
                    return mult * 0.5f;
                case WeatherCondition.Rain:
                    return mult * 0.75f;
                default:
                    return mult;
            }
        }
    }
}
