using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EvidencePanelUI : MonoBehaviour
{
    public enum EvidenceTab
    {
        Physical,
        Testimony,
        Doubt,
        Inference
    }

    [Header("Toggle")]
    public Button evidenceToggleButton;

    [Header("Panel")]
    public GameObject evidenceSlotPrefab;
    public Transform evidenceContainer;
    public GameObject evidencePanel;
    public TMP_Text clueDetailText;
    public Image clueDetailIcon;

    [Header("Category")]
    [SerializeField] private EvidenceTab currentTab = EvidenceTab.Physical;

    private DetectiveNotebookManager notebookManager;

    private void Start()
    {
        notebookManager = DetectiveNotebookManager.EnsureInstance();
        if (notebookManager != null)
        {
            notebookManager.OnNotebookUpdated += RefreshEvidenceList;
        }

        if (evidenceToggleButton != null)
        {
            evidenceToggleButton.onClick.RemoveListener(ToggleEvidencePanel);
            evidenceToggleButton.onClick.AddListener(ToggleEvidencePanel);
        }

        if (evidencePanel != null)
        {
            evidencePanel.SetActive(false);
        }

        HideClueDetail();
    }

    private void OnDestroy()
    {
        if (notebookManager != null)
        {
            notebookManager.OnNotebookUpdated -= RefreshEvidenceList;
        }
    }

    public void ToggleEvidencePanel()
    {
        if (evidencePanel == null)
        {
            return;
        }

        evidencePanel.SetActive(!evidencePanel.activeSelf);
        if (evidencePanel.activeSelf)
        {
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

        if (notebookManager == null || evidenceContainer == null || evidenceSlotPrefab == null)
        {
            return;
        }

        foreach (Transform child in evidenceContainer)
        {
            Destroy(child.gameObject);
        }

        EvidenceTab tab = NormalizeTab(currentTab);
        List<string> itemIds = GetItemIdsForTab(tab);
        foreach (string itemId in itemIds)
        {
            GameObject slot = Instantiate(evidenceSlotPrefab, evidenceContainer);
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
        currentTab = tab;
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
                : $"{item.name}\n{item.description}\n发现地点：{item.foundLocation}";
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
                    $"{item.name}\n说话人：{item.speakerName}\n{item.summary}\n原话：{item.originalText}\n来源：{item.source}";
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
                clueDetailText.text = $"{item.name}\n状态：{status}\n问题：{item.question}\n{item.description}{conclusion}";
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
}
