using Monopoly.Application.Services;
using Monopoly.Core.Interfaces.Repositories;
using Monopoly.Core.Interfaces.UnitsOfWork;
using Monopoly.Core.Models.Abstractions.Classes;
using Monopoly.Core.Models.Game;
using Monopoly.Core.Models.Game.Cells;
using Monopoly.Core.Models.Room;
using Moq;

namespace Monopoly.Application.Tests.Services
{
    public class GameServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IGamesRepository> _mockGamesRepo;
        private readonly GameService _gameService;

        public GameServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockGamesRepo = new Mock<IGamesRepository>();

            _mockUnitOfWork.Setup(u => u.Games).Returns(_mockGamesRepo.Object);

            _gameService = new GameService(_mockUnitOfWork.Object);
        }

        [Fact]
        public async Task MoveAsync_WhenNotPlayersTurn_ReturnsError()
        {
            Guid gameId = Guid.NewGuid();
            Guid wrongPlayerAccountId = Guid.NewGuid();
            var game = CreateTestGame(gameId, Guid.NewGuid());

            var wrongPlayer = new Player(Guid.NewGuid(), wrongPlayerAccountId, gameId, null, "WrongPlayer", 2);
            game.Players.Add(wrongPlayer);

            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var result = await _gameService.MoveAsync(gameId, wrongPlayerAccountId);

            Assert.False(result.Success);
            Assert.Equal("Неможливо виконати дію не в свій хід", result.Message);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task MoveAsync_WhenValid_MovesPlayerAndDisablesRolling()
        {
            Guid gameId = Guid.NewGuid();
            Guid accountId = Guid.NewGuid();
            var game = CreateTestGame(gameId, accountId);
            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var result = await _gameService.MoveAsync(gameId, accountId);

            Assert.True(result.Success);
            Assert.Equal("Рух завершено", result.Message);

            if (!result.Data.Player.Dices.Dubl)
            {
                Assert.False(game.TurnState.CanRollDices);
            }

            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task BuyCellAsync_WhenNotEnoughMoney_ReturnsError()
        {
            Guid gameId = Guid.NewGuid();
            Guid accountId = Guid.NewGuid();
            var game = CreateTestGame(gameId, accountId);

            var player = game.Players.First();
            player.ApplyToBalance(-player.Balance + 100);

            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var result = await _gameService.BuyCellAsync(gameId, accountId);

            Assert.False(result.Success);
            Assert.Equal("Неможливо придбати клітину. Недостатньо коштів", result.Message);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task BuyCellAsync_WhenValid_DeductsMoneyAndChangesOwner()
        {
            Guid gameId = Guid.NewGuid();
            Guid accountId = Guid.NewGuid();
            var game = CreateTestGame(gameId, accountId);

            var player = game.Players.First();
            int initialBalance = player.Balance;

            var cellToBuy = (CompanyCell)game.Board.Cells.First(c => c.Number == 1);

            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var result = await _gameService.BuyCellAsync(gameId, accountId);

            Assert.True(result.Success);
            Assert.Equal("Клітину придбано", result.Message);

            Assert.Equal(initialBalance - cellToBuy.Price, player.Balance);
            Assert.Equal(player.Id, cellToBuy.OwnerId);

            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task PayRentAsync_WhenValid_TransfersMoneyToOwner()
        {
            Guid gameId = Guid.NewGuid();
            Guid activePlayerId = Guid.NewGuid();
            Guid ownerId = Guid.NewGuid();

            var game = CreateTestGame(gameId, activePlayerId, ownerId);

            var activePlayer = game.Players.First(p => p.AccountId == activePlayerId);
            var ownerPlayer = game.Players.First(p => p.AccountId == ownerId);

            var cell = (CompanyCell)game.Board.Cells.First(c => c.Number == 1);
            cell.ChangeOwner(ownerPlayer);

            game.TurnState.RequirePayment();

            int initialActiveBalance = activePlayer.Balance;
            int initialOwnerBalance = ownerPlayer.Balance;

            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var result = await _gameService.PayRentAsync(gameId, activePlayerId);

            Assert.True(result.Success);
            Assert.Equal("Рахунки сплачено", result.Message);

            Assert.Equal(initialActiveBalance - cell.Rent, activePlayer.Balance);
            Assert.Equal(initialOwnerBalance + cell.Rent, ownerPlayer.Balance);
            Assert.False(game.TurnState.NeedPay);

            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task PayToLeavePrisonAsync_WhenValid_DeductsMoneyAndFreesPlayer()
        {
            Guid gameId = Guid.NewGuid();
            Guid accountId = Guid.NewGuid();
            var game = CreateTestGame(gameId, accountId);

            var player = game.Players.First();
            player.RollDices();
            player.Imprison();

            int initialBalance = player.Balance;

            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var result = await _gameService.PayToLeavePrisonAsync(gameId, accountId);

            Assert.True(result.Success);
            Assert.Equal("Гравець успішно вийшов із в'язниці", result.Message);

            Assert.Equal(initialBalance - Core.Constants.LeavePrisonCost, player.Balance);
            Assert.False(player.IsPrisoner);

            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task LevelUpAsync_WhenValid_IncreasesLevelAndDeductsMoney()
        {
            Guid gameId = Guid.NewGuid();
            Guid accountId = Guid.NewGuid();
            var game = CreateTestGame(gameId, accountId);
            var player = game.Players.First();
            int initialBalance = player.Balance;

            var cell = (CompanyCell)game.Board.Cells.First(c => c.Number == 1);

            cell.ChangeOwner(player);
            cell.Monopoly.IsMonopoly = true;

            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var result = await _gameService.LevelUpAsync(gameId, accountId, cell.Number);

            Assert.True(result.Success);
            Assert.Equal("Збільшення рівню клітини завершено", result.Message);

            Assert.Equal(1, result.Data.NewLevel);
            Assert.Equal(initialBalance - cell.UpgradeCost, player.Balance);

            Assert.False(game.TurnState.CanLevelUpCell);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task LevelDownAsync_WhenValid_DecreasesLevelAndRefundsMoney()
        {
            Guid gameId = Guid.NewGuid();
            Guid accountId = Guid.NewGuid();
            var game = CreateTestGame(gameId, accountId);
            var player = game.Players.First();
            int initialBalance = player.Balance;

            var cell = (CompanyCell)game.Board.Cells.First(c => c.Number == 1);
            cell.ChangeOwner(player);
            cell.Monopoly.IsMonopoly = true;
            cell.ChangeLevel(2); 

            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var result = await _gameService.LevelDownAsync(gameId, accountId, cell.Number);

            Assert.True(result.Success);
            Assert.Equal("Зменшення рівня завершено", result.Message);

            Assert.Equal(1, result.Data.NewLevel); 
            Assert.Equal(initialBalance + cell.SellRefund, player.Balance);

            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task EndActionAsync_WhenValid_PassesTurnToNextPlayer()
        {
            Guid gameId = Guid.NewGuid();
            Guid player1Id = Guid.NewGuid();
            Guid player2Id = Guid.NewGuid();
            var game = CreateTestGame(gameId, player1Id, player2Id);

            game.TurnState.DisableCanRollDices();
            game.TurnState.CompletePayment();

            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var result = await _gameService.EndActionAsync(gameId, player1Id);

            Assert.True(result.Success);
            Assert.Equal("Хід завершено", result.Message);

            Assert.Equal(2, game.TurnState.CurrentPlayerIndex);

            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        private Game CreateTestGame(Guid gameId, Guid activePlayerAccountId, Guid? secondPlayerAccountId = null)
        {
            var turnState = new TurnState(Guid.NewGuid(), gameId);
            turnState.SetCurrentPlayerIndex(1);
            turnState.EnableCanRollDices();
            turnState.EnableBuying();
            turnState.AllowLevelUp();

            var player1 = new Player(Guid.NewGuid(), activePlayerAccountId, gameId, null, "ActivePlayer", 1);
            var players = new List<Player> { player1 };

            if (secondPlayerAccountId.HasValue)
            {
                players.Add(new Player(Guid.NewGuid(), secondPlayerAccountId.Value, gameId, null, "SecondPlayer", 2));
            }

            var cell1 = new CompanyCell(Guid.NewGuid(), Guid.NewGuid(), 1, "Company 1", 500, 50);
            var cell2 = new CompanyCell(Guid.NewGuid(), Guid.NewGuid(), 2, "Company 2", 500, 50);
            var startCell = new StartCell(Guid.NewGuid(), Guid.NewGuid(), 0, "Start");

            var cells = new List<Cell> { startCell, cell1, cell2 };

            var monopoly = new Monopoly.Core.Models.Game.Monopoly(Guid.NewGuid(), Guid.NewGuid(), 1);
            monopoly.Cells.Add(cell1);
            monopoly.Cells.Add(cell2);
            cell1.SetMonopoly(monopoly);
            cell2.SetMonopoly(monopoly);

            var board = new GameBoard(Guid.NewGuid(), gameId, cells, new List<Monopoly.Core.Models.Game.Monopoly> { monopoly });

            foreach (var c in cells)
            {
                c.Board = board;
            }

            var game = new Game(gameId, Guid.NewGuid(), new Room(), board, players, turnState);

            turnState.Game = game;
            board.Game = game;

            foreach (var p in players)
            {
                p.Game = game;
            }

            player1.SetLocation(1);

            return game;
        }
    }
}
