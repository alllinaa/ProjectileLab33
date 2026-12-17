using System.Text;
using ProjectileLab33.Core;
using UnityEngine;

namespace ProjectileLab33.Simulation
{
    /// <summary>
    /// Сервис измерений: наведение курсора на траекторию и расчёт тултипа (x, y, t, v, vx, vy),
    /// а также расхождение между аналитической и численной моделями.
    /// </summary>
    public class MeasurementService : MonoBehaviour
    {
        [Header("Настройки наведения")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float hoverMaxDistanceMeters = 1.25f;

        private TrajectoryResult _currentTrajectory;
        private TrajectoryResult _comparisonTrajectory;

        public void SetCamera(Camera cam) => targetCamera = cam;

        public void SetTrajectories(TrajectoryResult current, TrajectoryResult comparison = null)
        {
            _currentTrajectory = current;
            _comparisonTrajectory = comparison;
        }

        public bool TryGetTooltipAtScreenPoint(Vector2 screenPosition, out string tooltipText, out Vector2 screenAnchor)
        {
            tooltipText = string.Empty;
            screenAnchor = screenPosition;

            if (_currentTrajectory == null || _currentTrajectory.samples.Count == 0)
            {
                return false;
            }

            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null) return false;

            Ray ray = cam.ScreenPointToRay(screenPosition);
            Plane xyPlane = new Plane(Vector3.forward, Vector3.zero);
            if (!xyPlane.Raycast(ray, out float enter))
            {
                return false;
            }

            Vector3 hitPoint = ray.GetPoint(enter);
            Vector2 pointerWorld = new Vector2(hitPoint.x, hitPoint.y);

            if (!FindClosestSample(_currentTrajectory, pointerWorld, hoverMaxDistanceMeters, out TrajectorySample closest))
            {
                return false;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"t = {closest.time:F2} с");
            sb.AppendLine($"x = {closest.position.x:F2} м, y = {closest.position.y:F2} м");
            sb.AppendLine($"|v| = {closest.Speed:F2} м/с");
            sb.Append($"vx = {closest.velocity.x:F2} м/с, vy = {closest.velocity.y:F2} м/с");

            tooltipText = sb.ToString();
            screenAnchor = screenPosition;
            return true;
        }

        public string BuildModelComparisonText()
        {
            if (_currentTrajectory == null || _comparisonTrajectory == null)
            {
                return "Расхождение моделей: —";
            }

            float dRange = Mathf.Abs(_currentTrajectory.rangeX - _comparisonTrajectory.rangeX);
            float dHeight = Mathf.Abs(_currentTrajectory.maxHeightY - _comparisonTrajectory.maxHeightY);
            float dTime = Mathf.Abs(_currentTrajectory.flightTime - _comparisonTrajectory.flightTime);

            return $"Расхождение (анал. vs числ.): ΔL = {dRange:F2} м | ΔH = {dHeight:F2} м | ΔT = {dTime:F2} с";
        }

        private static bool FindClosestSample(TrajectoryResult traj, Vector2 point, float maxDist, out TrajectorySample bestSample)
        {
            bestSample = default;
            float bestDistSqr = maxDist * maxDist;
            bool found = false;

            for (int i = 0; i < traj.samples.Count; i++)
            {
                TrajectorySample s = traj.samples[i];
                float dSqr = (s.position - point).sqrMagnitude;
                if (dSqr <= bestDistSqr)
                {
                    bestDistSqr = dSqr;
                    bestSample = s;
                    found = true;
                }
            }

            return found;
        }
    }
}
