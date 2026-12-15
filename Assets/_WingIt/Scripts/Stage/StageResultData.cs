using UnityEngine;

public class StageResultData : MonoBehaviour
{
    // 결과 데이터 존재 여부
    private static StageMapRecord? _previousBest;
    public static bool HasResult => _previousBest.HasValue;

    public static void RegisterClear()
    {
        _previousBest = StageMapRecord.CurrentResult().SaveBest(StageName);
    }

    public static StageMapRecord ConsumePreviousBest(StageMapRecord fallback)
    {
        var before = _previousBest ?? fallback;
        _previousBest = null;
        return before;
    }

    // 스테이지 정보
    public static string StageName;
    public static string StageTitle;
    public static Sprite ResultSilhouette;
    public static bool InsetIllustration;

    // 시간
    public static float ClearTime;
    public static float TargetTime;

    // 체력
    public static int CurrentHp;
    public static int MaxHp;

    // 수집품
    public static bool[] CollectedItems;

    // 시간 조건 달성 여부
    public static bool IsTimeClear =>
        ClearTime <= TargetTime;

    // 체력 조건 달성 여부
    public static bool IsHealthClear =>
        MaxHp > 0 && CurrentHp == MaxHp;

    // 수집 조건 달성 여부
    public static bool IsCollectionClear
    {
        get
        {
            if (CollectedItems == null ||
                CollectedItems.Length == 0)
                return false;

            foreach (bool colleted in CollectedItems)
            {
                if (!colleted)
                    return false;
            }

            return true;
        }
    }

    // 달성 조건 개수
    public static int AchievementCount =>
        (IsTimeClear ? 1 : 0) +
        (IsHealthClear ? 1 : 0) +
        (IsCollectionClear ? 1 : 0);

    // 최종 랭크
    public static string Rank => RankFor(AchievementCount);

    public static string RankFor(int achievements)
    {
        switch (achievements)
        {
            case 3: return "S";
            case 2: return "A";
            case 1: return "B";
            default: return "C";
        }
    }

    // 플레이 모드 시작 시 데이터 초기화
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetData()
    {
        _previousBest = null;
        StageName = null;
        StageTitle = null;
        ResultSilhouette = null;
        InsetIllustration = false;
        ClearTime = 0f;
        TargetTime = 0f;
        CurrentHp = 0;
        MaxHp = 0;
        CollectedItems = null;
    }
}
