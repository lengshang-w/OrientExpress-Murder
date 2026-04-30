using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EvidenceSlotUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText;

    private string clueId;
    private EvidencePanelUI ownerPanel;

    public void Init(string id, EvidencePanelUI panel)
    {
        clueId = id;
        ownerPanel = panel;

        if (EvidenceManager.Instance != null)
        {
            ClueDefinition clue = EvidenceManager.Instance.GetClueDefinition(clueId);
            if (titleText != null)
            {
                titleText.text = clue != null && !string.IsNullOrEmpty(clue.name) ? clue.name : clueId;
            }

            if (iconImage != null)
            {
                Sprite icon = EvidenceManager.Instance.GetClueIcon(clueId);
                if (icon != null)
                {
                    iconImage.sprite = icon;
                    iconImage.enabled = true;
                }
            }
        }

        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveListener(OnClickSlot);
            btn.onClick.AddListener(OnClickSlot);
        }
    }

    private void OnClickSlot()
    {
        if (ownerPanel != null)
        {
            ownerPanel.ShowClueDetail(clueId);
        }
    }
}
