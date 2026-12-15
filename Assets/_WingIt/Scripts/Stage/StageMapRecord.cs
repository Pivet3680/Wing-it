using UnityEngine;

// A clear with no achievements is still a C, so only -1 denotes an empty node.
public readonly struct StageMapRecord
{
    public readonly int Achievements;
    public readonly int Quills;
    public bool Cleared => Achievements >= 0;

    private StageMapRecord(int achievements, int quills)
    {
        Achievements = achievements;
        Quills = quills;
    }

    public static StageMapRecord CurrentResult()
    {
        int count = 0;
        if (StageResultData.CollectedItems != null)
            foreach (bool collected in StageResultData.CollectedItems)
                if (collected) count++;

        return new StageMapRecord(StageResultData.AchievementCount, count);
    }

    private static string Key(string scene) => $"WingIt.Map.v1.{scene}.";

    public static StageMapRecord Load(string scene)
    {
        string key = Key(scene);
        return new StageMapRecord(
            Mathf.Clamp(PlayerPrefs.GetInt(key + "Achievements", -1), -1, 3),
            Mathf.Max(0, PlayerPrefs.GetInt(key + "Quills", 0)));
    }

    // Persist at the goal, but keep the old values for the one-time map reveal.
    public StageMapRecord SaveBest(string scene)
    {
        var best = Load(scene);
        if (Achievements <= best.Achievements && Quills <= best.Quills) return best;

        // Keep independent personal bests. Never combine pickups from separate runs.
        string key = Key(scene);
        PlayerPrefs.SetInt(key + "Achievements", Mathf.Max(best.Achievements, Achievements));
        PlayerPrefs.SetInt(key + "Quills", Mathf.Max(best.Quills, Quills));
        PlayerPrefs.Save();
        return best;
    }
}
