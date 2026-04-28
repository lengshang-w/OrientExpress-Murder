using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RatchettCabinSceneController : MonoBehaviour
{
    [SerializeField] private string tableSceneName = SceneLoader.SCENE_RATCHETT_TABLE;
    [SerializeField] private string corridorSceneName = SceneLoader.SCENE_TRAIN_CORRIDOR;

    void Start()
    {
        AutoBindButton("Hotspot_Body_Button", OnBodyClicked, "查看雷切特的尸体");
        AutoBindButton("Hotspot_Floor_Button", OnFloorClicked, "查看地板上的痕迹");
        AutoBindButton("Hotspot_Table_Button", OnTableClicked, "查看桌面物品");
        AutoBindButton("Hotspot_Leave_Button", OnLeaveCabinClicked, "离开房间", false);
    }

    public void OnBodyClicked()
    {
        AddEvidence(EvidenceIds.KNIFE_WOUND);
        AddEvidence(EvidenceIds.DAGGER);
        TryMarkCrimeSceneFinished();
    }

    public void OnFloorClicked()
    {
        AddEvidence(EvidenceIds.H_HANDKERCHIEF);
        TryMarkCrimeSceneFinished();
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

    private void AutoBindButton(string buttonName, UnityEngine.Events.UnityAction callback, string hint, bool required = true)
    {
        GameObject buttonObject = GameObject.Find(buttonName);
        if (buttonObject == null)
        {
            if (required)
            {
                Debug.LogWarning($"RatchettCabinSceneController: 找不到按钮 {buttonName}");
            }
            return;
        }

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
        {
            if (required)
            {
                Debug.LogWarning($"RatchettCabinSceneController: 对象 {buttonName} 没有 Button 组件");
            }
            return;
        }

        button.onClick.RemoveListener(callback);
        button.onClick.AddListener(callback);

        HoverHintTrigger trigger = buttonObject.GetComponent<HoverHintTrigger>();
        if (trigger == null)
        {
            trigger = buttonObject.AddComponent<HoverHintTrigger>();
        }
        trigger.hint = hint;
    }
}
