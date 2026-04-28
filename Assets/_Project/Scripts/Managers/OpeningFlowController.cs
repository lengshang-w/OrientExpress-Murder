using UnityEngine;

public class OpeningFlowController : MonoBehaviour
{
    [SerializeField] private string openingDialogueId = "opening";
    [SerializeField] private bool autoStartOnSceneLoaded = true;
    [SerializeField] private float startDelaySeconds = 0.2f;

    private bool hasStarted;

    void Start()
    {
        if (!autoStartOnSceneLoaded || hasStarted)
        {
            return;
        }

        Invoke(nameof(StartOpeningDialogue), startDelaySeconds);
    }

    public void StartOpeningDialogue()
    {
        if (hasStarted)
        {
            return;
        }

        if (DialogueManager.Instance == null)
        {
            Debug.LogWarning("OpeningFlowController: DialogueManager 未就绪，无法开始 opening 对话。");
            return;
        }

        hasStarted = true;
        DialogueManager.Instance.StartDialogue(openingDialogueId);
    }
}
