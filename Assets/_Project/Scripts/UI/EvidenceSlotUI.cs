using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EvidenceSlotUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText;

    private string itemId;
    private EvidencePanelUI.EvidenceTab itemTab;
    private EvidencePanelUI ownerPanel;

    public void Init(string id, EvidencePanelUI panel)
    {
        Init(id, EvidencePanelUI.EvidenceTab.Physical, panel);
    }

    public void Init(string id, EvidencePanelUI.EvidenceTab tab, EvidencePanelUI panel)
    {
        itemId = id;
        itemTab = tab;
        ownerPanel = panel;

        ApplyDisplay();
        BindButton();
    }

    private void ApplyDisplay()
    {
        DetectiveNotebookManager notebook = DetectiveNotebookManager.EnsureInstance();
        string title = itemId;
        string iconId = string.Empty;

        if (notebook != null)
        {
            if (itemTab == EvidencePanelUI.EvidenceTab.Physical)
            {
                PhysicalEvidenceDefinition item = notebook.GetCurrentEvidence(itemId);
                if (item != null)
                {
                    title = string.IsNullOrEmpty(item.name) ? itemId : item.name;
                    iconId = item.icon;
                }
            }
            else if (itemTab == EvidencePanelUI.EvidenceTab.Testimony)
            {
                TestimonyDefinition item = notebook.GetCurrentTestimony(itemId);
                if (item != null)
                {
                    title = string.IsNullOrEmpty(item.name) ? itemId : item.name;
                }
            }
            else
            {
                DoubtDefinition item = notebook.GetCurrentDoubt(itemId);
                if (item != null)
                {
                    title = string.IsNullOrEmpty(item.name) ? itemId : item.name;
                }
            }
        }

        if (titleText != null)
        {
            titleText.text = title;
        }

        SetIcon(iconId);
    }

    private void SetIcon(string iconId)
    {
        if (iconImage == null)
        {
            return;
        }

        Sprite icon = string.IsNullOrEmpty(iconId) ? null : Resources.Load<Sprite>($"Clues/Icons/{iconId}");
        iconImage.sprite = icon;
        iconImage.enabled = icon != null;
        iconImage.gameObject.SetActive(icon != null);
    }

    private void BindButton()
    {
        Button btn = GetComponent<Button>();
        if (btn == null)
        {
            return;
        }

        btn.onClick.RemoveListener(OnClickSlot);
        btn.onClick.AddListener(OnClickSlot);
    }

    private void OnClickSlot()
    {
        if (ownerPanel != null)
        {
            ownerPanel.ShowNotebookDetail(itemId, itemTab);
        }
    }
}
