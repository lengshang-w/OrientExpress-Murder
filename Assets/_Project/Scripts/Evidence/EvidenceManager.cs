using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EvidenceManager : MonoBehaviour
{
    public static EvidenceManager Instance;

    [SerializeField] private List<string> collectedClues = new List<string>();
    private readonly HashSet<string> collectedSet = new HashSet<string>();
    private readonly Dictionary<string, string> displayNameMap = new Dictionary<string, string>()
    {
        { EvidenceIds.KNIFE_WOUND, "🩸 雷切特身上的刀伤" },
        { EvidenceIds.DAGGER, "🔪 匕首" },
        { EvidenceIds.H_HANDKERCHIEF, "🧣 地板上带H的手帕" },
        { EvidenceIds.BURNED_PAPER, "📄 烟灰缸旁烧焦的纸条碎片" },
    };

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            RebuildCollectedSet();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public bool AddClue(string clueId)
    {
        if (string.IsNullOrEmpty(clueId))
        {
            return false;
        }

        if (collectedSet.Contains(clueId))
        {
            return false;
        }

        collectedSet.Add(clueId);
        collectedClues.Add(clueId);
        Debug.Log($"获得线索：{GetClueDisplayName(clueId)}");

        // 触发UI更新事件
        OnEvidenceUpdated?.Invoke();
        return true;
    }

    public bool HasClue(string clueId)
    {
        return collectedSet.Contains(clueId);
    }

    public List<string> GetAllClues()
    {
        return new List<string>(collectedClues);
    }

    public bool HasAllClues(params string[] clueIds)
    {
        if (clueIds == null || clueIds.Length == 0)
        {
            return false;
        }

        foreach (string clueId in clueIds)
        {
            if (!collectedSet.Contains(clueId))
            {
                return false;
            }
        }

        return true;
    }

    public string GetClueDisplayName(string clueId)
    {
        return displayNameMap.TryGetValue(clueId, out string displayName) ? displayName : clueId;
    }

    private void RebuildCollectedSet()
    {
        collectedSet.Clear();
        foreach (string clue in collectedClues)
        {
            if (!string.IsNullOrEmpty(clue))
            {
                collectedSet.Add(clue);
            }
        }
    }

    public System.Action OnEvidenceUpdated;
}