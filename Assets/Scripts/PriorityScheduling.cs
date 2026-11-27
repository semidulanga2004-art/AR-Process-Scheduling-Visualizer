
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;

public class PriorityScheduling : MonoBehaviour
{
    private const float ProcessLabelRowHeight = 1.8f;
    private const float SelectedProcessLabelLaneHeight = 4.4f;
    private const float ProcessLabelCharacterSize = 0.024f;
    private const float ProcessLabelScale = 2.75f;
    private const float ProcessHorizontalSpacing = 0.42f;

    public Transform cpu;
    public Material learningPanelMaterial;

    private string[] processNames = { "P1", "P2", "P3", "P4", "P5" };
    private int[] burstTimes = { 4, 3, 2, 5, 1 };
    [Header("Animation Settings")]
public float secondsPerBurstUnit = 3.53f;
    private int[] priorities = { 3, 1, 2, 4, 2 };
    private bool hasStarted = false;

    private GameObject[] processes;
    private GameObject[] processBlocksForDiagnostics;
    private GameObject[] completionStatusLabels;
    private TextMesh learningText;
    private int currentTime;

        public void StartSimulation()
        {
            Debug.Log("[PriorityDiag] StartSimulation called. componentEnabled=" + isActiveAndEnabled
                + ", root=" + (gameObject != null ? gameObject.name : "<null>")
                + ", rootValid=" + (transform != null)
                + ", cpuReferenceValid=" + (cpu != null), this);
            try
            {
            if (hasStarted)
            {
                Debug.Log("[PriorityDiag] StartSimulation ignored because simulation already started.", this);
                return;
            }

            if (cpu == null)
            {
                Transform foundCPU = transform.Find("CPU");
                if (foundCPU != null)
                    cpu = foundCPU;
            }

            if (cpu == null)
            {
                Debug.LogError("CPU child not found!");
                Debug.LogError("[PriorityDiag] Startup aborted: CPU reference is invalid.", this);
                return;
            }

            Debug.Log("[PriorityDiag] Startup references valid. rootInstanceId=" + gameObject.GetInstanceID()
                + ", rootActive=" + gameObject.activeInHierarchy
                + ", cpu=" + cpu.name + ", cpuWorldPosition=" + cpu.position, this);

            hasStarted = true;

            // Keep core process creation and scheduling independent of optional teaching UI setup.
            CreateProcesses();
            StartCoroutine(RunPriority());

            try
            {
                CreateLearningPanel();
                UpdateExplanation("All processes are waiting for the CPU. Smaller priority numbers mean higher priority.");
                Transform cpuLabel = cpu.Find("CPULabel");
                if (cpuLabel != null)
                {
                    TMP_Text label = cpuLabel.GetComponent<TMP_Text>();
                    if (label != null)
                    {
                        label.text = "CPU\nRuns one process at a time";
                        label.alignment = TextAlignmentOptions.Center;
                        RectTransform rect = label.rectTransform;
                        rect.localPosition = new Vector3(0f, -1.6f, 0f);
                        // The CPU mesh is scaled non-uniformly (.25, .05, .25).
                        // Compensate its Y scale so the label inherits a uniform world scale.
                        rect.localScale = new Vector3(1f, 5f, 1f);
                        rect.sizeDelta = new Vector2(1.8f, 0.5f);
                        label.enableAutoSizing = true;
                        label.fontSizeMin = 3f;
                        label.fontSizeMax = 5f;
                        label.overflowMode = TextOverflowModes.Ellipsis;
                        LogTextLayout("CPU label", label);
                    }
                }
                Transform queueLabel = transform.Find("ReadyQueueLabel");
                if (queueLabel != null)
                {
                    TMP_Text label = queueLabel.GetComponent<TMP_Text>();
                    if (label != null)
                    {
                        label.text = "READY QUEUE\nProcesses waiting for CPU";
                        label.alignment = TextAlignmentOptions.Center;
                        RectTransform rect = label.rectTransform;
                        rect.localPosition = new Vector3(0f, 0.62f, 0.4f);
                        rect.sizeDelta = new Vector2(1.8f, 0.16f);
                        label.enableAutoSizing = true;
                        label.fontSizeMin = 2f;
                        label.fontSizeMax = 3f;
                        label.overflowMode = TextOverflowModes.Ellipsis;
                        LogTextLayout("Ready Queue label", label);
                    }
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
                Debug.LogWarning("Priority learning UI setup failed; process scheduling will continue. " + exception);
            }
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[PriorityDiag] Exception during Priority startup.", this);
                Debug.LogException(exception, this);
                throw;
            }
        }

    void CreateProcesses()
    {
        processes = new GameObject[processNames.Length];
        processBlocksForDiagnostics = new GameObject[processNames.Length];
        completionStatusLabels = new GameObject[processNames.Length];

        for (int i = 0; i < processNames.Length; i++)
        {
            GameObject block = null;
            try
            {
            block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Debug.Log("[PriorityDiag] Process creation: name=" + processNames[i]
                + ", created=" + (block != null)
                + (block != null ? ", instanceId=" + block.GetInstanceID() : ""), this);
            block.name = processNames[i];
            block.transform.SetParent(transform, false);
            block.SetActive(true);

            block.transform.localPosition =
                new Vector3(GetProcessQueueX(i), 0.15f, 0.4f);

            block.transform.localScale =
                new Vector3(0.18f, 0.18f, 0.18f);

            

            GameObject label = new GameObject("Label");
            label.transform.SetParent(block.transform, false);
            label.transform.localPosition = new Vector3(0, ProcessLabelRowHeight, 0);
            label.transform.localScale = Vector3.one * ProcessLabelScale;

            TextMesh text = label.AddComponent<TextMesh>();
            text.text = processNames[i]
                + "\nBurst: " + burstTimes[i]
                + "\nPriority: " + priorities[i];

            text.fontSize = 48;
            text.characterSize = 0.025f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            ProcessBlockStyle.Apply(block, i, text);
            // ProcessBlockStyle is shared with other algorithms; override only
            // this Priority label's geometry after applying its shared styling.
            text.characterSize = ProcessLabelCharacterSize;
            LogTextLayout(processNames[i] + " information", text);

            GameObject completionStatus = new GameObject("CompletionStatusLabel");
            completionStatus.transform.SetParent(block.transform, false);
            completionStatus.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            completionStatus.transform.localScale = Vector3.one * ProcessLabelScale;
            TextMesh completionText = completionStatus.AddComponent<TextMesh>();
            completionText.text = "Completed";
            completionText.fontSize = 64;
            completionText.characterSize = ProcessLabelCharacterSize;
            completionText.anchor = TextAnchor.MiddleCenter;
            completionText.alignment = TextAlignment.Center;
            completionText.fontStyle = FontStyle.Bold;
            completionText.color = new Color32(24, 94, 70, 255);
            completionStatus.SetActive(false);
            completionStatusLabels[i] = completionStatus;
            LogTextLayout(processNames[i] + " completion status", completionText);

            Renderer blockRenderer = block.GetComponent<Renderer>();
            if (blockRenderer == null)
                Debug.LogError("Priority process block has no Renderer: " + block.name);
            else
            {
                blockRenderer.enabled = true;
                blockRenderer.material.color = ProcessBlockStyle.GetProcessColor(i);
            }

            processes[i] = block;
            processBlocksForDiagnostics[i] = block;
            LogProcessState("created", block, Camera.main);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[PriorityDiag] Exception creating process index=" + i
                    + ", name=" + processNames[i] + ".", this);
                Debug.LogException(exception, this);
                throw;
            }
        }

        int validReferences = 0;
        int activeObjects = 0;
        for (int i = 0; i < processes.Length; i++)
        {
            if (processes[i] == null) continue;
            validReferences++;
            if (processes[i].activeInHierarchy) activeObjects++;
        }
        Debug.Log("[PriorityDiag] Creation loop complete. expected=" + processNames.Length
            + ", arrayLength=" + processes.Length + ", validReferences=" + validReferences
            + ", activeInHierarchy=" + activeObjects + ", allFiveActive="
            + (validReferences == 5 && activeObjects == 5), this);
    }

    void LogProcessState(string stage, GameObject block, Camera camera)
    {
        if (block == null)
        {
            Debug.LogError("[PriorityDiag] Process state unavailable at stage=" + stage + ": GameObject is null.", this);
            return;
        }

        Renderer renderer = block.GetComponent<Renderer>();
        Material material = renderer != null ? renderer.sharedMaterial : null;
        string renderInfo = renderer == null
            ? "renderer=<missing>"
            : "rendererEnabled=" + renderer.enabled
                + ", material=" + (material != null ? material.name : "<null>")
                + ", shader=" + (material != null && material.shader != null ? material.shader.name : "<null>")
                + ", bounds=" + renderer.bounds;

        string cameraInfo = camera == null
            ? "mainCamera=<missing>"
            : "cameraDistance=" + Vector3.Distance(camera.transform.position, block.transform.position);

        Debug.Log("[PriorityDiag] Process state stage=" + stage
            + ", name=" + block.name
            + ", instanceId=" + block.GetInstanceID()
            + ", activeSelf=" + block.activeSelf
            + ", activeInHierarchy=" + block.activeInHierarchy
            + ", parent=" + (block.transform.parent != null ? block.transform.parent.name : "<none>")
            + ", localPosition=" + block.transform.localPosition
            + ", worldPosition=" + block.transform.position
            + ", localScale=" + block.transform.localScale
            + ", " + renderInfo + ", " + cameraInfo, this);
    }

    void LogCameraAndProcesses(string stage)
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("[PriorityDiag] " + stage + ": Camera.main is missing.", this);
        }
        else
        {
            Debug.Log("[PriorityDiag] " + stage + ": Main Camera found. name=" + camera.name
                + ", worldPosition=" + camera.transform.position
                + ", worldRotation=" + camera.transform.rotation
                + ", worldRotationEuler=" + camera.transform.rotation.eulerAngles
                + ", nearClip=" + camera.nearClipPlane
                + ", farClip=" + camera.farClipPlane
                + ", cullingMask=" + camera.cullingMask
                + ", cullingMaskNames=" + string.Join(",", GetLayerNames(camera.cullingMask)), this);
        }

        if (processes == null) return;
        for (int i = 0; i < processes.Length; i++)
            LogProcessState(stage, processes[i], camera);
    }

    string[] GetLayerNames(int layerMask)
    {
        System.Collections.Generic.List<string> names = new System.Collections.Generic.List<string>();
        for (int layer = 0; layer < 32; layer++)
            if ((layerMask & (1 << layer)) != 0)
                names.Add(LayerMask.LayerToName(layer));
        return names.ToArray();
    }

    void CreateLearningPanel()
    {
        GameObject panel = new GameObject("PriorityLearningPanel");
        panel.transform.SetParent(transform, false);
        panel.transform.localPosition = new Vector3(0f, 1.32f, 0.38f);
        panel.transform.localScale = Vector3.one;

        GameObject background = GameObject.CreatePrimitive(PrimitiveType.Quad);
        background.name = "PanelBackground";
        background.transform.SetParent(panel.transform, false);
        background.transform.localPosition = Vector3.zero;
        background.transform.localScale = new Vector3(1.7f, 0.52f, 1f);
        Destroy(background.GetComponent<Collider>());
        Renderer backgroundRenderer = background.GetComponent<Renderer>();
        if (backgroundRenderer != null)
            backgroundRenderer.sortingOrder = 0;
        SetLearningPanelMaterial(backgroundRenderer);

        GameObject textObject = new GameObject("Explanation");
        textObject.transform.SetParent(panel.transform, false);
        textObject.transform.localPosition = new Vector3(0f, 0f, -0.0001f);
        textObject.transform.localScale = Vector3.one;
        learningText = textObject.AddComponent<TextMesh>();
        learningText.anchor = TextAnchor.MiddleCenter;
        learningText.alignment = TextAlignment.Center;
        learningText.fontSize = 48;
        // TextMesh characterSize is measured in world units and inherits the
        // SchedulingLab zoom scale. Keep the glyph height near the process-label size.
        learningText.characterSize = 0.02f;
        learningText.color = Color.white;
        MeshRenderer explanationRenderer = textObject.GetComponent<MeshRenderer>();
        if (explanationRenderer != null)
            explanationRenderer.sortingOrder = 1;
        LogTextLayout("Priority explanation", learningText);
    }

    void LogTextLayout(string labelName, TMP_Text text)
    {
        RectTransform rect = text.rectTransform;
        Vector2 worldRectSize = Vector2.Scale(rect.sizeDelta,
            new Vector2(rect.lossyScale.x, rect.lossyScale.y));
        Debug.Log("[PriorityTextDiag] " + labelName
            + ", text=" + text.text.Replace("\n", " | ")
            + ", fontSize=" + text.fontSize
            + ", autoSize=" + text.enableAutoSizing
            + ", autoSizeRange=" + text.fontSizeMin + "-" + text.fontSizeMax
            + ", rectSize=" + rect.sizeDelta
            + ", worldRectSize=" + worldRectSize
            + ", localScale=" + rect.localScale
            + ", lossyScale=" + rect.lossyScale
            + ", rootScale=" + transform.lossyScale, this);
    }

    void LogTextLayout(string labelName, TextMesh text)
    {
        Renderer textRenderer = text.GetComponent<Renderer>();
        Bounds worldBounds = textRenderer != null ? textRenderer.bounds : new Bounds();
        Camera camera = Camera.main;
        Rect screenBounds = textRenderer != null && camera != null
            ? ProjectBounds(worldBounds, camera)
            : new Rect();
        Debug.Log("[PriorityTextDiag] " + labelName
            + ", text=" + text.text.Replace("\n", " | ")
            + ", fontSize=" + text.fontSize
            + ", characterSize=" + text.characterSize
            + ", estimatedWorldGlyphHeight=" + (text.characterSize * text.transform.lossyScale.y)
            + ", localPosition=" + text.transform.localPosition
            + ", localScale=" + text.transform.localScale
            + ", lossyScale=" + text.transform.lossyScale
            + ", worldBounds=" + worldBounds
            + ", screenBounds=" + screenBounds
            + ", rootScale=" + transform.lossyScale, this);
    }

    Rect ProjectBounds(Bounds bounds, Camera camera)
    {
        float minX = float.PositiveInfinity;
        float minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float maxY = float.NegativeInfinity;
        bool hasVisibleCorner = false;

        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 worldCorner = new Vector3(
                (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
            Vector3 screenCorner = camera.WorldToScreenPoint(worldCorner);
            if (screenCorner.z <= 0f) continue;

            hasVisibleCorner = true;
            minX = Mathf.Min(minX, screenCorner.x);
            minY = Mathf.Min(minY, screenCorner.y);
            maxX = Mathf.Max(maxX, screenCorner.x);
            maxY = Mathf.Max(maxY, screenCorner.y);
        }

        return hasVisibleCorner ? Rect.MinMaxRect(minX, minY, maxX, maxY) : new Rect();
    }

    float GetProcessQueueX(int processIndex)
    {
        return (processIndex - (processNames.Length - 1) * 0.5f) * ProcessHorizontalSpacing;
    }

    void LogProcessLabelSpacing(string stage)
    {
        Camera camera = Camera.main;
        if (camera == null || processBlocksForDiagnostics == null) return;

        List<KeyValuePair<string, Rect>> screenLabels = new List<KeyValuePair<string, Rect>>();
        List<KeyValuePair<string, Rect>> allVisibleText = new List<KeyValuePair<string, Rect>>();
        for (int i = 0; i < processBlocksForDiagnostics.Length; i++)
        {
            GameObject block = processBlocksForDiagnostics[i];
            if (block == null) continue;

            LogProcessTextBounds(stage, processNames[i] + " information", block.transform.Find("Label"),
                camera, screenLabels, allVisibleText, true);
            Transform status = block.transform.Find("CompletionStatusLabel");
            if (status != null && status.gameObject.activeInHierarchy)
                LogProcessTextBounds(stage, processNames[i] + " completion status", status,
                    camera, screenLabels, allVisibleText, false);
        }

        screenLabels.Sort((left, right) => left.Value.center.x.CompareTo(right.Value.center.x));
        for (int i = 1; i < screenLabels.Count; i++)
        {
            float horizontalGap = screenLabels[i].Value.xMin - screenLabels[i - 1].Value.xMax;
            float verticalGap = Mathf.Max(screenLabels[i].Value.yMin - screenLabels[i - 1].Value.yMax,
                screenLabels[i - 1].Value.yMin - screenLabels[i].Value.yMax);
            bool rectanglesOverlap = screenLabels[i].Value.Overlaps(screenLabels[i - 1].Value);
            Debug.Log("[PriorityTextDiag] adjacentLabelGapPixels stage=" + stage
                + ", left=" + screenLabels[i - 1].Key
                + ", right=" + screenLabels[i].Key
                + ", horizontalGap=" + horizontalGap
                + ", verticalGap=" + verticalGap
                + ", screenRectOverlap=" + rectanglesOverlap, this);
        }

        for (int i = 0; i < allVisibleText.Count; i++)
        {
            for (int j = i + 1; j < allVisibleText.Count; j++)
            {
                Rect a = allVisibleText[i].Value;
                Rect b = allVisibleText[j].Value;
                if (a.Overlaps(b))
                    Debug.LogWarning("[PriorityTextDiag] textOverlap stage=" + stage
                        + ", first=" + allVisibleText[i].Key + ", second=" + allVisibleText[j].Key
                        + ", horizontalGap=" + Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax)
                        + ", verticalGap=" + Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax), this);
            }
        }
    }

    void LogProcessTextBounds(string stage, string labelName, Transform labelTransform, Camera camera,
        List<KeyValuePair<string, Rect>> screenLabels,
        List<KeyValuePair<string, Rect>> allVisibleText, bool isProcessInformation)
    {
        if (labelTransform == null || !labelTransform.gameObject.activeInHierarchy) return;
        Renderer labelRenderer = labelTransform.GetComponent<Renderer>();
        if (labelRenderer == null || !labelRenderer.enabled) return;

        Rect screenBounds = ProjectBounds(labelRenderer.bounds, camera);
        if (isProcessInformation)
            screenLabels.Add(new KeyValuePair<string, Rect>(labelName, screenBounds));
        allVisibleText.Add(new KeyValuePair<string, Rect>(labelName, screenBounds));
        Debug.Log("[PriorityTextDiag] labelBounds stage=" + stage
            + ", process=" + labelName
            + ", worldPosition=" + labelTransform.position
            + ", worldBounds=" + labelRenderer.bounds
            + ", screenBounds=" + screenBounds
            + ", cameraPixelRect=" + camera.pixelRect
            + ", insideViewport=" + camera.pixelRect.Contains(screenBounds.min)
                + "&&" + camera.pixelRect.Contains(screenBounds.max), this);
    }

    void SetLearningPanelMaterial(Renderer panelRenderer)
    {
        if (panelRenderer == null) return;
        if (learningPanelMaterial == null)
        {
            Debug.LogError("Priority learning panel material is not assigned on SchedulingLab.", this);
            panelRenderer.enabled = false;
            return;
        }

        Shader shader = learningPanelMaterial.shader;
        if (shader == null || shader.name != "Universal Render Pipeline/Unlit")
        {
            Debug.LogError("Priority learning panel requires URP/Unlit. Assigned shader: "
                + (shader != null ? shader.name : "<null>"), this);
            panelRenderer.enabled = false;
            return;
        }
        if (!learningPanelMaterial.HasProperty("_Surface")
            || learningPanelMaterial.GetFloat("_Surface") < 0.5f
            || learningPanelMaterial.renderQueue < 3000)
        {
            Debug.LogError("Priority panel material is not configured for transparent URP rendering.", this);
            panelRenderer.enabled = false;
            return;
        }

        panelRenderer.sharedMaterial = learningPanelMaterial;
        Material activeMaterial = panelRenderer.sharedMaterial;
        Debug.Log("Priority panel material assigned. sameAsset=" + (activeMaterial == learningPanelMaterial)
            + ", shader=" + (activeMaterial != null && activeMaterial.shader != null ? activeMaterial.shader.name : "<null>")
            + ", surface=" + learningPanelMaterial.GetFloat("_Surface")
            + ", alpha=" + learningPanelMaterial.GetColor("_BaseColor").a
            + ", renderQueue=" + (activeMaterial != null ? activeMaterial.renderQueue : -1), this);
    }

    void UpdateExplanation(string message)
    {
        if (learningText != null)
            learningText.text = WrapExplanation(message, 42);
    }

    string WrapExplanation(string message, int maxCharactersPerLine)
    {
        string[] paragraphs = message.Split('\n');
        StringBuilder wrapped = new StringBuilder();
        for (int paragraphIndex = 0; paragraphIndex < paragraphs.Length; paragraphIndex++)
        {
            if (paragraphIndex > 0)
                wrapped.Append('\n');

            string[] words = paragraphs[paragraphIndex].Split(' ');
            int lineLength = 0;
            foreach (string word in words)
            {
                if (word.Length == 0) continue;
                if (lineLength > 0 && lineLength + 1 + word.Length > maxCharactersPerLine)
                {
                    wrapped.Append('\n');
                    lineLength = 0;
                }
                else if (lineLength > 0)
                {
                    wrapped.Append(' ');
                    lineLength++;
                }

                wrapped.Append(word);
                lineLength += word.Length;
            }
        }
        return wrapped.ToString();
    }

    void SetWaitingAppearance(int selectedIndex)
    {
        for (int i = 0; i < processes.Length; i++)
        {
            if (processes[i] == null) continue;
            Renderer renderer = processes[i].GetComponent<Renderer>();
            if (i == selectedIndex)
                renderer.material.color = new Color32(255, 196, 72, 255);
        }
    }

    IEnumerator RunPriority()
    {
        Debug.Log("[PriorityDiag] RunPriority coroutine started.", this);
        yield return new WaitForSeconds(2f);
        int validAtStart = 0;
        if (processes != null)
            for (int i = 0; i < processes.Length; i++)
                if (processes[i] != null) validAtStart++;
        Debug.Log("[PriorityDiag] Animation initial state. processArrayLength="
            + (processes != null ? processes.Length : 0) + ", validReferences=" + validAtStart
            + ", receivedFiveValidReferences=" + (validAtStart == 5), this);
        LogCameraAndProcesses("animation start after initial wait");
        LogProcessLabelSpacing("waiting before execution");
        UpdateExplanation("The algorithm compares priority values. The smallest number wins.");

        // Find the process with the highest priority.
        // A smaller priority number means higher priority.
        bool[] completed = new bool[processNames.Length];

        for (int count = 0; count < processes.Length; count++)
        {
            int bestIndex = -1;

            for (int i = 0; i < processes.Length; i++)
            {
                if (completed[i] || processes[i] == null)
                    continue;

                if (bestIndex == -1 ||
                    priorities[i] < priorities[bestIndex])
                {
                    bestIndex = i;
                }
            }

            if (bestIndex == -1)
                break;

            GameObject currentProcess = processes[bestIndex];
            TextMesh processLabel = currentProcess.GetComponentInChildren<TextMesh>();
            Vector3 start = Vector3.zero;
            Vector3 end = Vector3.zero;
            float duration = 0f;
            float elapsed = 0f;
            Vector3 lastLoggedPosition = Vector3.zero;
            float lastDiagnosticTime = 0f;
            bool loggedPositionChange = false;
            bool loggedLabelMidpoint = false;
            try
            {
            Debug.Log("[PriorityDiag] Selected process=" + processNames[bestIndex]
                + ", instanceId=" + currentProcess.GetInstanceID()
                + ", startWorldPosition=" + currentProcess.transform.position
                + ", targetWorldPosition=" + cpu.position
                + ", active=" + currentProcess.activeInHierarchy, this);
            SetWaitingAppearance(bestIndex);
            if (processLabel != null)
            {
                processLabel.transform.localPosition = new Vector3(0f, SelectedProcessLabelLaneHeight, 0f);
                LogTextLayout(processNames[bestIndex] + " moving information", processLabel);
            }
            LogProcessLabelSpacing("selected " + processNames[bestIndex]);
            StringBuilder comparison = new StringBuilder("Compare priorities: ");
            bool firstRemaining = true;
            for (int i = 0; i < processes.Length; i++)
            {
                if (completed[i] || processes[i] == null) continue;
                if (!firstRemaining) comparison.Append(", ");
                comparison.Append(processNames[i]).Append("=").Append(priorities[i]);
                firstRemaining = false;
            }
            comparison.Append("\n").Append(processNames[bestIndex]).Append(" wins: priority ")
                .Append(priorities[bestIndex]).Append(" is smallest.");
            UpdateExplanation(comparison.ToString());
            if (SchedulingTableUI.Instance != null)
            {
                SchedulingTableUI.Instance.HighlightProcess(processNames[bestIndex]);
                SchedulingTableUI.Instance.UpdatePriorityProgress(processNames[bestIndex], currentTime, currentTime + burstTimes[bestIndex], "Selected");
            }
            Debug.Log(processNames[bestIndex]
                + " is running on the CPU. Priority: "
                + priorities[bestIndex]);

            start = currentProcess.transform.localPosition;
            end = cpu.localPosition;

            duration = burstTimes[bestIndex] * secondsPerBurstUnit;
            lastLoggedPosition = currentProcess.transform.position;
            if (SchedulingTableUI.Instance != null)
                SchedulingTableUI.Instance.UpdatePriorityProgress(processNames[bestIndex], currentTime, currentTime + burstTimes[bestIndex], "Running");
            UpdateExplanation(processNames[bestIndex] + " is running\nExecution: 0 / " + burstTimes[bestIndex]
                + " time units\nTimeline: " + currentTime + " - " + (currentTime + burstTimes[bestIndex]));
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[PriorityDiag] Exception while preparing selected process index=" + bestIndex + ".", this);
                Debug.LogException(exception, this);
                throw;
            }

            while (elapsed < duration)
            {
                try
                {
                if (currentProcess == null)
                    Debug.LogError("[PriorityDiag] Process reference is destroyed during movement: " + processNames[bestIndex], this);
                elapsed += Time.deltaTime;

                currentProcess.transform.localPosition =
                    Vector3.Lerp(start, end,
                        Mathf.Clamp01(elapsed / duration));

                if (!loggedLabelMidpoint && elapsed >= duration * 0.5f)
                {
                    LogProcessLabelSpacing("mid-move " + processNames[bestIndex]);
                    loggedLabelMidpoint = true;
                }

                int elapsedUnits = Mathf.Min(burstTimes[bestIndex], Mathf.FloorToInt(elapsed / secondsPerBurstUnit));
                UpdateExplanation(processNames[bestIndex] + " is running\nExecution: " + elapsedUnits + " / " + burstTimes[bestIndex]
                    + " time units\nTimeline: " + currentTime + " - " + (currentTime + burstTimes[bestIndex]));

                Vector3 currentWorldPosition = currentProcess.transform.position;
                if (!loggedPositionChange && (currentWorldPosition - lastLoggedPosition).sqrMagnitude > 0.000001f)
                {
                    loggedPositionChange = true;
                    Debug.Log("[PriorityDiag] Movement confirmed for " + processNames[bestIndex]
                        + ": world position changed from " + lastLoggedPosition
                        + " to " + currentWorldPosition, this);
                }
                if (elapsed - lastDiagnosticTime >= 1f || elapsed >= duration)
                {
                    LogProcessState("moving elapsed=" + elapsed.ToString("F2")
                        + ", rendererEnabled=" + (currentProcess.GetComponent<Renderer>() != null
                            && currentProcess.GetComponent<Renderer>().enabled), currentProcess, Camera.main);
                    lastDiagnosticTime = elapsed;
                    lastLoggedPosition = currentWorldPosition;
                }
                }
                catch (System.Exception exception)
                {
                    Debug.LogError("[PriorityDiag] Exception during movement for " + processNames[bestIndex] + ".", this);
                    Debug.LogException(exception, this);
                    throw;
                }

                yield return null;
            }

            try
            {
                currentProcess.transform.localPosition = end;
                LogProcessLabelSpacing("at CPU " + processNames[bestIndex]);

                Debug.Log(processNames[bestIndex] + " finished.");
                UpdateExplanation(processNames[bestIndex] + " has finished execution. The CPU is available for the next process.");
                currentProcess.transform.localPosition = new Vector3(GetProcessQueueX(bestIndex), -0.12f, 0.4f);
                currentProcess.GetComponent<Renderer>().material.color = new Color32(94, 178, 130, 255);
                if (processLabel != null)
                {
                    processLabel.transform.localPosition = new Vector3(0f, ProcessLabelRowHeight, 0f);
                    LogTextLayout(processNames[bestIndex] + " completed process information", processLabel);
                }
                if (completionStatusLabels != null && completionStatusLabels[bestIndex] != null)
                {
                    completionStatusLabels[bestIndex].SetActive(true);
                    TextMesh completionText = completionStatusLabels[bestIndex].GetComponent<TextMesh>();
                    if (completionText != null)
                        LogTextLayout(processNames[bestIndex] + " visible completion status", completionText);
                }
                LogProcessLabelSpacing("completed " + processNames[bestIndex]);
                LogProcessState("completed and retained", currentProcess, Camera.main);
                if (SchedulingTableUI.Instance != null)
                    SchedulingTableUI.Instance.UpdatePriorityProgress(processNames[bestIndex], currentTime, currentTime + burstTimes[bestIndex], "Completed");
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[PriorityDiag] Exception while completing process " + processNames[bestIndex] + ".", this);
                Debug.LogException(exception, this);
                throw;
            }

            yield return new WaitForSeconds(0.5f);

            if (SchedulingTableUI.Instance != null)
                SchedulingTableUI.Instance.CompleteProcess(processNames[bestIndex]);
            processes[bestIndex] = null;
            completed[bestIndex] = true;
            currentTime += burstTimes[bestIndex];

            yield return new WaitForSeconds(0.5f);
        }

        Debug.Log("Priority Scheduling completed!");
        UpdateExplanation("All processes have completed execution. Total timeline: 0 - " + currentTime + " time units.");
    }
}
