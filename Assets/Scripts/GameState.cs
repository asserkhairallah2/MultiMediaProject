namespace OrchardCatcher
{
    /// <summary>
    /// High-level state of the game session, owned exclusively by GameManager.
    /// </summary>
    public enum GameState
    {
        Title = 0,
        Playing = 1,
        Paused = 2,
        Won = 3,
        GameOver = 4
    }
}
