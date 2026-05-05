using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RatchettTableSceneController : MonoBehaviour
{
    [SerializeField] private string cabinSceneName = SceneLoader.SCENE_CRIME_SCENE;
    [SerializeField] private string exhaustedHint = "没有什么值得注意的了";
    private HoverHintTrigger burnedPaperHintTrigger;

    void Start()
    {
        burnedPaperHintTrigger = AutoBindButton("Hotspot_BurnedPaper_Button", OnBurnedPaperClicked, "点击查看");
        AutoBindButton("Hotspot_Back_Button", OnBackToCabinClicked, "返回包厢");
        RefreshHintState();
    }

    public void OnBurnedPaperClicked()
    {
        if (EvidenceManager.Instance == null)
        {
            Debug.LogWarning("RatchettTableSceneController: EvidenceManager 不存在，无法记录证据。");
            return;
        }

        EvidenceManager.Instance.AddClue(EvidenceIds.BURNED_PAPER);
        DetectiveNotebookManager.EnsureInstance().AddEvidence(EvidenceIds.BURNED_PAPER);
        TryMarkCrimeSceneFinished();
        RefreshHintState();
    }

    public void OnBackToCabinClicked()
    {
        if (SceneLoader.Instance != null)
        {
            SceneLoader.Instance.LoadScene(cabinSceneName);
        }
        else
        {
            SceneManager.LoadScene(cabinSceneName);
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

    private HoverHintTrigger AutoBindButton(string buttonName, UnityEngine.Events.UnityAction callback, string hint)
    {
        GameObject buttonObject = GameObject.Find(buttonName);
        if (buttonObject == null)
        {
            Debug.LogWarning($"RatchettTableSceneController: 找不到按钮 {buttonName}");
            return null;
        }

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogWarning($"RatchettTableSceneController: 对象 {buttonName} 没有 Button 组件");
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

    private void RefreshHintState()
    {
        if (burnedPaperHintTrigger == null || EvidenceManager.Instance == null)
        {
            return;
        }

        burnedPaperHintTrigger.SetHint(EvidenceManager.Instance.HasClue(EvidenceIds.BURNED_PAPER) ? exhaustedHint : "点击查看");
    }
}
