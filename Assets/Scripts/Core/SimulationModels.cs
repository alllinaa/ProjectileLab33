using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectileLab33.Core
{
    /// <summary>
    /// Доступные физические модели расчёта движения тела под углом к горизонту.
    /// </summary>
    public enum PhysicsModelType
    {
        AnalyticalNoDrag = 0,
        NumericalLinearDrag = 1
    }

    /// <summary>
    /// Состояние симуляции в реальном времени.
    /// </summary>
    public enum SimulationState
    {
        Idle,
        Running,
        Paused,
        Finished
    }

    /// <summary>
    /// Начальные условия и параметры физической модели.
    /// </summary>
    [Serializable]
    public struct LaunchParameters
    {
        [Tooltip("Начальная скорость v0 (м/с), диапазон 1..50")]
        public float initialSpeed;

        [Tooltip("Угол броска к горизонту alpha (градусы), диапазон 0..90")]
        public float launchAngleDeg;

        [Tooltip("Начальная высота h0 (м), диапазон 0..20")]
        public float initialHeight;

        [Tooltip("Коэффициент линейного сопротивления воздуха k (1/с), диапазон 0..0.5")]
        public float dragCoefficient;

        [Tooltip("Ускорение свободного падения g (м/с^2), по умолчанию 9.81")]
        public float gravity;

        [Tooltip("Выбранная модель расчёта")]
        public PhysicsModelType modelType;

        public static LaunchParameters Default => new LaunchParameters
        {
            initialSpeed = 20f,
            launchAngleDeg = 45f,
            initialHeight = 2f,
            dragCoefficient = 0.05f,
            gravity = 9.81f,
            modelType = PhysicsModelType.AnalyticalNoDrag
        };

        public string ToShortSummary()
        {
            string modelLabel = modelType == PhysicsModelType.AnalyticalNoDrag ? "Анал." : $"Числ. (k={dragCoefficient:F2})";
            return $"{modelLabel} | v0={initialSpeed:F1} м/с, α={launchAngleDeg:F1}°, h0={initialHeight:F1} м, g={gravity:F2}";
        }
    }

    /// <summary>
    /// Кинематическое состояние точки траектории в момент времени t.
    /// </summary>
    [Serializable]
    public struct TrajectorySample
    {
        public float time;
        public Vector2 position;
        public Vector2 velocity;

        public float Speed => velocity.magnitude;
    }

    /// <summary>
    /// Итоговые характеристики траектории и ключевые точки.
    /// </summary>
    [Serializable]
    public class TrajectoryResult
    {
        public string id;
        public string label;
        public LaunchParameters parameters;
        public Color color;
        public List<TrajectorySample> samples = new List<TrajectorySample>();

        public Vector2 startPoint;
        public Vector2 peakPoint;
        public float peakTime;
        public Vector2 impactPoint;
        public float flightTime;
        public float rangeX;
        public float maxHeightY;
        public float impactSpeed;
    }

    /// <summary>
    /// Запись о выполненном эксперименте для отчёта и сравнения.
    /// </summary>
    [Serializable]
    public class ExperimentRecord
    {
        public string id;
        public string timestamp;
        public LaunchParameters parameters;
        public float rangeX;
        public float maxHeightY;
        public float flightTime;
        public float impactSpeed;
        public float rangeDiscrepancyWithOtherModel;
        public string colorHtml;
    }

    /// <summary>
    /// Контейнер данных для сохранения в JSON.
    /// </summary>
    [Serializable]
    public class LabSaveData
    {
        public LaunchParameters currentParameters = LaunchParameters.Default;
        public List<ExperimentRecord> savedTrajectories = new List<ExperimentRecord>();
        public List<ExperimentRecord> sessionHistory = new List<ExperimentRecord>();
        public float bestRangeOverall;
        public string bestRangeSummary = "Нет данных";
        public float bestOptimalAngleEstimate = 45f;
        public bool tutorialDismissed;
    }
}
