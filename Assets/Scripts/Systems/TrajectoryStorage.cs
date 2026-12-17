using System;
using System.Collections.Generic;
using System.IO;
using ProjectileLab33.Core;
using UnityEngine;

namespace ProjectileLab33.Systems
{
    /// <summary>
    /// Сохранение и восстановление конфигурации, списка до 5 траекторий для сравнения,
    /// истории экспериментов и лучших результатов в JSON (Application.persistentDataPath).
    /// </summary>
    public class TrajectoryStorage : MonoBehaviour
    {
        private const string SaveFileName = "projectile_lab33_save.json";
        private LabSaveData _cachedData;

        public string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public LabSaveData Data
        {
            get
            {
                if (_cachedData == null)
                {
                    Load();
                }
                return _cachedData;
            }
        }

        public LabSaveData Load()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    LabSaveData parsed = JsonUtility.FromJson<LabSaveData>(json);
                    if (parsed != null)
                    {
                        if (parsed.savedTrajectories == null) parsed.savedTrajectories = new List<ExperimentRecord>();
                        if (parsed.sessionHistory == null) parsed.sessionHistory = new List<ExperimentRecord>();
                        _cachedData = parsed;
                        return _cachedData;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TrajectoryStorage] Ошибка чтения сохранения: {ex.Message}");
            }

            _cachedData = new LabSaveData();
            SaveToDisk();
            return _cachedData;
        }

        public void SaveCurrentParameters(LaunchParameters parameters)
        {
            Data.currentParameters = parameters;
            SaveToDisk();
        }

        public void SetTutorialDismissed(bool dismissed)
        {
            Data.tutorialDismissed = dismissed;
            SaveToDisk();
        }

        public void SaveExperimentRecord(TrajectoryResult traj, TrajectoryResult oppositeModel = null)
        {
            ExperimentRecord rec = BuildRecord(traj, oppositeModel);
            Data.savedTrajectories.Add(rec);
            Data.sessionHistory.Add(rec);
            UpdateBestMetrics(traj);
            SaveToDisk();
        }

        public void RecordRunInHistory(TrajectoryResult traj, TrajectoryResult oppositeModel = null)
        {
            ExperimentRecord rec = BuildRecord(traj, oppositeModel);
            Data.sessionHistory.Add(rec);
            UpdateBestMetrics(traj);
            SaveToDisk();
        }

        public void OverwriteSavedTrajectories(IList<TrajectoryResult> currentSaved)
        {
            Data.savedTrajectories.Clear();
            if (currentSaved != null)
            {
                for (int i = 0; i < currentSaved.Count; i++)
                {
                    Data.savedTrajectories.Add(BuildRecord(currentSaved[i], null));
                }
            }
            SaveToDisk();
        }

        public void ClearHistory()
        {
            Data.sessionHistory.Clear();
            Data.bestRangeOverall = 0f;
            Data.bestRangeSummary = "Нет данных";
            SaveToDisk();
        }

        private void UpdateBestMetrics(TrajectoryResult traj)
        {
            if (traj == null) return;
            if (traj.rangeX >= Data.bestRangeOverall)
            {
                Data.bestRangeOverall = traj.rangeX;
                Data.bestRangeSummary = $"{traj.rangeX:F2} м ({traj.parameters.ToShortSummary()})";
                Data.bestOptimalAngleEstimate = traj.parameters.launchAngleDeg;
            }
        }

        private static ExperimentRecord BuildRecord(TrajectoryResult traj, TrajectoryResult opposite)
        {
            float discrepancy = opposite != null ? Mathf.Abs(traj.rangeX - opposite.rangeX) : 0f;
            return new ExperimentRecord
            {
                id = traj.id,
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                parameters = traj.parameters,
                rangeX = traj.rangeX,
                maxHeightY = traj.maxHeightY,
                flightTime = traj.flightTime,
                impactSpeed = traj.impactSpeed,
                rangeDiscrepancyWithOtherModel = discrepancy,
                colorHtml = "#" + ColorUtility.ToHtmlStringRGB(traj.color)
            };
        }

        private void SaveToDisk()
        {
            try
            {
                string json = JsonUtility.ToJson(_cachedData, true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TrajectoryStorage] Ошибка записи сохранения: {ex.Message}");
            }
        }
    }
}
