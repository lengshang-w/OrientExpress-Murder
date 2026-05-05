using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RatchettCabinSceneController : MonoBehaviour
{
    [SerializeField] private string tableSceneName = SceneLoader.SCENE_RATCHETT_TABLE;
    [SerializeField] private string corridorSceneName = SceneLoader.SCENE_TRAIN_CORRIDOR;
    [SerializeField] private string exhaustedHint = "没有什么值得注意的了";

    private HoverHintTrigger bodyHintTrigger;
    private HoverHintTrigger floorHintTrigger;
    private HoverHintTrigger tableHintTrigger;

    void Start()
    {
        bodyHintTrigger = AutoBindButton("Hotspot_Body_Button", OnBodyClicked, "点击查看");
        floorHintTrigger = AutoBindButton("Hotspot_Floor_Button", OnFloorClicked, "点击查看");
        tableHintTrigger = AutoBindButton("Hotspot_Table_Button", OnTableClicked, "点击查看");
        AutoBindButton("Hotspot_Leave_Button", OnLeaveCabinClicked, "离开房间", false);
        RefreshHintStates();
    }

    public void OnBodyClicked()
    {
        // 同一调查点位可包含多条证据：每次点击只收集一条，避免一次点击塞入多条线索
        AddFirstMissingEvidence(EvidenceIds.KNIFE_WOUND, EvidenceIds.DAGGER);
        TryMarkCrimeSceneFinished();
        RefreshHintStates();
    }

    public void OnFloorClicked()
    {
        AddEvidence(EvidenceIds.H_HANDKERCHIEF);
        TryMarkCrimeSceneFinished();
        RefreshHintStates();
    }

    public void OnTableClicked()
    {
        LoadScene(tableSceneName);
    }

    public void OnLeaveCabinClicked()
    {
        LoadScene(corridorSceneName);
    }

    private void AddEvidence(string evidenceId)
    {
        if (EvidenceManager.Instance == null)
        {
            Debug.LogWarning("RatchettCabinSceneController: EvidenceManager 不存在，无法记录证据。");
            return;
        }

        EvidenceManager.Instance.AddClue(evidenceId);
        DetectiveNotebookManager.EnsureInstance().AddEvidence(evidenceId);
    }

    private void AddFirstMissingEvidence(params string[] evidenceIds)
    {
        if (EvidenceManager.Instance == null || evidenceIds == null)
        {
            return;
        }

        foreach (string evidenceId in evidenceIds)
        {
            if (string.IsNullOrEmpty(evidenceId))
            {
                continue;
            }

            if (!EvidenceManager.Instance.HasClue(evidenceId))
            {
                EvidenceManager.Instance.AddClue(evidenceId);
                DetectiveNotebookManager.EnsureInstance().AddEvidence(evidenceId);
                return;
            }
        }
    }

    private void TryMarkCrimeSceneFinished()
    {
        if (GameManager.Instance == null || EvidenceManager.Instance == null)
        {
            return;
        }

        bool done = EvidenceManager.Instance.HasAllClues(
            EvidenceIds.KNIFE_WOUND,
            EvidenceIds.DAGGER,
            EvidenceIds.H_HANDKERCHIEF,
            EvidenceIds.BURNED_PAPER
        );

        if (done)
        {
            GameManager.Instance.HasInvestigatedCrimeScene = true;
            Debug.Log("案发包厢证据已收集完毕。");
        }
    }

    private void LoadScene(string sceneName)
    {
        if (SceneLoader.Instance != null)
        {
            SceneLoader.Instance.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    private HoverHintTrigger AutoBindButton(string buttonName, UnityEngine.Events.UnityAction callback, string hint, bool required = true)
    {
        GameObject buttonObject = GameObject.Find(buttonName);
        if (buttonObject == null)
        {
            if (required)
            {
                Debug.LogWarning($"RatchettCabinSceneController: 找不到按钮 {buttonName}");
            }
            return null;
        }

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
        {
            if (required)
            {
                Debug.LogWarning($"RatchettCabinSceneController: 对象 {buttonName} 没有 Button 组件");
            }
            return null;
        }

        button.onClick.RemoveListener(callback);
        button.onClick.AddListener(callback);

        HoverHintTrigger trigger = buttonObject.GetComponent<HoverHintTrigger>();
        if (trigger == null)
        {
            trigger = buttonObject.AddComponent<HoverHintTrigger>();
        }
        trigger.hint = hint;
        return trigger;
    }

    private void RefreshHintStates()
    {
        if (EvidenceManager.Instance == null)
        {
            return;
        }

        bool bodyDone = EvidenceManager.Instance.HasClue(EvidenceIds.KNIFE_WOUND) && EvidenceManager.Instance.HasClue(EvidenceIds.DAGGER);
        bool floorDone = EvidenceManager.Instance.HasClue(EvidenceIds.H_HANDKERCHIEF);
        bool tableDone = EvidenceManager.Instance.HasClue(EvidenceIds.BURNED_PAPER);

        if (bodyHintTrigger != null)
        {
            bodyHintTrigger.SetHint(bodyDone ? exhaustedHint : "点击查看");
        }
        if (floorHintTrigger != null)
        {
            floorHintTrigger.SetHint(floorDone ? exhaustedHint : "点击查看");
        }
        if (tableHintTrigger != null)
        {
            tableHintTrigger.SetHint(tableDone ? exhaustedHint : "点击查看");
        }
    }
}
