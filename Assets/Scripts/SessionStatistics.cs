// A copy of the session values at one moment. It never changes, so the Game Over and
// Victory screens can show it while GameSession is already reset.
public sealed class SessionStatistics {
    public int TotalCoins { get; }
    public int Lives { get; }
    public int SecretsFound { get; }
    public int MemoriesActivated { get; }
    public int Deaths { get; }
    public int EnemiesDefeated { get; } // includes the boss
    public float PlayTime { get; }      // seconds
    public bool BossDefeated { get; }
    public bool LunaRescued { get; }

    public SessionStatistics(GameSession session) {
        TotalCoins = session.TotalCoins;
        Lives = session.Lives;
        SecretsFound = session.SecretsFound;
        MemoriesActivated = session.MemoriesActivated;
        Deaths = session.Deaths;
        EnemiesDefeated = session.EnemiesDefeated;
        PlayTime = session.PlayTime;
        BossDefeated = session.BossDefeated;
        LunaRescued = session.LunaRescued;
    }
}
