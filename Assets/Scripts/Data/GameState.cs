namespace StackTowerRush.Data
{
    /// <summary>
    /// High-level game lifecycle states with guarded transitions.
    /// </summary>
    public enum GameState
    {
        MainMenu = 0,
        Playing = 1,
        Dropping = 2,
        Resolving = 3,
        Paused = 4,
        GameOver = 5
    }

    /// <summary>
    /// Horizontal movement axis for each alternating block layer.
    /// </summary>
    public enum MoveAxis
    {
        X = 0,
        Z = 1
    }

    /// <summary>
    /// Outcome classification of a dropped block placement.
    /// </summary>
    public enum PlacementQuality
    {
        Missed = 0,
        Normal = 1,
        Good = 2,
        Perfect = 3
    }
}
