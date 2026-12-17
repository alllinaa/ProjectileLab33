using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ProjectileLab33.Core;
using UnityEngine;

namespace ProjectileLab33.Systems
{
    /// <summary>
    /// Формирование сводного отчёта по экспериментам и экспорт в CSV.
    /// Файл сохраняется в папку Reports рядом с .exe (в билде) или в корне проекта (в редакторе).
    /// </summary>
    public class ReportExporter : MonoBehaviour
    {
        public string ExportToCsv(IList<ExperimentRecord> records, out string exportedFilePath)
        {
            string fileName = $"ProjectileLab33_Report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            string baseDir;

#if UNITY_EDITOR
            // В редакторе: папка на уровень выше Assets (корень проекта)
            baseDir = Path.GetDirectoryName(Application.dataPath);
#else
            // В собранной игре: папка рядом с .exe
            baseDir = Path.GetDirectoryName(Application.dataPath);
            if (string.IsNullOrEmpty(baseDir))
            {
                baseDir = Directory.GetCurrentDirectory();
            }
#endif

            string reportsFolder = Path.Combine(baseDir, "Reports");
            try
            {
                Directory.CreateDirectory(reportsFolder);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ReportExporter] Не удалось создать папку Reports: {e.Message}");
                exportedFilePath = string.Empty;
                return string.Empty;
            }

            exportedFilePath = Path.Combine(reportsFolder, fileName);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Index;Timestamp;Model;v0_m_s;Angle_deg;h0_m;Drag_k;Gravity_g;Range_L_m;MaxHeight_H_m;FlightTime_T_s;ImpactSpeed_m_s;ModelDiff_dL_m");

            if (records != null)
            {
                for (int i = 0; i < records.Count; i++)
                {
                    ExperimentRecord r = records[i];
                    LaunchParameters p = r.parameters;
                    string model = p.modelType == PhysicsModelType.AnalyticalNoDrag ? "Analytical" : "Numerical_RK4";

                    sb.AppendLine(string.Join(";",
                        (i + 1).ToString(CultureInfo.InvariantCulture),
                        r.timestamp,
                        model,
                        p.initialSpeed.ToString("F2", CultureInfo.InvariantCulture),
                        p.launchAngleDeg.ToString("F2", CultureInfo.InvariantCulture),
                        p.initialHeight.ToString("F2", CultureInfo.InvariantCulture),
                        p.dragCoefficient.ToString("F3", CultureInfo.InvariantCulture),
                        p.gravity.ToString("F2", CultureInfo.InvariantCulture),
                        r.rangeX.ToString("F3", CultureInfo.InvariantCulture),
                        r.maxHeightY.ToString("F3", CultureInfo.InvariantCulture),
                        r.flightTime.ToString("F3", CultureInfo.InvariantCulture),
                        r.impactSpeed.ToString("F3", CultureInfo.InvariantCulture),
                        r.rangeDiscrepancyWithOtherModel.ToString("F3", CultureInfo.InvariantCulture)
                    ));
                }
            }

            try
            {
                File.WriteAllText(exportedFilePath, sb.ToString(), new UTF8Encoding(true));
                Debug.Log($"[ReportExporter] CSV успешно сохранён: {exportedFilePath}");
                return exportedFilePath;
            }
            catch (Exception e)
            {
                Debug.LogError($"[ReportExporter] Ошибка записи CSV: {e.Message}");
                exportedFilePath = string.Empty;
                return string.Empty;
            }
        }

        public string BuildSummaryText(IList<ExperimentRecord> records)
        {
            if (records == null || records.Count == 0)
            {
                return "Экспериментов пока не проведено. Запустите хотя бы один бросок.";
            }

            ExperimentRecord best = records[0];
            for (int i = 1; i < records.Count; i++)
            {
                if (records[i].rangeX > best.rangeX)
                {
                    best = records[i];
                }
            }

            return $"Всего экспериментов: {records.Count} | Макс. дальность L_max = {best.rangeX:F2} м " +
                   $"(оптимальный угол в выборке α = {best.parameters.launchAngleDeg:F1}°, v0 = {best.parameters.initialSpeed:F1} м/с)";
        }
    }
}