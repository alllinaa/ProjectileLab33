using System;
using System.Collections.Generic;
using ProjectileLab33.Core;
using ProjectileLab33.Systems;
using UnityEngine;

namespace ProjectileLab33.Simulation
{
    /// <summary>
    /// Главный контроллер жизненного цикла симуляции: запуск, пауза/возобновление (Space),
    /// сброс, сравнение до 5 траекторий и формирование записей экспериментов.
    /// </summary>
    public class SimulationController : MonoBehaviour
    {
        [Header("Ссылки на подсистемы")]
        [SerializeField] private TrajectoryVisualizer visualizer;
        [SerializeField] private MeasurementService measurementService;
        [SerializeField] private TrajectoryStorage storage;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private ParticleSystem impactParticles;

        [Header("Палитра траекторий (до 5 сравнений)")]
        [SerializeField] private Color[] comparisonPalette = new Color[]
        {
            new Color(0.15f, 0.82f, 0.98f),
            new Color(0.98f, 0.62f, 0.15f),
            new Color(0.45f, 0.92f, 0.35f),
            new Color(0.92f, 0.35f, 0.78f),
            new Color(0.75f, 0.55f, 1.00f)
        };

        public const int MaxSavedTrajectories = 5;

        public SimulationState State { get; private set; } = SimulationState.Idle;
        public LaunchParameters CurrentParameters { get; private set; } = LaunchParameters.Default;
        public TrajectoryResult ActiveTrajectory { get; private set; }
        public TrajectoryResult OppositeModelTrajectory { get; private set; }
        public TrajectorySample CurrentSample { get; private set; }
        public float ElapsedTime { get; private set; }

        private readonly List<TrajectoryResult> _savedTrajectories = new List<TrajectoryResult>();
        private int _paletteIndex;

        public IReadOnlyList<TrajectoryResult> SavedTrajectories => _savedTrajectories;

        public event Action<SimulationState> OnStateChanged;
        public event Action<TrajectoryResult> OnTrajectoryCalculated;
        public event Action<IReadOnlyList<TrajectoryResult>> OnSavedTrajectoriesChanged;
        public event Action<string> OnFeedbackMessage;

        public void ConfigureSubsystems(
            TrajectoryVisualizer vis,
            MeasurementService meas,
            TrajectoryStorage store,
            AudioManager audio,
            ParticleSystem particles)
        {
            visualizer = vis;
            measurementService = meas;
            storage = store;
            audioManager = audio;
            impactParticles = particles;
        }

        private void Start()
        {
            if (storage != null)
            {
                LabSaveData loaded = storage.Load();
                CurrentParameters = loaded.currentParameters;
                RestoreSavedRecords(loaded.savedTrajectories);
            }

            RecalculatePreview();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (State == SimulationState.Running)
                {
                    PauseSimulation();
                }
                else if (State == SimulationState.Paused)
                {
                    ResumeSimulation();
                }
            }

            if (State != SimulationState.Running || ActiveTrajectory == null)
            {
                return;
            }

            ElapsedTime += Time.deltaTime;

            if (ElapsedTime >= ActiveTrajectory.flightTime)
            {
                ElapsedTime = ActiveTrajectory.flightTime;
                CurrentSample = ActiveTrajectory.samples[ActiveTrajectory.samples.Count - 1];
                visualizer?.UpdateProjectileState(CurrentSample, false);
                CompleteSimulation();
                return;
            }

            CurrentSample = SampleAtTime(ActiveTrajectory, ElapsedTime);
            visualizer?.UpdateProjectileState(CurrentSample, true);
        }

        public void SetParameters(LaunchParameters parameters)
        {
            CurrentParameters = parameters;
            RecalculatePreview();
            storage?.SaveCurrentParameters(CurrentParameters);
        }

        public void RecalculatePreview()
        {
            Color activeColor = comparisonPalette[_paletteIndex % comparisonPalette.Length];
            ActiveTrajectory = TrajectorySolver.Solve(CurrentParameters, activeColor);

            LaunchParameters altParams = CurrentParameters;
            altParams.modelType = CurrentParameters.modelType == PhysicsModelType.AnalyticalNoDrag
                ? PhysicsModelType.NumericalLinearDrag
                : PhysicsModelType.AnalyticalNoDrag;
            OppositeModelTrajectory = TrajectorySolver.Solve(altParams, Color.gray);

            ElapsedTime = 0f;
            CurrentSample = ActiveTrajectory.samples.Count > 0 ? ActiveTrajectory.samples[0] : default;

            visualizer?.DisplayTrajectoryPreview(ActiveTrajectory);
            measurementService?.SetTrajectories(ActiveTrajectory, OppositeModelTrajectory);
            OnTrajectoryCalculated?.Invoke(ActiveTrajectory);
        }

        public bool TryStartSimulation(LaunchParameters parameters)
        {
            if (!ParameterValidator.Validate(parameters, out string error))
            {
                audioManager?.PlayError();
                OnFeedbackMessage?.Invoke(error);
                return false;
            }

            CurrentParameters = parameters;
            storage?.SaveCurrentParameters(CurrentParameters);

            _paletteIndex = (_paletteIndex + 1) % comparisonPalette.Length;
            RecalculatePreview();

            ElapsedTime = 0f;
            SetState(SimulationState.Running);
            audioManager?.PlayLaunch();
            OnFeedbackMessage?.Invoke($"Запуск: {CurrentParameters.ToShortSummary()}");
            return true;
        }

        public void PauseSimulation()
        {
            if (State != SimulationState.Running) return;
            SetState(SimulationState.Paused);
            audioManager?.PlayUiClick();
            OnFeedbackMessage?.Invoke("Симуляция на паузе (Space — продолжить).");
        }

        public void ResumeSimulation()
        {
            if (State != SimulationState.Paused) return;
            SetState(SimulationState.Running);
            audioManager?.PlayUiClick();
            OnFeedbackMessage?.Invoke("Симуляция возобновлена.");
        }

        public void ResetSimulation()
        {
            CurrentParameters = LaunchParameters.Default;
            storage?.SaveCurrentParameters(CurrentParameters);
            _paletteIndex = 0;
            RecalculatePreview();
            SetState(SimulationState.Idle);
            audioManager?.PlayUiClick();
            OnFeedbackMessage?.Invoke("Параметры и сцена сброшены к значениям по умолчанию.");
        }

        public bool TrySaveCurrentTrajectoryForComparison()
        {
            if (ActiveTrajectory == null)
            {
                audioManager?.PlayError();
                OnFeedbackMessage?.Invoke("Нет рассчитанной траектории для сохранения.");
                return false;
            }

            if (_savedTrajectories.Count >= MaxSavedTrajectories)
            {
                audioManager?.PlayError();
                OnFeedbackMessage?.Invoke($"Достигнут лимит сравнения ({MaxSavedTrajectories} траекторий). Удалите одну из сохранённых, чтобы добавить новую.");
                return false;
            }

            TrajectoryResult copy = new TrajectoryResult
            {
                id = Guid.NewGuid().ToString("N"),
                label = $"#{_savedTrajectories.Count + 1}: {ActiveTrajectory.parameters.ToShortSummary()}",
                parameters = ActiveTrajectory.parameters,
                color = comparisonPalette[_savedTrajectories.Count % comparisonPalette.Length],
                samples = new List<TrajectorySample>(ActiveTrajectory.samples),
                startPoint = ActiveTrajectory.startPoint,
                peakPoint = ActiveTrajectory.peakPoint,
                peakTime = ActiveTrajectory.peakTime,
                impactPoint = ActiveTrajectory.impactPoint,
                flightTime = ActiveTrajectory.flightTime,
                rangeX = ActiveTrajectory.rangeX,
                maxHeightY = ActiveTrajectory.maxHeightY,
                impactSpeed = ActiveTrajectory.impactSpeed
            };

            _savedTrajectories.Add(copy);
            visualizer?.RebuildSavedTrajectories(_savedTrajectories);
            storage?.SaveExperimentRecord(copy, OppositeModelTrajectory);
            audioManager?.PlayUiClick();
            OnSavedTrajectoriesChanged?.Invoke(_savedTrajectories);
            OnFeedbackMessage?.Invoke($"Траектория сохранена для сравнения ({_savedTrajectories.Count}/{MaxSavedTrajectories}).");
            return true;
        }

        public void RemoveSavedTrajectory(string id)
        {
            for (int i = _savedTrajectories.Count - 1; i >= 0; i--)
            {
                if (_savedTrajectories[i].id == id)
                {
                    _savedTrajectories.RemoveAt(i);
                    break;
                }
            }

            for (int i = 0; i < _savedTrajectories.Count; i++)
            {
                _savedTrajectories[i].color = comparisonPalette[i % comparisonPalette.Length];
                _savedTrajectories[i].label = $"#{i + 1}: {_savedTrajectories[i].parameters.ToShortSummary()}";
            }

            visualizer?.RebuildSavedTrajectories(_savedTrajectories);
            storage?.OverwriteSavedTrajectories(_savedTrajectories);
            audioManager?.PlayUiClick();
            OnSavedTrajectoriesChanged?.Invoke(_savedTrajectories);
        }

        public void ClearSavedTrajectories()
        {
            _savedTrajectories.Clear();
            visualizer?.ClearSavedLines();
            storage?.OverwriteSavedTrajectories(_savedTrajectories);
            audioManager?.PlayUiClick();
            OnSavedTrajectoriesChanged?.Invoke(_savedTrajectories);
        }

        private void CompleteSimulation()
        {
            SetState(SimulationState.Finished);
            audioManager?.PlayImpact();

            if (impactParticles != null)
            {
                impactParticles.transform.position = new Vector3(ActiveTrajectory.impactPoint.x, 0.05f, 0f);
                impactParticles.Play();
            }

            storage?.RecordRunInHistory(ActiveTrajectory, OppositeModelTrajectory);
            OnFeedbackMessage?.Invoke(
                $"Полёт завершён: L = {ActiveTrajectory.rangeX:F2} м, Hmax = {ActiveTrajectory.maxHeightY:F2} м, T = {ActiveTrajectory.flightTime:F2} с, v_уд = {ActiveTrajectory.impactSpeed:F2} м/с."
            );
        }

        private void RestoreSavedRecords(List<ExperimentRecord> records)
        {
            _savedTrajectories.Clear();
            if (records == null) return;

            int count = Mathf.Min(records.Count, MaxSavedTrajectories);
            for (int i = 0; i < count; i++)
            {
                ExperimentRecord rec = records[i];
                Color col = comparisonPalette[i % comparisonPalette.Length];
                TrajectoryResult solved = TrajectorySolver.Solve(rec.parameters, col, $"#{i + 1}: {rec.parameters.ToShortSummary()}");
                solved.id = string.IsNullOrEmpty(rec.id) ? Guid.NewGuid().ToString("N") : rec.id;
                _savedTrajectories.Add(solved);
            }

            visualizer?.RebuildSavedTrajectories(_savedTrajectories);
            OnSavedTrajectoriesChanged?.Invoke(_savedTrajectories);
        }

        private void SetState(SimulationState newState)
        {
            State = newState;
            OnStateChanged?.Invoke(State);
        }

        private static TrajectorySample SampleAtTime(TrajectoryResult traj, float t)
        {
            List<TrajectorySample> list = traj.samples;
            if (t <= list[0].time) return list[0];
            if (t >= list[list.Count - 1].time) return list[list.Count - 1];

            for (int i = 0; i < list.Count - 1; i++)
            {
                TrajectorySample a = list[i];
                TrajectorySample b = list[i + 1];
                if (t >= a.time && t <= b.time)
                {
                    float span = b.time - a.time;
                    float k = span > 1e-6f ? Mathf.Clamp01((t - a.time) / span) : 0f;
                    return new TrajectorySample
                    {
                        time = t,
                        position = Vector2.Lerp(a.position, b.position, k),
                        velocity = Vector2.Lerp(a.velocity, b.velocity, k)
                    };
                }
            }

            return list[list.Count - 1];
        }
    }
}
