using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[Serializable]
public class DialogueOption
{
    public string text;
    public string nextNodeId;
    public string clueToAdd;
    public string requiredClueId;
}

[Serializable]
public class DialogueNode
{
    public string speaker;
    public string text;
    public string portrait;
    // 当 options 为空时，点击对话框后跳转到该节点（可填 END）
    public string nextNodeId;
    // 当前说话者所在槽位（left/center/right），用于高亮
    public string focusSlotId;
    public List<DialogueOption> options;
    public List<StageCommand> stageCommands;
}

[Serializable]
public class DialogueData
{
    public string characterId;
    public string characterName;
    public string defaultPortrait;
    public string startNodeId;
    public List<DialogueNodeEntry> nodes;

    [NonSerialized] public Dictionary<string, DialogueNode> nodeLookup;

    public void BuildLookup()
    {
        nodeLookup = new Dictionary<string, DialogueNode>();

        if (nodes == null)
        {
            return;
        }

        foreach (DialogueNodeEntry entry in nodes)
        {
            if (entry == null || string.IsNullOrEmpty(entry.id) || entry.node == null)
            {
                continue;
            }

            nodeLookup[entry.id] = entry.node;
        }
    }
}

[Serializable]
public class DialogueNodeEntry
{
    public string id;
    public DialogueNode node;
}

[Serializable]
public class StageCommand
{
    // show / hide / hideAll / focus / clearFocus
    public string action;
    // 对应 CharacterStageController 里 slotId
    public string slotId;
    // action=show 时使用，Resources/Characters 下的图片名
    public string portrait;
    // 可选，覆盖默认动画时长
    public float duration;
}