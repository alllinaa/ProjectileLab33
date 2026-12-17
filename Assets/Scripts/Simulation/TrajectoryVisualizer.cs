using System.Collections.Generic;
using ProjectileLab33.Core;
using UnityEngine;

namespace ProjectileLab33.Simulation
{
    /// <summary>
    /// Отвечает за отрисовку активной и сохранённых траекторий, ключевых точек и вектора скорости.
    /// </summary>
    public class TrajectoryVisualizer : MonoBehaviour
    {
        [Header("Контейнеры и префабы")]
        [SerializeField] private Transform trajectoriesContainer;
        [SerializeField] private Transform keyMarkersContainer;
        [SerializeField] private GameObject keyPointMarkerPrefab;
        [SerializeField] private Material lineMaterial;

        [Header("Снаряд и вектор скорости")]
        [SerializeField] private Transform projectileTransform;
        [SerializeField] private Transform velocityArrowTransform;
        [SerializeField] private float velocityArrowScalePerMs = 0.08f;

        [Header("Цвета ключевых точек")]
        [SerializeField] private Color startMarkerColor = new Color(0.20f, 0.85f, 0.45f);
        [SerializeField] private Color peakMarkerColor = new Color(1.00f, 0.78f, 0.15f);
        [SerializeField] private Color impactMarkerColor = new Color(0.95f, 0.30f, 0.30f);

        private readonly List<GameObject> _spawnedMarkers = new List<GameObject>();
        private readonly Dictionary<string, LineRenderer> _savedLines = new Dictionary<string, LineRenderer>();
        private LineRenderer _activeLine;

        public void ConfigureReferences(Transform trajContainer, Transform markersContainer, Transform projectile, Transform velArrow, Material mat)
        {
            trajectoriesContainer = trajContainer;
            keyMarkersContainer = markersContainer;
            projectileTransform = projectile;
            velocityArrowTransform = velArrow;
            lineMaterial = mat;
        }

        private void Awake()
        {
            EnsureActiveLine();
        }

        private void EnsureActiveLine()
        {
            if (_activeLine != null) return;

            GameObject go = new GameObject("ActiveTrajectoryLine");
            go.transform.SetParent(trajectoriesContainer != null ? trajectoriesContainer : transform, false);
            _activeLine = go.AddComponent<LineRenderer>();
            ConfigureLineRenderer(_activeLine, Color.cyan, 0.14f, 100);
        }

        private void ConfigureLineRenderer(LineRenderer lr, Color color, float width, int sortingOrder)
        {
            lr.useWorldSpace = true;
            lr.loop = false;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.sortingOrder = sortingOrder;
            lr.startColor = color;
            lr.endColor = color;

            Material baseMat = lineMaterial != null
                ? new Material(lineMaterial)
                : new Material(Shader.Find("Sprites/Default"));
            baseMat.color = color;
            lr.material = baseMat;
        }

        public void DisplayTrajectoryPreview(TrajectoryResult result)
        {
            EnsureActiveLine();
            ClearMarkers();

            if (result == null || result.samples.Count == 0)
            {
                _activeLine.positionCount = 0;
                return;
            }

            _activeLine.startColor = result.color;
            _activeLine.endColor = result.color;
            if (_activeLine.material != null)
            {
                _activeLine.material.color = result.color;
            }

            _activeLine.positionCount = result.samples.Count;
            for (int i = 0; i < result.samples.Count; i++)
            {
                Vector2 pt = result.samples[i].position;
                _activeLine.SetPosition(i, new Vector3(pt.x, pt.y, 0f));
            }

            SpawnMarker(result.startPoint, "Старт", startMarkerColor);
            SpawnMarker(result.peakPoint, $"Hmax ({result.maxHeightY:F1}м)", peakMarkerColor);
            SpawnMarker(result.impactPoint, $"Падение ({result.rangeX:F1}м)", impactMarkerColor);

            UpdateProjectileState(result.samples[0], true);
        }

        public void UpdateProjectileState(TrajectorySample sample, bool showArrow = true)
        {
            if (projectileTransform != null)
            {
                projectileTransform.position = new Vector3(sample.position.x, sample.position.y, 0f);
            }

            if (velocityArrowTransform != null)
            {
                velocityArrowTransform.gameObject.SetActive(showArrow);
                float speed = sample.Speed;
                if (showArrow && speed > 0.01f)
                {
                    Vector3 dir = new Vector3(sample.velocity.x, sample.velocity.y, 0f).normalized;
                    velocityArrowTransform.up = dir;
                    float len = Mathf.Clamp(speed * velocityArrowScalePerMs, 0.35f, 3.2f);
                    velocityArrowTransform.localScale = new Vector3(0.45f, len, 0.45f);
                }
            }
        }

        public void RebuildSavedTrajectories(IList<TrajectoryResult> savedResults)
        {
            ClearSavedLines();
            if (savedResults == null) return;

            Transform parent = trajectoriesContainer != null ? trajectoriesContainer : transform;
            for (int i = 0; i < savedResults.Count; i++)
            {
                TrajectoryResult item = savedResults[i];
                if (item == null || item.samples == null || item.samples.Count == 0) continue;

                GameObject go = new GameObject($"SavedTrajectory_{i + 1}_{item.id}");
                go.transform.SetParent(parent, false);
                LineRenderer lr = go.AddComponent<LineRenderer>();
                ConfigureLineRenderer(lr, item.color, 0.09f, 50 + i);
                lr.positionCount = item.samples.Count;

                for (int s = 0; s < item.samples.Count; s++)
                {
                    Vector2 p = item.samples[s].position;
                    lr.SetPosition(s, new Vector3(p.x, p.y, 0.15f * (i + 1)));
                }

                _savedLines[item.id] = lr;
            }
        }

        public void ClearSavedLines()
        {
            foreach (KeyValuePair<string, LineRenderer> kvp in _savedLines)
            {
                if (kvp.Value != null)
                {
                    Destroy(kvp.Value.gameObject);
                }
            }
            _savedLines.Clear();
        }

        public void ClearMarkers()
        {
            for (int i = 0; i < _spawnedMarkers.Count; i++)
            {
                if (_spawnedMarkers[i] != null)
                {
                    Destroy(_spawnedMarkers[i]);
                }
            }
            _spawnedMarkers.Clear();
        }

        private void SpawnMarker(Vector2 worldPos2D, string caption, Color color)
        {
            Transform parent = keyMarkersContainer != null ? keyMarkersContainer : transform;
            GameObject marker;

            if (keyPointMarkerPrefab != null)
            {
                marker = Instantiate(keyPointMarkerPrefab, new Vector3(worldPos2D.x, worldPos2D.y, 0f), Quaternion.identity, parent);
            }
            else
            {
                marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.transform.SetParent(parent, false);
                marker.transform.position = new Vector3(worldPos2D.x, worldPos2D.y, 0f);
                marker.transform.localScale = Vector3.one * 0.45f;
                Collider col = marker.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }

            marker.name = $"Marker_{caption}";
            Renderer rend = marker.GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                rend.material = new Material(sh) { color = color };
            }

            _spawnedMarkers.Add(marker);
        }
    }
}
