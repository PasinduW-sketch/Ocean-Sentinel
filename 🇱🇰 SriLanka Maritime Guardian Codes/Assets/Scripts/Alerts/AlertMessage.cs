using System;

namespace OceanSentinelAI
{
    /// <summary>
    /// Struct containing details of an active security threat or navigational alert event.
    /// </summary>
    [Serializable]
    public struct AlertMessage
    {
        public string timestamp;
        public string messageText;
        public ThreatLevel threatLevel;
        public string sourceVesselName;
    }
}
