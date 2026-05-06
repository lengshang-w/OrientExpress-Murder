using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EvidencePanelUI : MonoBehaviour
{
    private static EvidencePanelUI persistentInstance;
    private const string NOTEBOOK_PREFAB_PATH = "UI/DetectiveNotebookRoot";

    public enum EvidenceTab
    {
        Physical,
        Testimony,
        Doubt,
        Inference
    }

    [Header("Toggle")]
    public Button evidenceToggleButton;

    [Header("Tabs")]
    public Button physicalTabButton;
    public Button testimonyTabButton;
    public Button doubtTabButton;
    public Button inferenceTabButton;

    [Header("Panel")]
    public GameObject evidenceSlotPrefab;
    public Transform evidenceContainer;
    public GameObject evidencePanel;
    public TMP_Text clueDetailText;
    public Image clueDetailIcon;

    [Header("Category")]
    [SerializeField] private EvidenceTab currentTab = EvidenceTab.Physical;

    private DetectiveNotebookManager notebookManager;

    public static bool IsNotebookOpen
    {
        get
        {
            return persistentInstance != null
                && persistentInstance.evidencePanel != null
                && persistentInstance.evidencePanel.activeSelf;
        }
    }

    public static bool IsPointerOverNotebookArea()
    {
        if (persistentInstance == null)
        {
            return false;
        }

        return IsPointerInside(persistentInstance.evidenceToggleButton)
            || IsPointerInside(persistentInstance.evidencePanel);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        EnsureRuntimeInstance();
    }

    public static EvidencePanelUI EnsureRuntimeInstance()
    {
        if (persistentInstance != null)
        {
            return persistentInstance;
        }

        EvidencePanelUI existingOfficial = FindExistingOfficialInstance();
        if (existingOfficial != null)
        {
            return existingOfficial;
        }

        EvidencePanelUI prefabInstance = InstantiateNotebookPrefab();
        if (prefabInstance != null)
        {
            return prefabInstance;
        }

        EvidencePanelUI existing = FindObjectOfType<EvidencePanelUI>(true);
        if (existing != null)
        {
            return existing;
        }

        GameObject root = new GameObject("DetectiveNotebookRoot", typeof(RectTransform));
        return root.AddComponent<EvidencePanelUI>();
    }

    private void Awake()
    {
        if (persistentInstance != null && persistentInstance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (!IsOfficialNotebookRoot(this))
        {
            EvidencePanelUI existingOfficial = FindExistingOfficialInstance();
            if (existingOfficial != null && existingOfficial != this)
            {
                Destroy(gameObject);
                return;
            }

            EvidencePanelUI prefabInstance = InstantiateNotebookPrefab();
            if (prefabInstance != null && prefabInstance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        persistentInstance = this;
        ConfigurePersistentOverlay();
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        EnsureEventSystem();
        BuildRuntimeUIIfNeeded();
        NormalizePanelLayout();
        notebookManager = DetectiveNotebookManager.EnsureInstance();
        if (notebookManager != null)
        {
            notebookManager.OnNotebookUpdated += HandleNotebookUpdated;
        }

        BindButtons();

        if (evidencePanel != null)
        {
            evidencePanel.SetActive(false);
        }

        HideClueDetail();
        RefreshNotebookVisibility();
    }

    private void OnDestroy()
    {
        if (persistentInstance == this)
        {
            persistentInstance = null;
        }

        if (notebookManager != null)
        {
            notebookManager.OnNotebookUpdated -= HandleNotebookUpdated;
        }
    }

    private void ConfigurePersistentOverlay()
    {
        transform.SetParent(null, true);

        RectTransform rect = GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = gameObject.AddComponent<Canvas>();
        }
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = gameObject.AddComponent<CanvasScaler>();
        }
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        if (GetComponent<GraphicRaycaster>() == null)
        {
            gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    private static EvidencePanelUI FindExistingOfficialInstance()
    {
        EvidencePanelUI[] instances = FindObjectsOfType<EvidencePanelUI>(true);
        foreach (EvidencePanelUI instance in instances)
        {
            if (IsOfficialNotebookRoot(instance))
            {
                return instance;
            }
        }

        return null;
    }

    private static EvidencePanelUI InstantiateNotebookPrefab()
    {
        GameObject prefab = Resources.Load<GameObject>(NOTEBOOK_PREFAB_PATH);
        if (prefab == null)
        {
            return null;
        }

        GameObject instance = Instantiate(prefab);
        instance.name = "DetectiveNotebookRoot";

        EvidencePanelUI panel = instance.GetComponent<EvidencePanelUI>();
        if (panel == null)
        {
            Debug.LogWarning($"EvidencePanelUI: Resources/{NOTEBOOK_PREFAB_PATH}.prefab 缺少 EvidencePanelUI，将自动补挂脚本。");
            panel = instance.AddComponent<EvidencePanelUI>();
        }

        return panel;
    }

    private static bool IsOfficialNotebookRoot(EvidencePanelUI panel)
    {
        return panel != null && panel.gameObject.name.StartsWith("DetectiveNotebookRoot");
    }

    public void ToggleEvidencePanel()
    {
        if (evidencePanel == null)
        {
            return;
        }

        if (!HasNotebookContent())
        {
            evidencePanel.SetActive(false);
            HideClueDetail();
            return;
        }

        evidencePanel.SetActive(!evidencePanel.activeSelf);
        if (evidencePanel.activeSelf)
        {
            EnsureCurrentTabAvailable();
            RefreshEvidenceList();
        }
        HideClueDetail();
    }

    public void RefreshEvidenceList()
    {
        if (notebookManager == null)
        {
            notebookManager = DetectiveNotebookManager.EnsureInstance();
        }

        if (notebookManager == null || evidenceContainer == null)
        {
            return;
        }

        RefreshNotebookVisibility();
        if (!HasNotebookContent())
        {
            return;
        }

        EnsureCurrentTabAvailable();
        foreach (Transform child in evidenceContainer)
        {
            Destroy(child.gameObject);
        }

        EvidenceTab tab = NormalizeTab(currentTab);
        List<string> itemIds = GetItemIdsForTab(tab);
        foreach (string itemId in itemIds)
        {
            GameObject slot = evidenceSlotPrefab != null
                ? Instantiate(evidenceSlotPrefab, evidenceContainer)
                : CreateRuntimeSlot(itemId, tab);
            EvidenceSlotUI slotUI = slot.GetComponent<EvidenceSlotUI>();
            if (slotUI != null)
            {
                slotUI.Init(itemId, tab, this);
                continue;
            }

            TMP_Text tmpText = slot.GetComponentInChildren<TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = GetNotebookDisplayName(itemId, tab);
            }
        }
    }

    public void ShowPhysicalTab()
    {
        SetTab(EvidenceTab.Physical);
    }

    public void ShowTestimonyTab()
    {
        SetTab(EvidenceTab.Testimony);
    }

    public void ShowDoubtTab()
    {
        SetTab(EvidenceTab.Doubt);
    }

    public void ShowInferenceTab()
    {
        SetTab(EvidenceTab.Doubt);
    }

    public void ShowClueDetail(string clueId)
    {
        ShowNotebookDetail(clueId, NormalizeTab(currentTab));
    }

    public void ShowNotebookDetail(string itemId, EvidenceTab tab)
    {
        if (notebookManager == null)
        {
            notebookManager = DetectiveNotebookManager.EnsureInstance();
        }

        if (notebookManager == null)
        {
            return;
        }

        EvidenceTab normalizedTab = NormalizeTab(tab);
        if (normalizedTab == EvidenceTab.Physical)
        {
            ShowEvidenceDetail(itemId);
        }
        else if (normalizedTab == EvidenceTab.Testimony)
        {
            ShowTestimonyDetail(itemId);
        }
        else
        {
            ShowDoubtDetail(itemId);
        }
    }

    private void SetTab(EvidenceTab tab)
    {
        EvidenceTab normalizedTab = NormalizeTab(tab);
        if (!IsTabAvailable(normalizedTab))
        {
            return;
        }

        currentTab = normalizedTab;
        RefreshEvidenceList();
        HideClueDetail();
    }

    private List<string> GetItemIdsForTab(EvidenceTab tab)
    {
        if (tab == EvidenceTab.Physical)
        {
            return notebookManager.GetUnlockedEvidenceIds();
        }

        if (tab == EvidenceTab.Testimony)
        {
            return notebookManager.GetUnlockedTestimonyIds();
        }

        return notebookManager.GetUnlockedDoubtIds();
    }

    private string GetNotebookDisplayName(string itemId, EvidenceTab tab)
    {
        if (tab == EvidenceTab.Physical)
        {
            PhysicalEvidenceDefinition item = notebookManager.GetCurrentEvidence(itemId);
            return item != null && !string.IsNullOrEmpty(item.name) ? item.name : itemId;
        }

        if (tab == EvidenceTab.Testimony)
        {
            TestimonyDefinition item = notebookManager.GetCurrentTestimony(itemId);
            return item != null && !string.IsNullOrEmpty(item.name) ? item.name : itemId;
        }

        DoubtDefinition doubt = notebookManager.GetCurrentDoubt(itemId);
        return doubt != null && !string.IsNullOrEmpty(doubt.name) ? doubt.name : itemId;
    }

    private void ShowEvidenceDetail(string itemId)
    {
        PhysicalEvidenceDefinition item = notebookManager.GetCurrentEvidence(itemId);
        if (clueDetailText != null)
        {
            clueDetailText.gameObject.SetActive(true);
            clueDetailText.text = item == null
                ? itemId
                : $"物证：{item.name}\n\n描述：{item.description}\n\n发现地点：{item.foundLocation}";
        }

        SetDetailIcon(item != null ? item.icon : string.Empty);
    }

    private void ShowTestimonyDetail(string itemId)
    {
        TestimonyDefinition item = notebookManager.GetCurrentTestimony(itemId);
        if (clueDetailText != null)
        {
            clueDetailText.gameObject.SetActive(true);
            if (item == null)
            {
                clueDetailText.text = itemId;
            }
            else
            {
                clueDetailText.text =
                    $"证词：{item.name}\n\n摘要：{item.summary}\n\n说话人：{item.speakerName}\n来源：{item.source}\n原话：{item.originalText}";
            }
        }

        SetDetailIcon(string.Empty);
    }

    private void ShowDoubtDetail(string itemId)
    {
        DoubtDefinition item = notebookManager.GetCurrentDoubt(itemId);
        if (clueDetailText != null)
        {
            clueDetailText.gameObject.SetActive(true);
            if (item == null)
            {
                clueDetailText.text = itemId;
            }
            else
            {
                string status = item.resolved ? "已解决" : "未解决";
                string conclusion = string.IsNullOrEmpty(item.finalConclusion) ? "" : $"\n结论：{item.finalConclusion}";
                clueDetailText.text = $"疑点：{item.name}\n状态：{status}\n\n描述：{item.description}\n问题：{item.question}{conclusion}";
            }
        }

        SetDetailIcon(string.Empty);
    }

    private void SetDetailIcon(string iconId)
    {
        if (clueDetailIcon == null)
        {
            return;
        }

        Sprite icon = string.IsNullOrEmpty(iconId) ? null : Resources.Load<Sprite>($"Clues/Icons/{iconId}");
        clueDetailIcon.sprite = icon;
        clueDetailIcon.enabled = icon != null;
        clueDetailIcon.gameObject.SetActive(icon != null);
    }

    private void HideClueDetail()
    {
        if (clueDetailText != null)
        {
            clueDetailText.text = "";
            clueDetailText.gameObject.SetActive(false);
        }

        if (clueDetailIcon != null)
        {
            clueDetailIcon.sprite = null;
            clueDetailIcon.enabled = false;
            clueDetailIcon.gameObject.SetActive(false);
        }
    }

    private EvidenceTab NormalizeTab(EvidenceTab tab)
    {
        return tab == EvidenceTab.Inference ? EvidenceTab.Doubt : tab;
    }

    private void HandleNotebookUpdated()
    {
        RefreshNotebookVisibility();
        if (evidencePanel != null && evidencePanel.activeSelf)
        {
            RefreshEvidenceList();
        }
    }

    private void BindButtons()
    {
        if (evidenceToggleButton != null)
        {
            evidenceToggleButton.onClick.RemoveListener(ToggleEvidencePanel);
            evidenceToggleButton.onClick.AddListener(ToggleEvidencePanel);
        }

        BindTabButton(physicalTabButton, ShowPhysicalTab);
        BindTabButton(testimonyTabButton, ShowTestimonyTab);
        BindTabButton(doubtTabButton, ShowDoubtTab);
        BindTabButton(inferenceTabButton, ShowInferenceTab);
    }

    private static void BindTabButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
        {
            return;
        }

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    private void RefreshNotebookVisibility()
    {
        if (notebookManager == null)
        {
            notebookManager = DetectiveNotebookManager.EnsureInstance();
        }

        bool hasContent = HasNotebookContent();
        SetButtonVisible(evidenceToggleButton, hasContent);

        if (!hasContent)
        {
            if (evidencePanel != null)
            {
                evidencePanel.SetActive(false);
            }
            HideClueDetail();
        }

        SetTabVisible(physicalTabButton, notebookManager != null && notebookManager.HasUnlockedEvidence());
        SetTabVisible(testimonyTabButton, notebookManager != null && notebookManager.HasUnlockedTestimony());
        SetTabVisible(doubtTabButton, notebookManager != null && notebookManager.HasUnlockedDoubt());
        SetTabVisible(inferenceTabButton, notebookManager != null && notebookManager.HasUnlockedDoubt());
        EnsureCurrentTabAvailable();
    }

    private bool HasNotebookContent()
    {
        if (notebookManager == null)
        {
            notebookManager = DetectiveNotebookManager.EnsureInstance();
        }

        return notebookManager != null && notebookManager.HasAnyUnlockedItem();
    }

    private bool IsTabAvailable(EvidenceTab tab)
    {
        if (notebookManager == null)
        {
            notebookManager = DetectiveNotebookManager.EnsureInstance();
        }

        if (notebookManager == null)
        {
            return false;
        }

        EvidenceTab normalizedTab = NormalizeTab(tab);
        if (normalizedTab == EvidenceTab.Physical)
        {
            return notebookManager.HasUnlockedEvidence();
        }

        if (normalizedTab == EvidenceTab.Testimony)
        {
            return notebookManager.HasUnlockedTestimony();
        }

        return notebookManager.HasUnlockedDoubt();
    }

    private void EnsureCurrentTabAvailable()
    {
        EvidenceTab normalizedTab = NormalizeTab(currentTab);
        if (IsTabAvailable(normalizedTab))
        {
            currentTab = normalizedTab;
            return;
        }

        if (IsTabAvailable(EvidenceTab.Doubt))
        {
            currentTab = EvidenceTab.Doubt;
            return;
        }

        if (IsTabAvailable(EvidenceTab.Testimony))
        {
            currentTab = EvidenceTab.Testimony;
            return;
        }

        currentTab = EvidenceTab.Physical;
    }

    private static void SetButtonVisible(Button button, bool visible)
    {
        if (button == null)
        {
            return;
        }

        button.gameObject.SetActive(visible);
        button.interactable = visible;
    }

    private static void SetTabVisible(Button button, bool visible)
    {
        if (button == null)
        {
            return;
        }

        button.gameObject.SetActive(visible);
        button.interactable = visible;
    }

    private static bool IsPointerInside(Button button)
    {
        return button != null && IsPointerInside(button.gameObject);
    }

    private static bool IsPointerInside(GameObject target)
    {
        if (target == null || !target.activeInHierarchy)
        {
            return false;
        }

        RectTransform rect = target.GetComponent<RectTransform>();
        return rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, null);
    }

    private GameObject CreateRuntimeSlot(string itemId, EvidenceTab tab)
    {
        GameObject slot = new GameObject($"NotebookSlot_{itemId}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        slot.transform.SetParent(evidenceContainer, false);

        RectTransform rect = slot.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0f, 96f);

        Image background = slot.GetComponent<Image>();
        background.color = new Color(0.13f, 0.12f, 0.1f, 0.92f);

        LayoutElement layout = slot.AddComponent<LayoutElement>();
        layout.minHeight = 96f;
        layout.preferredHeight = 96f;

        GameObject textObject = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(slot.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 4f);
        textRect.offsetMax = new Vector2(-12f, -4f);

        TMP_Text title = textObject.GetComponent<TMP_Text>();
        title.text = GetNotebookDisplayName(itemId, tab);
        title.fontSize = 20f;
        title.color = new Color(0.92f, 0.88f, 0.78f, 1f);
        title.alignment = TextAlignmentOptions.TopLeft;
        title.enableWordWrapping = true;
        title.overflowMode = TextOverflowModes.Ellipsis;

        EvidenceSlotUI slotUI = slot.AddComponent<EvidenceSlotUI>();
        return slot;
    }

    private void BuildRuntimeUIIfNeeded()
    {
        if (evidenceToggleButton != null && evidencePanel != null && evidenceContainer != null && clueDetailText != null)
        {
            AutoFindTabButtonsIfNeeded();
            return;
        }

        RectTransform root = GetComponent<RectTransform>();
        if (root == null)
        {
            root = gameObject.AddComponent<RectTransform>();
        }

        if (evidenceToggleButton == null)
        {
            evidenceToggleButton = CreateRuntimeButton("Btn_DetectiveNotebook", "笔记", transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-96f, -38f), new Vector2(112f, 42f));
        }

        if (evidencePanel == null)
        {
            GameObject panel = new GameObject("DetectiveNotebookPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(transform, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.62f, 0.08f);
            panelRect.anchorMax = new Vector2(0.98f, 0.92f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            Image panelImage = panel.GetComponent<Image>();
            panelImage.color = new Color(0.08f, 0.075f, 0.065f, 0.96f);
            evidencePanel = panel;
        }

        if (physicalTabButton == null)
        {
            physicalTabButton = CreateRuntimeButton("Btn_Physical", "物证", evidencePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -28f), new Vector2(96f, 36f));
        }

        if (testimonyTabButton == null)
        {
            testimonyTabButton = CreateRuntimeButton("Btn_Testimony", "证词", evidencePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(162f, -28f), new Vector2(96f, 36f));
        }

        if (doubtTabButton == null && inferenceTabButton == null)
        {
            doubtTabButton = CreateRuntimeButton("Btn_Doubt", "疑点", evidencePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(266f, -28f), new Vector2(96f, 36f));
        }

        if (evidenceContainer == null)
        {
            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
            content.transform.SetParent(evidencePanel.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0.36f);
            contentRect.anchorMax = new Vector2(1f, 0.86f);
            contentRect.offsetMin = new Vector2(18f, 0f);
            contentRect.offsetMax = new Vector2(-18f, -54f);

            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            evidenceContainer = content.transform;
        }

        if (clueDetailText == null)
        {
            GameObject detail = new GameObject("DetailText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            detail.transform.SetParent(evidencePanel.transform, false);
            RectTransform detailRect = detail.GetComponent<RectTransform>();
            detailRect.anchorMin = new Vector2(0f, 0f);
            detailRect.anchorMax = new Vector2(1f, 0.33f);
            detailRect.offsetMin = new Vector2(18f, 16f);
            detailRect.offsetMax = new Vector2(-18f, -8f);

            clueDetailText = detail.GetComponent<TMP_Text>();
            clueDetailText.fontSize = 21f;
            clueDetailText.color = new Color(0.92f, 0.88f, 0.78f, 1f);
            clueDetailText.alignment = TextAlignmentOptions.TopLeft;
            clueDetailText.enableWordWrapping = true;
        }

        AutoFindTabButtonsIfNeeded();
    }

    private void NormalizePanelLayout()
    {
        if (evidencePanel == null)
        {
            return;
        }

        if (clueDetailText != null)
        {
            RectTransform detailRect = clueDetailText.rectTransform;
            detailRect.SetParent(evidencePanel.transform, false);
            detailRect.anchorMin = new Vector2(0.04f, 0.04f);
            detailRect.anchorMax = new Vector2(0.96f, 0.30f);
            detailRect.offsetMin = Vector2.zero;
            detailRect.offsetMax = Vector2.zero;
            clueDetailText.alignment = TextAlignmentOptions.TopLeft;
            clueDetailText.enableWordWrapping = true;
            clueDetailText.overflowMode = TextOverflowModes.Ellipsis;
            clueDetailText.fontSize = Mathf.Min(clueDetailText.fontSize <= 0f ? 20f : clueDetailText.fontSize, 21f);
        }

        if (clueDetailIcon != null)
        {
            RectTransform iconRect = clueDetailIcon.rectTransform;
            iconRect.SetParent(evidencePanel.transform, false);
            iconRect.anchorMin = new Vector2(0.04f, 0.04f);
            iconRect.anchorMax = new Vector2(0.22f, 0.30f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
        }
    }

    private static void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(eventSystemObject);
    }

    private void AutoFindTabButtonsIfNeeded()
    {
        if (physicalTabButton == null)
        {
            physicalTabButton = FindChildButton("Btn_Physical");
        }

        if (testimonyTabButton == null)
        {
            testimonyTabButton = FindChildButton("Btn_Testimony");
        }

        if (doubtTabButton == null)
        {
            doubtTabButton = FindChildButton("Btn_Doubt");
        }

        if (inferenceTabButton == null)
        {
            inferenceTabButton = FindChildButton("Btn_Inference");
        }
    }

    private Button FindChildButton(string childName)
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child != null && child.name == childName)
            {
                return child.GetComponent<Button>();
            }
        }

        return null;
    }

    private Button CreateRuntimeButton(string objectName, string label, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.17f, 0.15f, 0.11f, 0.94f);

        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(buttonObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = label;
        text.fontSize = 22f;
        text.color = new Color(0.95f, 0.9f, 0.78f, 1f);
        text.alignment = TextAlignmentOptions.Center;

        return buttonObject.GetComponent<Button>();
    }
}
