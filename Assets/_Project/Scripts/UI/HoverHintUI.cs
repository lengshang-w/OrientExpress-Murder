using TMPro;
using UnityEngine;

public class HoverHintUI : MonoBehaviour
{
    public static HoverHintUI Instance;

    [SerializeField] private TMP_Text hintText;
    [SerializeField] private string defaultHint = "";

    void Awake()
    {
        Instance = this;
        HideHint();
    }

    public void ShowHint(string content)
    {
        if (hintText == null)
        {
            return;
        }

        hintText.gameObject.SetActive(true);
        hintText.text = content;
    }

    public void HideHint()
    {
        if (hintText == null)
        {
            return;
        }

        hintText.text = defaultHint;
        hintText.gameObject.SetActive(!string.IsNullOrEmpty(defaultHint));
    }
}
