using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;

    [Header("UI")]
    public GameObject dialoguePanel;
    public Image speakerPortrait;
    public TMP_Text speakerNameText;
    public TMP_Text dialogueText;
    public Transform optionsContainer;
    public GameObject optionButtonPrefab;
    public CharacterStageController stageController;
    [Header("Font Override (Optional)")]
    public TMP_FontAsset dialogueFontOverride;
    [Header("Portrait Display")]
    public bool useLeftSpeakerPortrait = false;

    private DialogueData currentDialogue;
    private string currentNodeId;
    private bool waitingForClickAdvance;
    private bool waitMouseReleaseAfterEnter;
    private string pendingNextNodeId;

    void Awake()
    {
        Instance = this;
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
    }

    void Update()
    {
        if (!waitingForClickAdvance || !dialoguePanel.activeSelf)
        {
            return;
        }

        if (waitMouseReleaseAfterEnter)
        {
            if (!Input.GetMouseButton(0))
            {
                waitMouseReleaseAfterEnter = false;
            }
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            AdvanceToNode(pendingNextNodeId);
        }
    }

    public void StartDialogue(string characterId)
    {
        if (!ValidateUIBindings())
        {
            return;
        }

        if (speakerPortrait != null && !useLeftSpeakerPortrait)
        {
            speakerPortrait.sprite = null;
            speakerPortrait.enabled = false;
        }

        // ????JSON???
        TextAsset jsonFile = Resources.Load<TextAsset>($"Dialogue/{characterId}");
        if (jsonFile == null)
        {
            Debug.LogError($"???????????: {characterId}");
            return;
        }

        currentDialogue = JsonUtility.FromJson<DialogueData>(jsonFile.text);
        if (currentDialogue == null)
        {
            Debug.LogError($"??????????: {characterId}");
            return;
        }

        currentDialogue.BuildLookup();
        currentNodeId = currentDialogue.startNodeId;

        if (currentDialogue.nodeLookup == null || !currentDialogue.nodeLookup.ContainsKey(currentNodeId))
        {
            Debug.LogError($"?????????????: {characterId}/{currentNodeId}");
            return;
        }

        dialoguePanel.SetActive(true);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ChangeState(GameManager.GameState.Dialogue);
        }
        ShowCurrentNode();
    }

    void ShowCurrentNode()
    {
        if (currentDialogue == null || currentDialogue.nodeLookup == null || !currentDialogue.nodeLookup.TryGetValue(currentNodeId, out DialogueNode node))
        {
            Debug.LogError($"??????????????: {currentNodeId}");
            EndDialogue();
            return;
        }

        speakerNameText.text = node.speaker;
        dialogueText.text = node.text;
        ApplyFontIfNeeded(speakerNameText);
        ApplyFontIfNeeded(dialogueText);
        if (stageController != null)
        {
            stageController.ExecuteCommands(node.stageCommands);
            if (!string.IsNullOrEmpty(node.focusSlotId))
            {
                stageController.FocusSlot(node.focusSlotId);
            }
        }

        // ????????
        if (useLeftSpeakerPortrait && !string.IsNullOrEmpty(node.portrait))
        {
            Sprite portrait = Resources.Load<Sprite>($"Characters/{node.portrait}");
            if (portrait != null)
            {
                if (speakerPortrait != null)
                {
                    speakerPortrait.sprite = portrait;
                    speakerPortrait.enabled = true;
                }
            }
        }
        else
        {
            // 节点明确没有头像时，清空上一个节点残留
            if (speakerPortrait != null)
            {
                speakerPortrait.sprite = null;
                speakerPortrait.enabled = false;
            }
        }

        // ????????
        foreach (Transform child in optionsContainer)
            Destroy(child.gameObject);

        waitingForClickAdvance = false;
        pendingNextNodeId = null;
        waitMouseReleaseAfterEnter = false;

        // 无选项时，改为点击对话框继续
        if (node.options == null || node.options.Count == 0)
        {
            pendingNextNodeId = string.IsNullOrEmpty(node.nextNodeId) ? "END" : node.nextNodeId;
            waitingForClickAdvance = true;
            // 防止由上一次点击带来的误触发
            waitMouseReleaseAfterEnter = Input.GetMouseButton(0);
            return;
        }

        foreach (var option in node.options)
        {
            // ????????????????
            if (!string.IsNullOrEmpty(option.requiredClueId))
            {
                if (EvidenceManager.Instance == null || !EvidenceManager.Instance.HasClue(option.requiredClueId))
                    continue;
            }

            GameObject btnObj = Instantiate(optionButtonPrefab, optionsContainer);
            TMP_Text tmpText = btnObj.GetComponentInChildren<TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = option.text;
                ApplyFontIfNeeded(tmpText);
            }
            else
            {
                Text legacyText = btnObj.GetComponentInChildren<Text>();
                if (legacyText != null)
                {
                    legacyText.text = option.text;
                }
            }
            btnObj.GetComponent<Button>().onClick.AddListener(() => SelectOption(option));
        }
    }

    void SelectOption(DialogueOption option)
    {
        // ???????
        if (!string.IsNullOrEmpty(option.clueToAdd))
        {
            if (EvidenceManager.Instance != null)
            {
                EvidenceManager.Instance.AddClue(option.clueToAdd);
            }
        }

        // ????????
        AdvanceToNode(option.nextNodeId);
    }

    private void AdvanceToNode(string nextNodeId)
    {
        waitingForClickAdvance = false;
        pendingNextNodeId = null;
        waitMouseReleaseAfterEnter = false;

        if (nextNodeId == "END")
        {
            EndDialogue();
            return;
        }

        currentNodeId = nextNodeId;
        ShowCurrentNode();
    }

    private void ApplyFontIfNeeded(TMP_Text textComponent)
    {
        if (dialogueFontOverride == null || textComponent == null)
        {
            return;
        }

        textComponent.font = dialogueFontOverride;
    }

    void EndDialogue()
    {
        waitingForClickAdvance = false;
        pendingNextNodeId = null;
        waitMouseReleaseAfterEnter = false;
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
        if (stageController != null)
        {
            stageController.HideAll();
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ChangeState(GameManager.GameState.Exploring);
        }

        // ????????
        if (GameManager.Instance != null && currentDialogue != null)
        {
            if (currentDialogue.characterId == "mrs_hubbard")
                GameManager.Instance.HasTalkedToMrsHubbard = true;
            else if (currentDialogue.characterId == "count_andrenyi")
                GameManager.Instance.HasTalkedToCountAndrenyi = true;
        }
    }

    private bool ValidateUIBindings()
    {
        if (dialoguePanel == null || speakerNameText == null || dialogueText == null || optionsContainer == null || optionButtonPrefab == null)
        {
            Debug.LogError("DialogueManager: UI 引用缺失，请检查 dialoguePanel/speakerNameText/dialogueText/optionsContainer/optionButtonPrefab。");
            return false;
        }

        if (speakerPortrait == null)
        {
            Debug.LogWarning("DialogueManager: speakerPortrait 未绑定，将跳过头像显示。");
        }

        return true;
    }
}