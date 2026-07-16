using UnityEngine;

namespace OceanSentinelAI
{
    /// <summary>
    /// Handles visual path rendering and auxiliary physical steering helpers for a vessel.
    /// Draws the planned waypoint route and past route history on the ocean plane.
    /// </summary>
    [RequireComponent(typeof(ShipAgent))]
    public class ShipNavigation : MonoBehaviour
    {
        private ShipAgent agent;
        private LineRenderer futurePathLine;
        private LineRenderer historyPathLine;

        [Header("Visualization Settings")]
        public Color pathColor = new Color(0.2f, 0.8f, 1f, 0.5f);
        public Color historyColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
        public float lineWidth = 1.5f;

        private void Awake()
        {
            agent = GetComponent<ShipAgent>();
            SetupPathRenderers();
        }

        private void SetupPathRenderers()
        {
            // Set up LineRenderer for future waypoints path
            GameObject futureObj = new GameObject("FuturePathRenderer");
            futureObj.transform.SetParent(transform);
            futurePathLine = futureObj.AddComponent<LineRenderer>();
            ConfigureLineRenderer(futurePathLine, pathColor);

            // Set up LineRenderer for past track history
            GameObject historyObj = new GameObject("HistoryPathRenderer");
            historyObj.transform.SetParent(transform);
            historyPathLine = historyObj.AddComponent<LineRenderer>();
            ConfigureLineRenderer(historyPathLine, historyColor);
        }

        private void ConfigureLineRenderer(LineRenderer lr, Color c)
        {
            lr.startWidth = lineWidth;
            lr.endWidth = lineWidth;
            lr.useWorldSpace = true;
            
            // Standard additive or transparent UI shader for line drawing
            Shader lineShader = Shader.Find("Sprites/Default");
            if (lineShader != null)
            {
                lr.material = new Material(lineShader);
            }
            
            lr.startColor = c;
            lr.endColor = c;
            lr.positionCount = 0;
        }

        private void LateUpdate()
        {
            if (agent == null) return;

            DrawFuturePath();
            DrawHistoryPath();
        }

        private void DrawFuturePath()
        {
            if (futurePathLine == null) return;

            // Only show path lines when the ship is selected or it is a patrol vessel
            if (!agent.IsSelected && agent.vesselType != VesselType.Patrol)
            {
                futurePathLine.positionCount = 0;
                return;
            }

            if (agent.waypoints.Count == 0 || agent.currentWaypointIndex == -1)
            {
                futurePathLine.positionCount = 0;
                return;
            }

            // Draw line from current ship position to first waypoint, and then to subsequent waypoints
            int wpCount = agent.waypoints.Count - agent.currentWaypointIndex;
            futurePathLine.positionCount = wpCount + 1;
            
            // Set starting point to ship position (slightly above sea level to avoid z-fighting)
            Vector3 startPos = transform.position;
            startPos.y = 1f;
            futurePathLine.SetPosition(0, startPos);

            int idx = 1;
            for (int i = agent.currentWaypointIndex; i < agent.waypoints.Count; i++)
            {
                Vector2 coord = agent.waypoints[i];
                Vector3 worldPos = CoordinateConverter.Instance.GeographicToUnity(coord.x, coord.y);
                worldPos.y = 1f;
                futurePathLine.SetPosition(idx++, worldPos);
            }
        }

        private void DrawHistoryPath()
        {
            if (historyPathLine == null) return;

            // Only render route histories for selected ships or patrol boats
            if (!agent.IsSelected && agent.vesselType != VesselType.Patrol)
            {
                historyPathLine.positionCount = 0;
                return;
            }

            if (agent.routeHistory.Count == 0)
            {
                historyPathLine.positionCount = 0;
                return;
            }

            historyPathLine.positionCount = agent.routeHistory.Count + 1;

            int idx = 0;
            for (int i = 0; i < agent.routeHistory.Count; i++)
            {
                Vector2 coord = agent.routeHistory[i];
                Vector3 worldPos = CoordinateConverter.Instance.GeographicToUnity(coord.x, coord.y);
                worldPos.y = 0.5f; // Draw slightly lower than future path
                historyPathLine.SetPosition(idx++, worldPos);
            }

            // Draw final line segment connecting to current position
            Vector3 currentPos = transform.position;
            currentPos.y = 0.5f;
            historyPathLine.SetPosition(idx, currentPos);
        }
    }
}
