using System.Collections.Generic;
using System.Text;
using ProjectileLab33.Core;
using ProjectileLab33.Simulation;
using ProjectileLab33.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectileLab33.UI
{
    public class UIController : MonoBehaviour
    {
        [Header("Подсистемы")]
        [SerializeField] private SimulationController simulation;
        [SerializeField] private MeasurementService measurementService;
        [SerializeField] private TrajectoryStorage storage;
        [SerializeField] private ReportExporter reportExporter;
        [SerializeField] private CameraRigController cameraRig;
        [SerializeField] private AudioManager audioManager;

        [Header("Экраны (Panels)")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject labHudPanel;
        [SerializeField] private GameObject reportPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject tutorialOverlay;

        [Header("Поля ввода параметров")]
        [SerializeField] private InputField speedInput;
        [SerializeField] private Slider speedSlider;
        [SerializeField] private InputField angleInput;
        [SerializeField] private Slider angleSlider;
        [SerializeField] private InputField heightInput;
        [SerializeField] private Slider heightSlider;
        [SerializeField] private InputField dragInput;
        [SerializeField] private Slider dragSlider;
        [SerializeField] private InputField gravityInput;
        [SerializeField] private Dropdown modelDropdown;

        [Header("Кнопки симуляции")]
        [SerializeField] private Button launchButton;
        [SerializeField] private Button pauseResumeButton;
        [SerializeField] private Text pauseResumeButtonText;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button saveTrajectoryButton;
        [SerializeField] private Button resetCameraButton;

        [Header("Измерения и легенда")]
        [SerializeField] private Text metricsText;
        [SerializeField] private Text comparisonDiffText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Text legendListText;
        [SerializeField] private RectTransform tooltipBox;
        [SerializeField] private Text tooltipText;

        [Header("Отчёт и настройки")]
        [SerializeField] private Text reportSummaryText;
        [SerializeField] private Text reportTableText;
        [SerializeField] private Text exportStatusText;
        [SerializeField] private Slider volumeSlider;

        private bool _isSyncingUi;

        public void InitializeReferences(
            SimulationController sim, MeasurementService meas, TrajectoryStorage store, ReportExporter exporter,
            CameraRigController camRig, AudioManager audio,
            GameObject menuPnl, GameObject hudPnl, GameObject repPnl, GameObject setPnl, GameObject tutPnl,
            InputField spdIn, Slider spdSl, InputField angIn, Slider angSl,
            InputField hgtIn, Slider hgtSl, InputField drgIn, Slider drgSl,
            InputField grvIn, Dropdown modDrop,
            Button launchBtn, Button pauseBtn, Text pauseTxt, Button resetBtn, Button saveTrajBtn, Button resetCamBtn,
            Text metTxt, Text diffTxt, Text fbTxt, Text legTxt,
            RectTransform tipBox, Text tipTxt,
            Text repSumTxt, Text repTblTxt, Text expStatTxt, Slider volSl)
        {
            simulation = sim; measurementService = meas; storage = store; reportExporter = exporter;
            cameraRig = camRig; audioManager = audio;
            mainMenuPanel = menuPnl; labHudPanel = hudPnl; reportPanel = repPnl; settingsPanel = setPnl; tutorialOverlay = tutPnl;
            speedInput = spdIn; speedSlider = spdSl;
            angleInput = angIn; angleSlider = angSl;
            heightInput = hgtIn; heightSlider = hgtSl;
            dragInput = drgIn; dragSlider = drgSl;
            gravityInput = grvIn; modelDropdown = modDrop;
            launchButton = launchBtn; pauseResumeButton = pauseBtn; pauseResumeButtonText = pauseTxt;
            resetButton = resetBtn; saveTrajectoryButton = saveTrajBtn; resetCameraButton = resetCamBtn;
            metricsText = metTxt; comparisonDiffText = diffTxt; feedbackText = fbTxt; legendListText = legTxt;
            tooltipBox = tipBox; tooltipText = tipTxt;
            reportSummaryText = repSumTxt; reportTableText = repTblTxt; exportStatusText = expStatTxt; volumeSlider = volSl;
        }

        private void Start()
        {
            AutoBindIfMissing();
            BindEvents();

            if (simulation != null)
            {
                SyncFieldsFromParameters(simulation.CurrentParameters);
                UpdateMetricsDisplay(simulation.ActiveTrajectory);
                UpdateLegendDisplay(simulation.SavedTrajectories);
            }
            ShowMainMenu();
        }

        private void AutoBindIfMissing()
        {
            // Подсистемы
            if (simulation == null) simulation = FindAnyObjectByType<SimulationController>();
            if (measurementService == null) measurementService = FindAnyObjectByType<MeasurementService>();
            if (storage == null) storage = FindAnyObjectByType<TrajectoryStorage>();
            if (reportExporter == null) reportExporter = FindAnyObjectByType<ReportExporter>();
            if (cameraRig == null) cameraRig = FindAnyObjectByType<CameraRigController>();
            if (audioManager == null) audioManager = FindAnyObjectByType<AudioManager>();

            // Панели
            if (mainMenuPanel == null) mainMenuPanel = GameObject.Find("MainMenuPanel");
            if (labHudPanel == null) labHudPanel = GameObject.Find("LabHudPanel");
            if (reportPanel == null) reportPanel = GameObject.Find("ReportPanel");
            if (settingsPanel == null) settingsPanel = GameObject.Find("SettingsPanel");
            if (tutorialOverlay == null) tutorialOverlay = GameObject.Find("TutorialOverlay");

            // Кнопки
            if (launchButton == null) launchButton = FindButton("LaunchBtn");
            if (pauseResumeButton == null) pauseResumeButton = FindButton("PauseBtn");
            if (resetButton == null) resetButton = FindButton("ResetBtn");
            if (saveTrajectoryButton == null) saveTrajectoryButton = FindButton("SaveTrajBtn");
            if (resetCameraButton == null) resetCameraButton = FindButton("ResetCamBtn");
            if (pauseResumeButtonText == null && pauseResumeButton != null)
                pauseResumeButtonText = pauseResumeButton.GetComponentInChildren<Text>();

            // Поля ввода и слайдеры
            if (speedInput == null) speedInput = FindInput("Скорость v0 (1..50 м/с)_In");
            if (speedSlider == null) speedSlider = FindSlider("Скорость v0 (1..50 м/с)_Sl");
            if (angleInput == null) angleInput = FindInput("Угол α (0..90°)_In");
            if (angleSlider == null) angleSlider = FindSlider("Угол α (0..90°)_Sl");
            if (heightInput == null) heightInput = FindInput("Высота h0 (0..20 м)_In");
            if (heightSlider == null) heightSlider = FindSlider("Высота h0 (0..20 м)_Sl");
            if (dragInput == null) dragInput = FindInput("Сопротивление k (0..0.5)_In");
            if (dragSlider == null) dragSlider = FindSlider("Сопротивление k (0..0.5)_Sl");
            if (gravityInput == null) gravityInput = FindInput("GravityInput");
            if (modelDropdown == null) modelDropdown = FindDropdown("ModelDropdown");

            // Тексты
            if (metricsText == null) metricsText = FindText("MetricsText");
            if (comparisonDiffText == null) comparisonDiffText = FindText("DiffText");
            if (feedbackText == null) feedbackText = FindText("FeedbackText");
            if (legendListText == null) legendListText = FindText("LegendText");
            if (reportSummaryText == null) reportSummaryText = FindText("RepSummary");
            if (reportTableText == null) reportTableText = FindText("RepTable");
            if (exportStatusText == null) exportStatusText = FindText("ExportStatus");
            if (volumeSlider == null) volumeSlider = FindSlider("VolumeSlider");
            if (tooltipBox == null)
            {
                var go = GameObject.Find("TooltipBox");
                if (go != null) tooltipBox = go.GetComponent<RectTransform>();
            }
            if (tooltipText == null) tooltipText = FindText("TooltipText");

            // Кнопки, которые не были в полях, но имеют обработчики
            if (mainMenuPanel != null)
            {
                var btnNew = mainMenuPanel.transform.Find("BtnNewSim")?.GetComponent<Button>();
                if (btnNew != null) btnNew.onClick.AddListener(OpenNewSimulation);
                var btnCmp = mainMenuPanel.transform.Find("BtnCompare")?.GetComponent<Button>();
                if (btnCmp != null) btnCmp.onClick.AddListener(OpenComparisonView);
                var btnRep = mainMenuPanel.transform.Find("BtnReport")?.GetComponent<Button>();
                if (btnRep != null) btnRep.onClick.AddListener(OpenReportScreen);
                var btnSet = mainMenuPanel.transform.Find("BtnSettings")?.GetComponent<Button>();
                if (btnSet != null) btnSet.onClick.AddListener(OpenSettingsScreen);
                var btnQuit = mainMenuPanel.transform.Find("BtnQuit")?.GetComponent<Button>();
                if (btnQuit != null) btnQuit.onClick.AddListener(QuitApplication);
            }

            if (reportPanel != null)
            {
                var btnCsv = reportPanel.transform.Find("BtnExportCsv")?.GetComponent<Button>();
                if (btnCsv != null) btnCsv.onClick.AddListener(ExportReportCsv);
                var btnBack = reportPanel.transform.Find("BtnRepBack")?.GetComponent<Button>();
                if (btnBack != null) btnBack.onClick.AddListener(ShowMainMenu);
            }

            if (settingsPanel != null)
            {
                var btnBack = settingsPanel.transform.Find("BtnSetBack")?.GetComponent<Button>();
                if (btnBack != null) btnBack.onClick.AddListener(ShowMainMenu);
            }

            if (tutorialOverlay != null)
            {
                var btnOk = tutorialOverlay.transform.Find("BtnTutOk")?.GetComponent<Button>();
                if (btnOk != null) btnOk.onClick.AddListener(DismissTutorial);
            }

            // Кнопки внутри лаборатории (LabHudPanel)
            if (labHudPanel != null)
            {
                var btnMenu = labHudPanel.transform.Find("LeftParamsPanel/MenuBtn")?.GetComponent<Button>();
                if (btnMenu != null) btnMenu.onClick.AddListener(ShowMainMenu);

                var btnClear = labHudPanel.transform.Find("RightMetricsPanel/ClearLegBtn")?.GetComponent<Button>();
                if (btnClear != null) btnClear.onClick.AddListener(ClearSavedTrajectoriesUi);

                var btnOpenRep = labHudPanel.transform.Find("RightMetricsPanel/OpenReportBtn")?.GetComponent<Button>();
                if (btnOpenRep != null) btnOpenRep.onClick.AddListener(OpenReportScreen);
            }
        }

        private Button FindButton(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Button>() : null;
        }

        private InputField FindInput(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<InputField>() : null;
        }

        private Slider FindSlider(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Slider>() : null;
        }

        private Dropdown FindDropdown(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Dropdown>() : null;
        }

        private Text FindText(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Text>() : null;
        }

        private void Update()
        {
            if (labHudPanel == null || !labHudPanel.activeInHierarchy || measurementService == null || tooltipBox == null)
                return;

            if (measurementService.TryGetTooltipAtScreenPoint(Input.mousePosition, out string tip, out Vector2 anchor))
            {
                tooltipBox.gameObject.SetActive(true);
                tooltipBox.position = anchor + new Vector2(18f, -18f);
                if (tooltipText != null) tooltipText.text = tip;
            }
            else
            {
                tooltipBox.gameObject.SetActive(false);
            }
        }

        private void BindEvents()
        {
            if (simulation != null)
            {
                simulation.OnStateChanged += HandleSimulationStateChanged;
                simulation.OnTrajectoryCalculated += UpdateMetricsDisplay;
                simulation.OnSavedTrajectoriesChanged += UpdateLegendDisplay;
                simulation.OnFeedbackMessage += ShowFeedback;
            }

            if (speedSlider != null) speedSlider.onValueChanged.AddListener(v => OnSliderChanged(speedInput, v, "F1"));
            if (angleSlider != null) angleSlider.onValueChanged.AddListener(v => OnSliderChanged(angleInput, v, "F1"));
            if (heightSlider != null) heightSlider.onValueChanged.AddListener(v => OnSliderChanged(heightInput, v, "F1"));
            if (dragSlider != null) dragSlider.onValueChanged.AddListener(v => OnSliderChanged(dragInput, v, "F2"));

            if (speedInput != null) speedInput.onEndEdit.AddListener(_ => PreviewFromInputs());
            if (angleInput != null) angleInput.onEndEdit.AddListener(_ => PreviewFromInputs());
            if (heightInput != null) heightInput.onEndEdit.AddListener(_ => PreviewFromInputs());
            if (dragInput != null) dragInput.onEndEdit.AddListener(_ => PreviewFromInputs());
            if (gravityInput != null) gravityInput.onEndEdit.AddListener(_ => PreviewFromInputs());
            if (modelDropdown != null) modelDropdown.onValueChanged.AddListener(_ => PreviewFromInputs());

            if (launchButton != null) launchButton.onClick.AddListener(OnLaunchClicked);
            if (pauseResumeButton != null) pauseResumeButton.onClick.AddListener(OnPauseResumeClicked);
            if (resetButton != null) resetButton.onClick.AddListener(OnResetClicked);
            if (saveTrajectoryButton != null) saveTrajectoryButton.onClick.AddListener(() => simulation?.TrySaveCurrentTrajectoryForComparison());
            if (resetCameraButton != null) resetCameraButton.onClick.AddListener(() => cameraRig?.ResetView());
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(v => audioManager?.SetVolume(v));
        }

        public void ShowMainMenu() { SetActivePanels(menu: true, hud: false, report: false, settings: false); audioManager?.PlayUiClick(); }
        public void OpenNewSimulation() { SetActivePanels(menu: false, hud: true, report: false, settings: false); if (tutorialOverlay != null && storage != null && !storage.Data.tutorialDismissed) tutorialOverlay.SetActive(true); audioManager?.PlayUiClick(); }
        public void OpenComparisonView() { OpenNewSimulation(); ShowFeedback($"Режим сравнения: активно {simulation?.SavedTrajectories.Count ?? 0} из {SimulationController.MaxSavedTrajectories} траекторий."); }
        public void OpenReportScreen() { SetActivePanels(menu: false, hud: false, report: true, settings: false); RefreshReportScreen(); audioManager?.PlayUiClick(); }
        public void OpenSettingsScreen() { SetActivePanels(menu: false, hud: false, report: false, settings: true); audioManager?.PlayUiClick(); }
        public void DismissTutorial() { if (tutorialOverlay != null) tutorialOverlay.SetActive(false); storage?.SetTutorialDismissed(true); audioManager?.PlayUiClick(); }

        public void ExportReportCsv()
        {
            if (reportExporter == null || storage == null) return;
            string path = reportExporter.ExportToCsv(storage.Data.sessionHistory, out _);
            if (exportStatusText != null)
            {
                if (string.IsNullOrEmpty(path))
                    exportStatusText.text = "Не удалось сохранить CSV. Смотрите Console.";
                else
                    exportStatusText.text = $"CSV сохранён:\n{path}";
            }
            audioManager?.PlayUiClick();
        }

        public void ClearSavedTrajectoriesUi() => simulation?.ClearSavedTrajectories();

        public void QuitApplication()
        {
            audioManager?.PlayUiClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnSliderChanged(InputField targetField, float value, string fmt)
        {
            if (_isSyncingUi) return;
            _isSyncingUi = true;
            if (targetField != null) targetField.text = value.ToString(fmt);
            _isSyncingUi = false;
            PreviewFromInputs();
        }

        private void PreviewFromInputs()
        {
            if (_isSyncingUi || simulation == null) return;
            if (TryReadParametersFromUi(out LaunchParameters p, out _))
            {
                SyncSlidersFromParameters(p);
                simulation.SetParameters(p);
            }
        }

        private void OnLaunchClicked()
        {
            if (simulation == null) return;
            if (!TryReadParametersFromUi(out LaunchParameters p, out string parseError))
            {
                audioManager?.PlayError();
                ShowFeedback(parseError);
                return;
            }
            if (simulation.TryStartSimulation(p)) SyncSlidersFromParameters(p);
        }

        private void OnPauseResumeClicked()
        {
            if (simulation == null) return;
            if (simulation.State == SimulationState.Running) simulation.PauseSimulation();
            else if (simulation.State == SimulationState.Paused) simulation.ResumeSimulation();
        }

        private void OnResetClicked()
        {
            if (simulation == null) return;
            simulation.ResetSimulation();
            SyncFieldsFromParameters(simulation.CurrentParameters);
        }

        private void HandleSimulationStateChanged(SimulationState state)
        {
            if (pauseResumeButton != null) pauseResumeButton.interactable = (state == SimulationState.Running || state == SimulationState.Paused);
            if (pauseResumeButtonText != null) pauseResumeButtonText.text = state == SimulationState.Paused ? "Продолжить (Space)" : "Пауза (Space)";
        }

        private void UpdateMetricsDisplay(TrajectoryResult result)
        {
            if (result == null || metricsText == null) return;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"<b>Модель:</b> {(result.parameters.modelType == PhysicsModelType.AnalyticalNoDrag ? "Аналитическая (k=0)" : $"Численная RK4 (k={result.parameters.dragCoefficient:F2})")}");
            sb.AppendLine($"<b>Дальность полёта L:</b> {result.rangeX:F2} м");
            sb.AppendLine($"<b>Макс. высота H_max:</b> {result.maxHeightY:F2} м");
            sb.AppendLine($"<b>Время полёта T:</b> {result.flightTime:F2} с");
            sb.AppendLine($"<b>Скорость падения v_уд:</b> {result.impactSpeed:F2} м/с");
            metricsText.text = sb.ToString();
            if (comparisonDiffText != null && measurementService != null)
                comparisonDiffText.text = measurementService.BuildModelComparisonText();
        }

        private void UpdateLegendDisplay(IReadOnlyList<TrajectoryResult> saved)
        {
            if (legendListText == null) return;
            if (saved == null || saved.Count == 0)
            {
                legendListText.text = "Сохранённых траекторий пока нет.\nНажмите \"Сохранить траекторию\", чтобы добавить до 5 кривых для сравнения.";
                return;
            }
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < saved.Count; i++)
            {
                TrajectoryResult t = saved[i];
                string hex = ColorUtility.ToHtmlStringRGB(t.color);
                sb.AppendLine($"<color=#{hex}>■</color> <b>#{i + 1}</b> α={t.parameters.launchAngleDeg:F0}°, v0={t.parameters.initialSpeed:F0} → L={t.rangeX:F1}м, H={t.maxHeightY:F1}м");
            }
            legendListText.text = sb.ToString();
        }

        private void RefreshReportScreen()
        {
            if (storage == null || reportExporter == null) return;
            List<ExperimentRecord> history = storage.Data.sessionHistory;
            if (reportSummaryText != null) reportSummaryText.text = reportExporter.BuildSummaryText(history);
            if (reportTableText != null)
            {
                if (history.Count == 0) { reportTableText.text = "История экспериментов пуста."; return; }
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("<b>№ | Модель | v0 | α | h0 | k | L (м) | Hmax (м) | T (с) | v_уд (м/с)</b>");
                int start = Mathf.Max(0, history.Count - 15);
                for (int i = start; i < history.Count; i++)
                {
                    ExperimentRecord r = history[i];
                    string m = r.parameters.modelType == PhysicsModelType.AnalyticalNoDrag ? "Анал." : "Числ.";
                    sb.AppendLine($"{i + 1} | {m} | {r.parameters.initialSpeed:F1} | {r.parameters.launchAngleDeg:F1}° | {r.parameters.initialHeight:F1} | {r.parameters.dragCoefficient:F2} | {r.rangeX:F2} | {r.maxHeightY:F2} | {r.flightTime:F2} | {r.impactSpeed:F2}");
                }
                reportTableText.text = sb.ToString();
            }
        }

        private bool TryReadParametersFromUi(out LaunchParameters p, out string error)
        {
            p = LaunchParameters.Default;
            if (!ParameterValidator.TryParseFloat(speedInput != null ? speedInput.text : "", out p.initialSpeed)) { error = "Введите корректное числовое значение скорости v0."; return false; }
            if (!ParameterValidator.TryParseFloat(angleInput != null ? angleInput.text : "", out p.launchAngleDeg)) { error = "Введите корректное числовое значение угла α."; return false; }
            if (!ParameterValidator.TryParseFloat(heightInput != null ? heightInput.text : "", out p.initialHeight)) { error = "Введите корректное числовое значение высоты h0."; return false; }
            if (!ParameterValidator.TryParseFloat(dragInput != null ? dragInput.text : "", out p.dragCoefficient)) { error = "Введите корректное числовое значение коэффициента сопротивления k."; return false; }
            if (!ParameterValidator.TryParseFloat(gravityInput != null ? gravityInput.text : "", out p.gravity)) { error = "Введите корректное числовое значение ускорения g."; return false; }
            p.modelType = (modelDropdown != null && modelDropdown.value == 1) ? PhysicsModelType.NumericalLinearDrag : PhysicsModelType.AnalyticalNoDrag;
            error = string.Empty;
            return true;
        }

        private void SyncFieldsFromParameters(LaunchParameters p)
        {
            _isSyncingUi = true;
            if (speedInput != null) speedInput.text = p.initialSpeed.ToString("F1");
            if (angleInput != null) angleInput.text = p.launchAngleDeg.ToString("F1");
            if (heightInput != null) heightInput.text = p.initialHeight.ToString("F1");
            if (dragInput != null) dragInput.text = p.dragCoefficient.ToString("F2");
            if (gravityInput != null) gravityInput.text = p.gravity.ToString("F2");
            if (modelDropdown != null) modelDropdown.value = (int)p.modelType;
            SyncSlidersFromParameters(p);
            _isSyncingUi = false;
        }

        private void SyncSlidersFromParameters(LaunchParameters p)
        {
            if (speedSlider != null) speedSlider.value = Mathf.Clamp(p.initialSpeed, ParameterValidator.MinSpeed, ParameterValidator.MaxSpeed);
            if (angleSlider != null) angleSlider.value = Mathf.Clamp(p.launchAngleDeg, ParameterValidator.MinAngleDeg, ParameterValidator.MaxAngleDeg);
            if (heightSlider != null) heightSlider.value = Mathf.Clamp(p.initialHeight, ParameterValidator.MinHeight, ParameterValidator.MaxHeight);
            if (dragSlider != null) dragSlider.value = Mathf.Clamp(p.dragCoefficient, ParameterValidator.MinDrag, ParameterValidator.MaxDrag);
        }

        private void ShowFeedback(string message) { if (feedbackText != null) feedbackText.text = message; }

        private void SetActivePanels(bool menu, bool hud, bool report, bool settings)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(menu);
            if (labHudPanel != null) labHudPanel.SetActive(hud);
            if (reportPanel != null) reportPanel.SetActive(report);
            if (settingsPanel != null) settingsPanel.SetActive(settings);
        }
    }
}