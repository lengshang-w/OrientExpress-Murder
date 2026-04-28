using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RatchettTableSceneController : MonoBehaviour
{
    [SerializeField] private string cabinSceneName = SceneLoader.SCENE_CRIME_SCENE;

    void Start()
    {
        AutoBindButton("Hotspot_BurnedPaper_Button", OnBurnedPaperClicked, "查看烧焦的纸条碎片");
        AutoBindButton("Hotspot_Back_Button", OnBackToCabinClicked, "返回包厢");
    }

    public void OnBurnedPaperClicked()
    {
        if (EvidenceManager.Instance == null)
        {
            Debug.LogWarning("RatchettTableSceneController: EvidenceManager 不存在，无法记录证据。");
            return;
        }

        EvidenceManager.Instance.AddClue(EvidenceIds.BURNED_PAPER);
        TryMarkCrimeSceneFinished();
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

    private void AutoBindButton(string buttonName, UnityEngine.Events.UnityAction callback, string hint)
    {
        GameObject buttonObject = GameObject.Find(buttonName);
        if (buttonObject == null)
        {
            Debug.LogWarning($"RatchettTableSceneController: 找不到按钮 {buttonName}");
            return;
        }

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogWarning($"RatchettTableSceneController: 对象 {buttonName} 没有 Button 组件");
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
