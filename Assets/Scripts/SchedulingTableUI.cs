
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SchedulingTableUI : MonoBehaviour
{
    public static SchedulingTableUI Instance;

    public GameObject tablePanel;
    public Transform columnHeaders;
    public Transform tableContent;

    private Dictionary<string, GameObject> processRows =
        new Dictionary<string, GameObject>();

    private bool priorityTable;

    private Color normalColor =
        new Color(0.15f, 0.18f, 0.23f, 0.95f);

    private Color highlightColor =
        new Color(0.1f, 0.45f, 0.25f, 1f);

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        tablePanel.SetActive(false);
    }

    void ConfigureLayout()
    {
        // Configure column headings
        HorizontalLayoutGroup headerLayout =
            columnHeaders.GetComponent<HorizontalLayoutGroup>();

        if (headerLayout == null)
            headerLayout = columnHeaders.gameObject
                .AddComponent<HorizontalLayoutGroup>();

        headerLayout.spacing = 5;
        headerLayout.childAlignment = TextAnchor.MiddleCenter;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = true;
        headerLayout.childForceExpandHeight = false;

        LayoutElement headerElement =
            columnHeaders.GetComponent<LayoutElement>();

        if (headerElement == null)
            headerElement = columnHeaders.gameObject
                .AddComponent<LayoutElement>();

        headerElement.preferredHeight = 55;
        headerElement.flexibleHeight = 0;

        // Configure process rows container
        VerticalLayoutGroup contentLayout =
            tableContent.GetComponent<VerticalLayoutGroup>();

        if (contentLayout == null)
            contentLayout = tableContent.gameObject
                .AddComponent<VerticalLayoutGroup>();

        contentLayout.spacing = 5;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
    }

    public void InitializeTable(string algorithm)
    {
        ConfigureLayout();

        tablePanel.SetActive(true);

        ClearChildren(columnHeaders);
        ClearChildren(tableContent);

        processRows.Clear();

        string[] headers;
        string[,] data;

        if (algorithm == "Priority")
        {
            priorityTable = true;
            headers = new string[]
            {
                "Process", "Burst", "Priority", "Start", "Finish", "Status"
            };

            data = new string[,]
            {
                { "P1", "4", "3", "—", "—", "Waiting" },
                { "P2", "3", "1", "—", "—", "Waiting" },
                { "P3", "2", "2", "—", "—", "Waiting" },
                { "P4", "5", "4", "—", "—", "Waiting" },
                { "P5", "1", "2", "—", "—", "Waiting" }
            };
        }
        else if (algorithm == "RoundRobin")
        {
            priorityTable = false;
            headers = new string[]
            {
                "Process", "Remaining Time", "Quantum"
            };

            data = new string[,]
            {
                { "P1", "4", "2" },
                { "P2", "3", "2" },
                { "P3", "2", "2" },
                { "P4", "5", "2" },
                { "P5", "1", "2" }
            };
        }
        
        else if (algorithm == "SRTF")
        {
            priorityTable = false;
            headers = new string[]
            {
                "Process", "Remaining", "Arrival", "Burst"
            };

            data = new string[,]
            {
                { "P1", "7", "0", "7" },
                { "P2", "4", "2", "4" },
                { "P3", "1", "4", "1" },
                { "P4", "4", "5", "4" },
                { "P5", "2", "6", "2" }
            };
        }

        else
        {
            priorityTable = false;
            headers = new string[]
            {
                "Process", "Burst Time", "Waiting Time", "Turnaround"
            };

            data = new string[,]
            {
                { "P1", "4", "0", "4" },
                { "P2", "3", "4", "7" },
                { "P3", "2", "7", "9" },
                { "P4", "5", "9", "14" },
                { "P5", "1", "14", "15" }
            };
        }

        // Create headings
        for (int i = 0; i < headers.Length; i++)
        {
            CreateCell(columnHeaders, headers[i], true);
        }

        // Create all five process rows
        for (int i = 0; i < data.GetLength(0); i++)
        {
            string processName = data[i, 0];

            GameObject row = new GameObject(
                processName,
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement)
            );

            row.transform.SetParent(tableContent, false);

            Image background = row.GetComponent<Image>();
            background.color = normalColor;

            HorizontalLayoutGroup rowLayout =
                row.GetComponent<HorizontalLayoutGroup>();

            rowLayout.spacing = 5;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = false;

            LayoutElement rowElement =
                row.GetComponent<LayoutElement>();

            rowElement.minHeight = 65;
            rowElement.preferredHeight = 65;
            rowElement.flexibleHeight = 0;

            // Create cells in this row
            for (int j = 0; j < headers.Length; j++)
            {
                string cellValue = j < data.GetLength(1)
                    ? data[i, j]
                    : "—";

                if (j >= data.GetLength(1) && j == data.GetLength(1))
                {
                    Debug.LogWarning(
                        "Table row " + processName + " has fewer values than headers. "
                        + "Missing cells will be shown as em dashes."
                    );
                }

                CreateCell(row.transform, cellValue, false);
            }

            processRows.Add(processName, row);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            tablePanel.GetComponent<RectTransform>()
        );
    }

    void CreateCell(Transform parent, string value, bool isHeader)
    {
        GameObject cell = new GameObject(
            "Cell",
            typeof(RectTransform),
            typeof(TextMeshProUGUI),
            typeof(LayoutElement)
        );

        cell.transform.SetParent(parent, false);

        TextMeshProUGUI text =
            cell.GetComponent<TextMeshProUGUI>();

        text.text = value;
        text.fontSize = isHeader ? 22 : 24;
        text.fontStyle = isHeader
            ? FontStyles.Bold
            : FontStyles.Normal;

        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;

        LayoutElement element =
            cell.GetComponent<LayoutElement>();

        element.flexibleWidth = 1;
        element.minWidth = 0;
        element.preferredHeight = isHeader ? 55 : 65;
    }

    public void HighlightProcess(string processName)
    {
        foreach (var item in processRows)
        {
            Image background = item.Value.GetComponent<Image>();

            background.color = item.Key == processName
                ? highlightColor
                : normalColor;
        }
    }

    public void CompleteProcess(string processName)
    {
        if (priorityTable) return;
        if (processRows.ContainsKey(processName))
        {
            Destroy(processRows[processName]);
            processRows.Remove(processName);
        }
    }

    public void UpdatePriorityProgress(string processName, int start, int finish, string status)
    {
        if (!priorityTable || !processRows.ContainsKey(processName)) return;

        Transform row = processRows[processName].transform;
        if (row.childCount < 6)
        {
            Debug.LogError(
                "Priority row " + processName + " has " + row.childCount
                + " cells; expected six before updating progress."
            );
            return;
        }

        TextMeshProUGUI startCell = row.GetChild(3).GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI finishCell = row.GetChild(4).GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI statusCell = row.GetChild(5).GetComponent<TextMeshProUGUI>();
        if (startCell == null || finishCell == null || statusCell == null)
        {
            Debug.LogError("Priority row " + processName + " is missing a progress text cell.");
            return;
        }

        startCell.text = start.ToString();
        finishCell.text = finish.ToString();
        statusCell.text = status;
    }

    public void UpdateRemainingTime(string processName, int remaining)
    {
        if (processRows.ContainsKey(processName))
        {
            Transform row = processRows[processName].transform;

            TextMeshProUGUI text =
                row.GetChild(1).GetComponent<TextMeshProUGUI>();

            text.text = remaining.ToString();
        }
    }

    public void HideTable()
    {
        tablePanel.SetActive(false);
    }

    public void ShowTable()
    {
        tablePanel.SetActive(true);
    }

    void ClearChildren(Transform parent)
    {
        foreach (Transform child in parent)
        {
            Destroy(child.gameObject);
        }
    }
}
