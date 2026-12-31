namespace Ducks.Core
{
    public enum GameState
    {
        Home,
        Playing,
        Helping,
        Won,
        Lost
    }

    public class GameStateMachine
    {
        public GameState Current { get; set; } = GameState.Home;

        public bool IsPlaying => Current == GameState.Playing;
    }
}
