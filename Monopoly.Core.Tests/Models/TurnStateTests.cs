using Monopoly.Core.Models.Game;
using Monopoly.Core.Models.Room;

namespace Monopoly.Core.Tests.Models
{
    public class TurnStateTests
    {
        [Fact]
        public void NextTurn_NormalConditions_PassesTurnToNextPlayer()
        {
            var game = CreateTestGameWithPlayers(3);
            game.TurnState.SetCurrentPlayerIndex(1); 

            Player nextPlayer = game.TurnState.NextTurn();

            Assert.Equal(2, nextPlayer.Index);
            Assert.Equal(2, game.TurnState.CurrentPlayerIndex);
            Assert.True(game.TurnState.CanRollDices); 
        }

        [Fact]
        public void NextTurn_WhenNextPlayerIsNotInGame_SkipsThem()
        {
            var game = CreateTestGameWithPlayers(3);
            game.TurnState.SetCurrentPlayerIndex(1);

            game.Players[1].LeaveGame();

            Player nextPlayer = game.TurnState.NextTurn();

            Assert.Equal(3, nextPlayer.Index);
            Assert.Equal(3, game.TurnState.CurrentPlayerIndex);
        }

        [Fact]
        public void NextTurn_WhenNextPlayerInPrisonWithCantAction_DecrementsCantActionAndSkips()
        {
            var game = CreateTestGameWithPlayers(3);
            game.TurnState.SetCurrentPlayerIndex(1);

            game.Players[1].RollDices();
            game.Players[1].Imprison();

            Player nextPlayer = game.TurnState.NextTurn();

            Assert.Equal(2, nextPlayer.Index);
            Assert.Equal(2, game.TurnState.CurrentPlayerIndex);

            Assert.Equal(2, game.Players[1].CantAction);
            Assert.True(game.Players[1].IsPrisoner);


        }
        [Fact]
        public void NextTurn_WhenNextPlayerHasCantActionButNotPrisoner_SkipsThemAndDecrementsCantAction()
        {
            var game = CreateTestGameWithPlayers(3);
            game.TurnState.SetCurrentPlayerIndex(1);

            game.Players[1].SetCantAction(1);

            Player nextPlayer = game.TurnState.NextTurn();

            Assert.Equal(3, nextPlayer.Index);
            Assert.Equal(3, game.TurnState.CurrentPlayerIndex);

            Assert.Equal(0, game.Players[1].CantAction);
        }
        private Game CreateTestGameWithPlayers(int playerCount)
        {
            var turnState = new TurnState(Guid.NewGuid(), Guid.NewGuid());
            var players = new List<Player>();

            for (int i = 1; i <= playerCount; i++)
            {
                players.Add(new Player(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, $"Player{i}", i));
            }

            var game = new Game(Guid.NewGuid(), Guid.NewGuid(), new Room(), new GameBoard(), players, turnState);
            turnState.Game = game;

            return game;
        }
    }
}
