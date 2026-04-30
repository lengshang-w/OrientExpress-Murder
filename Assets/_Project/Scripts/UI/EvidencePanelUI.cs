using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvidencePanelUI : MonoBehaviour
{
    public enum EvidenceTab
    {
        Physical,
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

    void Start()
    {
        if (EvidenceManager.Instance != null)
        {
            EvidenceManager.Instance.OnEvidenceUpdated += RefreshEvidenceList;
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

        if (clueDetailText != null)
        {
            clueDetailText.text = "";
            clueDetailText.gameObject.SetActive(false);
        }
        if (clueDetailIcon != null)
        {
            clueDetailIcon.enabled = false;
            clueDetailIcon.gameObject.SetActive(false);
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
            HideClueDetail();
        }
        else
        {
            HideClueDetail();
        }
    }

    public void RefreshEvidenceList()
    {
        if (EvidenceManager.Instance == null)
        {
            return;
        }

        // 清空旧内容
        foreach (Transform child in evidenceContainer)
            Destroy(child.gameObject);

        List<string> clueIds = currentTab == EvidenceTab.Physical
            ? EvidenceManager.Instance.GetCluesByType(ClueTypes.PHYSICAL)
            : EvidenceManager.Instance.GetCluesByType(ClueTypes.INFERENCE);

        foreach (string clueId in clueIds)
        {
            GameObject slot = Instantiate(evidenceSlotPrefab, evidenceContainer);

            EvidenceSlotUI slotUI = slot.GetComponent<EvidenceSlotUI>();
            if (slotUI != null)
            {
                slotUI.Init(clueId, this);
                continue;
            }

            TMP_Text tmpText = slot.GetComponentInChildren<TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = GetClueDisplayName(clueId);
            }
        }
    }

    public void ShowPhysicalTab()
    {
        currentTab = EvidenceTab.Physical;
        RefreshEvidenceList();
        HideClueDetail();
    }

    public void ShowInferenceTab()
    {
        currentTab = EvidenceTab.Inference;
        RefreshEvidenceList();
        HideClueDetail();
    }

    public void ShowClueDetail(string clueId)
    {
        if (EvidenceManager.Instance == null)
        {
            return;
        }

        ClueDefinition clue = EvidenceManager.Instance.GetClueDefinition(clueId);
        if (clueDetailText != null)
        {
            clueDetailText.gameObject.SetActive(true);
            if (clue == null)
            {
                clueDetailText.text = clueId;
            }
            else
            {
                clueDetailText.text = $"{clue.name}\n{clue.description}\n发现地点：{clue.foundLocation}";
            }
        }

        if (clueDetailIcon != null)
        {
            Sprite icon = EvidenceManager.Instance.GetClueIcon(clueId);
            clueDetailIcon.sprite = icon;
            clueDetailIcon.enabled = icon != null;
            clueDetailIcon.gameObject.SetActive(icon != null);
        }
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

    string GetClueDisplayName(string clueId)
    {
        if (EvidenceManager.Instance != null)
        {
            return EvidenceManager.Instance.GetClueDisplayName(clueId);
        }

        return clueId;
    }
}