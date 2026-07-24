using Monopoly.Core.Models.Game;
using Monopoly.Core.Models.Room;

namespace Monopoly.Core.Tests.Models
{
    public class GameTests
    {
        [Fact]
        public void CheckWinner_WhenMultiplePlayersInGame_ReturnsNull()
        {
            var game = CreateTestGameWithPlayers(3);

            var winner = game.CheckWinner();

            Assert.Null(winner);
        }

        [Fact]
        public void CheckWinner_WhenOnlyOnePlayerLeftInGame_ReturnsWinner()
        {
            var game = CreateTestGameWithPlayers(3);

            game.Players[0].LeaveGame(); 
            game.Players[1].LeaveGame(); 

            var winner = game.CheckWinner();

            Assert.NotNull(winner);
            Assert.Equal("Player3", winner.Name);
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
