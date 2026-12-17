#if UNITY_EDITOR
using ProjectileLab33.Simulation;
using ProjectileLab33.Systems;
using ProjectileLab33.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectileLab33.EditorTools
{
    /// <summary>
    /// Автоматический генератор готовой сцены виртуальной лаборатории (Тема №33).
    /// Запуск из верхнего меню Unity: Tools -> Lab 33 -> Build Complete Lab Scene.
    /// </summary>
    public static class LabSceneBuilder
    {
        [MenuItem("Tools/Lab 33/Build Complete Lab Scene")]
        public static void BuildCompleteScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // 1. Камера
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.10f, 0.15f);
                cam.transform.position = new Vector3(18f, 10f, -32f);
                cam.transform.eulerAngles = new Vector3(10f, 0f, 0f);
                if (cam.GetComponent<CameraRigController>() == null)
                {
                    cam.gameObject.AddComponent<CameraRigController>();
                }
            }
            CameraRigController cameraRig = cam != null ? cam.GetComponent<CameraRigController>() : null;

            // 2. Окружение и координатные оси
            GameObject env = new GameObject("Environment");
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "GroundPlane";
            ground.transform.SetParent(env.transform);
            ground.transform.position = new Vector3(50f, -0.15f, 0f);
            ground.transform.localScale = new Vector3(140f, 0.3f, 30f);
            SetColor(ground, new Color(0.16f, 0.20f, 0.26f));

            CreateAxis(env.transform, "AxisX", new Vector3(50f, 0.02f, 0f), new Vector3(100f, 0.06f, 0.06f), new Color(0.9f, 0.35f, 0.35f));
            CreateAxis(env.transform, "AxisY", new Vector3(0f, 20f, 0f), new Vector3(0.06f, 40f, 0.06f), new Color(0.35f, 0.9f, 0.45f));

            for (int x = 5; x <= 100; x += 5)
            {
                CreateAxis(env.transform, $"TickX_{x}", new Vector3(x, 0.15f, 0f), new Vector3(0.05f, 0.3f, 0.05f), Color.gray);
            }
            for (int y = 5; y <= 40; y += 5)
            {
                CreateAxis(env.transform, $"TickY_{y}", new Vector3(0f, y, 0f), new Vector3(0.3f, 0.05f, 0.05f), Color.gray);
            }

            // 3. Снаряд и вектор скорости
            GameObject simRoot = new GameObject("SimulationRoot");
            GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectile.name = "Projectile";
            projectile.transform.SetParent(simRoot.transform);
            projectile.transform.position = new Vector3(0f, 2f, 0f);
            projectile.transform.localScale = Vector3.one * 0.65f;
            SetColor(projectile, new Color(1f, 0.85f, 0.2f));

            GameObject arrowPivot = new GameObject("VelocityArrow");
            arrowPivot.transform.SetParent(projectile.transform, false);
            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "ArrowShaft";
            shaft.transform.SetParent(arrowPivot.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            shaft.transform.localScale = new Vector3(0.16f, 0.8f, 0.16f);
            SetColor(shaft, new Color(0.2f, 0.95f, 0.6f));

            GameObject trajContainer = new GameObject("TrajectoriesContainer");
            trajContainer.transform.SetParent(simRoot.transform);
            GameObject markersContainer = new GameObject("KeyMarkersContainer");
            markersContainer.transform.SetParent(simRoot.transform);

            // 4. Подсистемы
            GameObject systemsGo = new GameObject("LabSystems");
            AudioManager audioMgr = systemsGo.AddComponent<AudioManager>();
            TrajectoryStorage storage = systemsGo.AddComponent<TrajectoryStorage>();
            ReportExporter exporter = systemsGo.AddComponent<ReportExporter>();
            MeasurementService measService = systemsGo.AddComponent<MeasurementService>();
            measService.SetCamera(cam);

            TrajectoryVisualizer visualizer = systemsGo.AddComponent<TrajectoryVisualizer>();
            visualizer.ConfigureReferences(trajContainer.transform, markersContainer.transform, projectile.transform, arrowPivot.transform, null);

            SimulationController simController = systemsGo.AddComponent<SimulationController>();
            simController.ConfigureSubsystems(visualizer, measService, storage, audioMgr, null);

            // 5. EventSystem и Canvas UI
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            GameObject canvasGo = new GameObject("LabCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            UIController uiCtrl = canvasGo.AddComponent<UIController>();

            // HUD панель (слева параметры, справа измерения и легенда)
            GameObject hudPanel = CreatePanel(canvasGo.transform, "LabHudPanel", Vector2.zero, Vector2.one, new Color(0, 0, 0, 0));

            GameObject leftPanel = CreatePanel(hudPanel.transform, "LeftParamsPanel", new Vector2(0f, 0.05f), new Vector2(0.24f, 0.95f), new Color(0.10f, 0.13f, 0.18f, 0.92f));
            CreateLabel(leftPanel.transform, "Title", "ПАРАМЕТРЫ БРОСКА", 20, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.92f), new Vector2(0.95f, 0.98f));

            CreateParameterRow(leftPanel.transform, "Скорость v0 (1..50 м/с)", "20.0", 1f, 50f, 20f, 0.81f, out InputField spdIn, out Slider spdSl);
            CreateParameterRow(leftPanel.transform, "Угол α (0..90°)", "45.0", 0f, 90f, 45f, 0.69f, out InputField angIn, out Slider angSl);
            CreateParameterRow(leftPanel.transform, "Высота h0 (0..20 м)", "2.0", 0f, 20f, 2f, 0.57f, out InputField hgtIn, out Slider hgtSl);
            CreateParameterRow(leftPanel.transform, "Сопротивление k (0..0.5)", "0.05", 0f, 0.5f, 0.05f, 0.45f, out InputField drgIn, out Slider drgSl);

            CreateLabel(leftPanel.transform, "GravLbl", "Ускорение g (м/с²):", 15, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.36f), new Vector2(0.55f, 0.41f));
            InputField grvIn = CreateInputField(leftPanel.transform, "GravityInput", "9.81", new Vector2(0.58f, 0.36f), new Vector2(0.94f, 0.41f));

            Dropdown modDrop = CreateDropdown(leftPanel.transform, "ModelDropdown", new string[] { "Аналитическая (k=0)", "Численная RK4 (с k)" }, new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.34f));

            Button launchBtn = CreateButton(leftPanel.transform, "LaunchBtn", "ЗАПУСТИТЬ", new Color(0.18f, 0.68f, 0.38f), new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.26f));
            Button pauseBtn = CreateButton(leftPanel.transform, "PauseBtn", "Пауза (Space)", new Color(0.75f, 0.52f, 0.15f), new Vector2(0.06f, 0.13f), new Vector2(0.48f, 0.185f));
            Text pauseTxt = pauseBtn.GetComponentInChildren<Text>();
            Button resetBtn = CreateButton(leftPanel.transform, "ResetBtn", "Сброс", new Color(0.45f, 0.48f, 0.55f), new Vector2(0.52f, 0.13f), new Vector2(0.94f, 0.185f));

            Button saveTrajBtn = CreateButton(leftPanel.transform, "SaveTrajBtn", "Сохранить траекторию (до 5)", new Color(0.20f, 0.48f, 0.78f), new Vector2(0.06f, 0.065f), new Vector2(0.94f, 0.115f));
            Button menuBtn = CreateButton(leftPanel.transform, "MenuBtn", "В главное меню", new Color(0.32f, 0.35f, 0.42f), new Vector2(0.06f, 0.01f), new Vector2(0.94f, 0.055f));
            menuBtn.onClick.AddListener(uiCtrl.ShowMainMenu);

            // Правая панель: измерения и легенда
            GameObject rightPanel = CreatePanel(hudPanel.transform, "RightMetricsPanel", new Vector2(0.74f, 0.05f), new Vector2(0.99f, 0.95f), new Color(0.10f, 0.13f, 0.18f, 0.92f));
            CreateLabel(rightPanel.transform, "MeasTitle", "ИЗМЕРЕНИЯ И СРАВНЕНИЕ", 19, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.92f), new Vector2(0.95f, 0.98f));
            Text metTxt = CreateLabel(rightPanel.transform, "MetricsText", "L = 0 м", 16, TextAnchor.UpperLeft, new Vector2(0.06f, 0.67f), new Vector2(0.94f, 0.90f));
            Text diffTxt = CreateLabel(rightPanel.transform, "DiffText", "ΔL = 0 м", 14, TextAnchor.UpperLeft, new Vector2(0.06f, 0.58f), new Vector2(0.94f, 0.66f));
            diffTxt.color = new Color(1f, 0.82f, 0.35f);

            CreateLabel(rightPanel.transform, "LegTitle", "ЛЕГЕНДА ТРАЕКТОРИЙ (МАКС. 5):", 15, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.51f), new Vector2(0.94f, 0.56f));
            Text legTxt = CreateLabel(rightPanel.transform, "LegendText", "Нет сохранённых траекторий", 14, TextAnchor.UpperLeft, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.50f));

            Button clearLegBtn = CreateButton(rightPanel.transform, "ClearLegBtn", "Очистить сравнение", new Color(0.65f, 0.25f, 0.25f), new Vector2(0.06f, 0.15f), new Vector2(0.48f, 0.20f));
            clearLegBtn.onClick.AddListener(uiCtrl.ClearSavedTrajectoriesUi);
            Button resetCamBtn = CreateButton(rightPanel.transform, "ResetCamBtn", "Сбросить вид", new Color(0.32f, 0.45f, 0.58f), new Vector2(0.52f, 0.15f), new Vector2(0.94f, 0.20f));

            Button openRepBtn = CreateButton(rightPanel.transform, "OpenReportBtn", "Итоги и отчёт (CSV)", new Color(0.25f, 0.58f, 0.48f), new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.135f));
            openRepBtn.onClick.AddListener(uiCtrl.OpenReportScreen);

            Text fbTxt = CreateLabel(rightPanel.transform, "FeedbackText", "Готово к запуску", 14, TextAnchor.UpperLeft, new Vector2(0.06f, 0.01f), new Vector2(0.94f, 0.07f));
            fbTxt.color = new Color(0.65f, 0.90f, 1f);

            // Тултип при наведении на траекторию
            GameObject tipBoxGo = CreatePanel(hudPanel.transform, "TooltipBox", new Vector2(0.4f, 0.4f), new Vector2(0.55f, 0.52f), new Color(0.05f, 0.07f, 0.10f, 0.95f));
            RectTransform tipRect = tipBoxGo.GetComponent<RectTransform>();
            tipRect.anchorMin = Vector2.zero;
            tipRect.anchorMax = Vector2.zero;
            tipRect.sizeDelta = new Vector2(260f, 105f);
            Text tipTxt = CreateLabel(tipBoxGo.transform, "TooltipText", "", 14, TextAnchor.UpperLeft, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            tipBoxGo.SetActive(false);

            // Главное меню
            GameObject menuPanel = CreatePanel(canvasGo.transform, "MainMenuPanel", Vector2.zero, Vector2.one, new Color(0.07f, 0.09f, 0.14f, 0.97f));
            CreateLabel(menuPanel.transform, "MenuHeader", "ВИРТУАЛЬНАЯ ЛАБОРАТОРИЯ ПО ФИЗИКЕ №33\nДвижение тела под углом к горизонту", 32, TextAnchor.MiddleCenter, new Vector2(0.2f, 0.72f), new Vector2(0.8f, 0.88f));

            // Кнопки выровнены равномерно по центру
            CreateButton(menuPanel.transform, "BtnNewSim", "Новая симуляция", new Color(0.18f, 0.65f, 0.38f), new Vector2(0.38f, 0.56f), new Vector2(0.62f, 0.64f)).onClick.AddListener(uiCtrl.OpenNewSimulation);
            CreateButton(menuPanel.transform, "BtnReport", "Отчёт и итоги", new Color(0.55f, 0.42f, 0.75f), new Vector2(0.38f, 0.44f), new Vector2(0.62f, 0.52f)).onClick.AddListener(uiCtrl.OpenReportScreen);
            CreateButton(menuPanel.transform, "BtnSettings", "Настройки", new Color(0.35f, 0.40f, 0.48f), new Vector2(0.38f, 0.32f), new Vector2(0.62f, 0.40f)).onClick.AddListener(uiCtrl.OpenSettingsScreen);
            CreateButton(menuPanel.transform, "BtnQuit", "Выход", new Color(0.65f, 0.25f, 0.25f), new Vector2(0.38f, 0.20f), new Vector2(0.62f, 0.28f)).onClick.AddListener(uiCtrl.QuitApplication);

            // Экран отчёта
            GameObject repPanel = CreatePanel(canvasGo.transform, "ReportPanel", Vector2.zero, Vector2.one, new Color(0.08f, 0.10f, 0.15f, 0.98f));
            CreateLabel(repPanel.transform, "RepHeader", "ИТОГИ ЭКСПЕРИМЕНТОВ И СВОДНЫЙ ОТЧЁТ", 26, TextAnchor.MiddleCenter, new Vector2(0.15f, 0.88f), new Vector2(0.85f, 0.95f));
            Text repSumTxt = CreateLabel(repPanel.transform, "RepSummary", "Сводка", 18, TextAnchor.MiddleCenter, new Vector2(0.10f, 0.79f), new Vector2(0.90f, 0.86f));
            Text repTblTxt = CreateLabel(repPanel.transform, "RepTable", "Таблица", 15, TextAnchor.UpperLeft, new Vector2(0.10f, 0.22f), new Vector2(0.90f, 0.77f));
            Text expStatTxt = CreateLabel(repPanel.transform, "ExportStatus", "", 14, TextAnchor.MiddleLeft, new Vector2(0.10f, 0.13f), new Vector2(0.90f, 0.20f));
            CreateButton(repPanel.transform, "BtnExportCsv", "Экспортировать в CSV", new Color(0.18f, 0.65f, 0.38f), new Vector2(0.25f, 0.05f), new Vector2(0.48f, 0.11f)).onClick.AddListener(uiCtrl.ExportReportCsv);
            CreateButton(repPanel.transform, "BtnRepBack", "Назад в меню", new Color(0.35f, 0.40f, 0.48f), new Vector2(0.52f, 0.05f), new Vector2(0.75f, 0.11f)).onClick.AddListener(uiCtrl.ShowMainMenu);
            repPanel.SetActive(false);

            // Экран настроек
            GameObject setPanel = CreatePanel(canvasGo.transform, "SettingsPanel", Vector2.zero, Vector2.one, new Color(0.08f, 0.10f, 0.15f, 0.98f));
            CreateLabel(setPanel.transform, "SetHeader", "НАСТРОЙКИ ЛАБОРАТОРИИ", 26, TextAnchor.MiddleCenter, new Vector2(0.25f, 0.80f), new Vector2(0.75f, 0.88f));
            CreateLabel(setPanel.transform, "VolLbl", "Громкость звуковых эффектов:", 18, TextAnchor.MiddleLeft, new Vector2(0.30f, 0.65f), new Vector2(0.55f, 0.71f));
            Slider volSl = CreateSlider(setPanel.transform, "VolumeSlider", 0f, 1f, 0.8f, new Vector2(0.56f, 0.66f), new Vector2(0.72f, 0.70f));
            CreateButton(setPanel.transform, "BtnSetBack", "Назад в меню", new Color(0.35f, 0.40f, 0.48f), new Vector2(0.40f, 0.45f), new Vector2(0.60f, 0.52f)).onClick.AddListener(uiCtrl.ShowMainMenu);
            setPanel.SetActive(false);

            // Обучающий оверлей при первом запуске
            GameObject tutPanel = CreatePanel(canvasGo.transform, "TutorialOverlay", new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f), new Color(0.05f, 0.08f, 0.13f, 0.96f));
            
            // ИСПРАВЛЕНО: все строки склеены через + и символы \n
            CreateLabel(tutPanel.transform, "TutText",
                "КРАТКАЯ ИНСТРУКЦИЯ ПО РАБОТЕ В ЛАБОРАТОРИИ:\n\n" +
                "1. Слева задайте начальную скорость v0, угол α, высоту h0 и выберите модель (аналитическую или численную с сопротивлением k).\n" +
                "2. Нажмите «ЗАПУСТИТЬ». Для паузы используйте кнопку или клавишу Space.\n" +
                "3. Наведите курсор на любую точку траектории, чтобы увидеть координаты (x, y), время t и компоненты скорости (vx, vy).\n" +
                "4. Нажмите «Сохранить траекторию», чтобы сравнить до 5 кривых на одной сцене.\n" +
                "5. Камера: ПКМ — вращение, СКМ — панорама, Колесо — зум.",
                18, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.90f));
                
            CreateButton(tutPanel.transform, "BtnTutOk", "Понятно, приступить к работе", new Color(0.18f, 0.65f, 0.38f), new Vector2(0.30f, 0.06f), new Vector2(0.70f, 0.16f)).onClick.AddListener(uiCtrl.DismissTutorial);
            tutPanel.SetActive(false);

            uiCtrl.InitializeReferences(
                simController, measService, storage, exporter, cameraRig, audioMgr,
                menuPanel, hudPanel, repPanel, setPanel, tutPanel,
                spdIn, spdSl, angIn, angSl, hgtIn, hgtSl, drgIn, drgSl, grvIn, modDrop,
                launchBtn, pauseBtn, pauseTxt, resetBtn, saveTrajBtn, resetCamBtn,
                metTxt, diffTxt, fbTxt, legTxt, tipRect, tipTxt,
                repSumTxt, repTblTxt, expStatTxt, volSl
            );

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainLabScene.unity");
            Debug.Log("[LabSceneBuilder] Сцена Assets/Scenes/MainLabScene.unity успешно создана и настроена!");
        }

        private static void SetColor(GameObject go, Color c)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                r.sharedMaterial = new Material(sh) { color = c };
            }
        }

        private static void CreateAxis(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            SetColor(go, color);
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 min, Vector2 max, Color bg)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = bg;
            return go;
        }

        private static Text CreateLabel(Transform parent, string name, string content, int fontSize, TextAnchor align, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Text txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = Color.white;
            txt.supportRichText = true;
            return txt;
        }

        private static InputField CreateInputField(Transform parent, string name, string defaultText, Vector2 min, Vector2 max)
        {
            GameObject go = CreatePanel(parent, name, min, max, new Color(0.18f, 0.22f, 0.30f));
            Text txt = CreateLabel(go.transform, "Text", defaultText, 15, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f));
            InputField field = go.AddComponent<InputField>();
            field.textComponent = txt;
            field.text = defaultText;
            return field;
        }

        private static Slider CreateSlider(Transform parent, string name, float minVal, float maxVal, float val, Vector2 min, Vector2 max)
        {
            GameObject go = CreatePanel(parent, name, min, max, new Color(0.22f, 0.26f, 0.34f));
            Slider sl = go.AddComponent<Slider>();
            sl.minValue = minVal;
            sl.maxValue = maxVal;
            sl.value = val;

            GameObject handle = CreatePanel(go.transform, "Handle", new Vector2(0.45f, 0f), new Vector2(0.55f, 1f), new Color(0.25f, 0.80f, 0.98f));
            sl.handleRect = handle.GetComponent<RectTransform>();
            sl.targetGraphic = handle.GetComponent<Image>();
            return sl;
        }

        private static Dropdown CreateDropdown(Transform parent, string name, string[] options, Vector2 min, Vector2 max)
        {
            GameObject go = CreatePanel(parent, name, min, max, new Color(0.18f, 0.22f, 0.30f));
            Text caption = CreateLabel(go.transform, "Label", options[0], 15, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.05f), new Vector2(0.90f, 0.95f));
            Dropdown dd = go.AddComponent<Dropdown>();
            dd.captionText = caption;

            GameObject template = CreatePanel(go.transform, "Template", new Vector2(0f, -1.8f), new Vector2(1f, 0f), new Color(0.14f, 0.17f, 0.24f));
            GameObject item = CreatePanel(template.transform, "Item", new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Color(0.20f, 0.25f, 0.35f));
            Toggle toggle = item.AddComponent<Toggle>();
            Text itemLabel = CreateLabel(item.transform, "Item Label", "Option", 14, TextAnchor.MiddleLeft, new Vector2(0.05f, 0f), new Vector2(0.95f, 1f));
            dd.template = template.GetComponent<RectTransform>();
            dd.itemText = itemLabel;
            template.SetActive(false);

            dd.ClearOptions();
            dd.AddOptions(new System.Collections.Generic.List<string>(options));
            return dd;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color bg, Vector2 min, Vector2 max)
        {
            GameObject go = CreatePanel(parent, name, min, max, bg);
            Button btn = go.AddComponent<Button>();
            CreateLabel(go.transform, "Label", label, 15, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            return btn;
        }

        private static void CreateParameterRow(Transform parent, string title, string defText, float minV, float maxV, float defV, float topY, out InputField input, out Slider slider)
        {
            CreateLabel(parent, title + "_Lbl", title, 14, TextAnchor.MiddleLeft, new Vector2(0.06f, topY + 0.045f), new Vector2(0.65f, topY + 0.09f));
            input = CreateInputField(parent, title + "_In", defText, new Vector2(0.67f, topY + 0.045f), new Vector2(0.94f, topY + 0.09f));
            slider = CreateSlider(parent, title + "_Sl", minV, maxV, defV, new Vector2(0.06f, topY), new Vector2(0.94f, topY + 0.035f));
        }
    }
}
#endif