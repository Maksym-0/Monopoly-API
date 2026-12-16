using Monopoly.Application.Services;
using Monopoly.Core.Interfaces.Repositories;
using Monopoly.Core.Interfaces.UnitsOfWork;
using Monopoly.Core.Models.Abstractions.Classes;
using Monopoly.Application.DTO.Requests;
using Monopoly.Core.Models.Game;
using Monopoly.Core.Models.Game.Cells;
using Monopoly.Core.Models.Game.OfferSystem;
using Monopoly.Core.Models.Room;
using Moq;

namespace Monopoly.Application.Tests.Services
{
    public class TradingServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IGamesRepository> _mockGamesRepo;
        private readonly TradingService _tradingService;

        public TradingServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockGamesRepo = new Mock<IGamesRepository>();

            _mockUnitOfWork.Setup(u => u.Games).Returns(_mockGamesRepo.Object);

            _tradingService = new TradingService(_mockUnitOfWork.Object);
        }

        [Fact]
        public async Task CreateTradeOfferAsync_WhenGameNotFound_ReturnsError()
        {
            _mockGamesRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Game?)null);

            var request = new CreateTradeOfferRequest();

            var result = await _tradingService.CreateTradeOfferAsync(Guid.NewGuid(), Guid.NewGuid(), request);

            Assert.False(result.Success);
            Assert.Equal("Гру не знайдено", result.Message);
        }

        [Fact]
        public async Task CreateTradeOfferAsync_WhenOffererDoesNotHaveEnoughMoney_ReturnsError()
        {
            Guid gameId = Guid.NewGuid();
            Guid offererAccountId = Guid.NewGuid();
            Guid offereeId = Guid.NewGuid();

            var game = CreateTestGame(gameId, offererAccountId, offereeId);
            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var request = new CreateTradeOfferRequest
            {
                OffereePlayerId = offereeId,
                OffererMoneyProposition = 5000,
                OffereeMoneyProposition = 0,
                OffererCellNumbers = new List<int>(),
                OffereeCellNumbers = new List<int>()
            };

            var result = await _tradingService.CreateTradeOfferAsync(gameId, offererAccountId, request);

            Assert.False(result.Success);
            Assert.Equal("Гравцю, який робить пропозицію обміну, не вистачає коштів", result.Message);

            _mockGamesRepo.Verify(r => r.AddTradeOfferAsync(It.IsAny<TradeOffer>()), Times.Never);
        }

        [Fact]
        public async Task CreateTradeOfferAsync_WhenTradingUnownedCell_ReturnsError()
        {
            Guid gameId = Guid.NewGuid();
            Guid offererAccountId = Guid.NewGuid();
            Guid offereeId = Guid.NewGuid();

            var game = CreateTestGame(gameId, offererAccountId, offereeId);
            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var request = new CreateTradeOfferRequest
            {
                OffereePlayerId = offereeId,
                OffererMoneyProposition = 100,
                OffereeMoneyProposition = 0,
                OffererCellNumbers = new List<int> { 99 },
                OffereeCellNumbers = new List<int>()
            };

            var result = await _tradingService.CreateTradeOfferAsync(gameId, offererAccountId, request);

            Assert.False(result.Success);
            Assert.Equal("Ви намагаєтесь віддати клітину, якою не володієте", result.Message);
        }

        [Fact]
        public async Task CreateTradeOfferAsync_WhenValidData_CreatesOfferAndSavesToDb()
        {
            Guid gameId = Guid.NewGuid();
            Guid offererAccountId = Guid.NewGuid();
            Guid offereeId = Guid.NewGuid();

            var game = CreateTestGame(gameId, offererAccountId, offereeId);
            _mockGamesRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

            var request = new CreateTradeOfferRequest
            {
                OffereePlayerId = offereeId,
                OffererMoneyProposition = 500,
                OffereeMoneyProposition = 0,
                OffererCellNumbers = new List<int> { 5 }, 
                OffereeCellNumbers = new List<int> { 12 } 
            };

            var result = await _tradingService.CreateTradeOfferAsync(gameId, offererAccountId, request);

            Assert.True(result.Success);
            Assert.Equal("Пропозицію обміну успішно створено", result.Message);
            Assert.NotNull(result.Data);

            _mockGamesRepo.Verify(r => r.AddTradeOfferAsync(It.IsAny<TradeOffer>()), Times.Once);
            _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        private Game CreateTestGame(Guid gameId, Guid offererAccountId, Guid offereeId)
        {
            var turnState = new TurnState(Guid.NewGuid(), gameId);
            turnState.SetCurrentPlayerIndex(1);

            var offerer = new Player(Guid.NewGuid(), offererAccountId, gameId, null, "Offerer", 1);

            var offeree = new Player(offereeId, Guid.NewGuid(), gameId, null, "Offeree", 2);

            var cell5 = new CompanyCell(Guid.NewGuid(), Guid.NewGuid(), 5, "Cell_5", 100, 10);
            var cell12 = new CompanyCell(Guid.NewGuid(), Guid.NewGuid(), 12, "Cell_12", 100, 10);

            cell5.ChangeOwner(offerer);
            cell12.ChangeOwner(offeree);

            offerer.OwnedCells.Add(cell5);
            offeree.OwnedCells.Add(cell12);

            var cells = new List<Cell>();
            for (int i = 0; i < 40; i++)
            {
                if (i == 5) cells.Add(cell5);
                else if (i == 12) cells.Add(cell12);
                else cells.Add(new StartCell(Guid.NewGuid(), Guid.NewGuid(), i, $"DummyCell_{i}")); 
            }

            var board = new GameBoard(Guid.NewGuid(), gameId, cells, new List<Monopoly.Core.Models.Game.Monopoly>());

            return new Game(gameId, Guid.NewGuid(), new Room(), board, new List<Player> { offerer, offeree }, turnState);
        }
    }
}
