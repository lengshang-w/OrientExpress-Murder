using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvidencePanelUI : MonoBehaviour
{
    public GameObject evidenceSlotPrefab;
    public Transform evidenceContainer;
    public GameObject evidencePanel;

    void Start()
    {
        if (EvidenceManager.Instance != null)
        {
            EvidenceManager.Instance.OnEvidenceUpdated += RefreshEvidenceList;
        }
        evidencePanel.SetActive(false);
    }

    public void ToggleEvidencePanel()
    {
        evidencePanel.SetActive(!evidencePanel.activeSelf);
        if (evidencePanel.activeSelf)
        {
            RefreshEvidenceList();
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

        // 显示所有线索
        foreach (string clueId in EvidenceManager.Instance.GetAllClues())
        {
            GameObject slot = Instantiate(evidenceSlotPrefab, evidenceContainer);
            TMP_Text tmpText = slot.GetComponentInChildren<TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = GetClueDisplayName(clueId);
                continue;
            }

            Text legacyText = slot.GetComponentInChildren<Text>();
            if (legacyText != null)
            {
                legacyText.text = GetClueDisplayName(clueId);
            }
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