using Microsoft.Extensions.Configuration;
using Monopoly.Application.Services;
using Monopoly.Core.Interfaces.Repositories;
using Monopoly.Core.Interfaces.UnitsOfWork;
using Monopoly.Core.Models.Account;
using Monopoly.Core.Models.Room;
using Moq;

namespace Monopoly.Application.Tests.Services
{
    public class AccountServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IAccountsRepository> _mockAccountsRepo;
        private readonly Mock<IConfiguration> _mockConfig;
        private readonly AccountService _accountService;

        public AccountServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockAccountsRepo = new Mock<IAccountsRepository>();
            _mockConfig = new Mock<IConfiguration>();

            _mockUnitOfWork.Setup(u => u.Accounts).Returns(_mockAccountsRepo.Object);

            _accountService = new AccountService(_mockUnitOfWork.Object, _mockConfig.Object);
        }

        [Fact]
        public async Task RegisterAsync_WhenAccountAlreadyExists_ReturnsErrorAndDoesNotSave()
        {
            string testName = "ExistingUser";
            var existingAccount = new Account(Guid.NewGuid(), testName, "oldPassword");

            _mockAccountsRepo
                .Setup(repo => repo.GetByNameAsync(testName))
                .ReturnsAsync(existingAccount);
            var result = await _accountService.RegisterAsync(testName, "newPassword123");

            Assert.False(result.Success);
            Assert.Equal("Акаунт із цим ім'ям вже зареєстровано", result.Message);
            Assert.Null(result.Data);

            _mockAccountsRepo.Verify(repo => repo.AddAsync(It.IsAny<Account>()), Times.Never);
            _mockUnitOfWork.Verify(uow => uow.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task RegisterAsync_WhenValidData_SavesToDatabaseAndReturnsSuccess()
        {
            string testName = "NewUser";

            _mockAccountsRepo
                .Setup(repo => repo.GetByNameAsync(testName))
                .ReturnsAsync((Account?)null);
            var result = await _accountService.RegisterAsync(testName, "password123");

            Assert.True(result.Success);
            Assert.Equal("Акаунт створено", result.Message);
            Assert.NotNull(result.Data);
            Assert.Equal(testName, result.Data.Name);

            _mockAccountsRepo.Verify(repo => repo.AddAsync(It.IsAny<Account>()), Times.Once);
            _mockUnitOfWork.Verify(uow => uow.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task LoginAsync_WhenAccountNotFound_ReturnsError()
        {
            _mockAccountsRepo
                .Setup(repo => repo.GetByNameAsync("UnknownUser"))
                .ReturnsAsync((Account?)null);

            var result = await _accountService.LoginAsync("UnknownUser", "anyPassword");

            Assert.False(result.Success);
            Assert.Equal("Акаунт із цим ім'ям не знайдено", result.Message);
        }

        [Fact]
        public async Task LoginAsync_WhenWrongPassword_ReturnsError()
        {
            var existingAccount = new Account(Guid.NewGuid(), "Ostap", "CorrectPassword");
            _mockAccountsRepo
                .Setup(repo => repo.GetByNameAsync("Ostap"))
                .ReturnsAsync(existingAccount);

            var result = await _accountService.LoginAsync("Ostap", "WrongPassword");

            Assert.False(result.Success);
            Assert.Equal("Введено неправильний пароль", result.Message);
        }

        [Fact]
        public async Task LoginAsync_WhenValidCredentials_ReturnsSuccessAndJwtToken()
        {
            var accountId = Guid.NewGuid();
            var existingAccount = new Account(accountId, "Ostap", "CorrectPassword");

            _mockAccountsRepo
                .Setup(repo => repo.GetByNameAsync("Ostap"))
                .ReturnsAsync(existingAccount);

            _mockConfig
                .Setup(config => config["JwtSettings:SecretKey"])
                .Returns("ThisIsAVeryLongSecretKeyForTestingPurposes123456789!");

            var result = await _accountService.LoginAsync("Ostap", "CorrectPassword");

            Assert.True(result.Success);
            Assert.Equal("Вхід до облікового запису завершено", result.Message);
            Assert.NotNull(result.Data);
            Assert.Equal(accountId, result.Data.Account.Id);
            Assert.NotNull(result.Data.Token);
        }

        [Fact]
        public async Task DeleteAsync_WhenPlayerIsInRoom_ReturnsError()
        {
            var accountId = Guid.NewGuid();
            var existingAccount = new Account(accountId, "Ostap", "MyPassword");

            var mockRoomsRepo = new Mock<IRoomsRepository>();
            _mockUnitOfWork.Setup(u => u.Rooms).Returns(mockRoomsRepo.Object);

            _mockAccountsRepo
                .Setup(repo => repo.GetByNameAsync("Ostap"))
                .ReturnsAsync(existingAccount);

            var playerInRoom = new PlayerInRoom();
            mockRoomsRepo
                .Setup(repo => repo.GetPlayerByAccountIdAsync(accountId))
                .ReturnsAsync(playerInRoom);

            var result = await _accountService.DeleteAsync("Ostap", "MyPassword");

            Assert.False(result.Success);
            Assert.Equal("Неможливо видалити акаунт до завершення ігрової сесії", result.Message);

            _mockAccountsRepo.Verify(repo => repo.DeleteByIdAsync(It.IsAny<Guid>()), Times.Never);
            _mockUnitOfWork.Verify(uow => uow.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task DeleteAsync_WhenValid_DeletesAccountAndReturnsSuccess()
        {
            var accountId = Guid.NewGuid();
            var existingAccount = new Account(accountId, "Ostap", "MyPassword");

            var mockRoomsRepo = new Mock<IRoomsRepository>();
            _mockUnitOfWork.Setup(u => u.Rooms).Returns(mockRoomsRepo.Object);

            _mockAccountsRepo
                .Setup(repo => repo.GetByNameAsync("Ostap"))
                .ReturnsAsync(existingAccount);

            mockRoomsRepo
                .Setup(repo => repo.GetPlayerByAccountIdAsync(accountId))
                .ReturnsAsync((PlayerInRoom?)null);

            var result = await _accountService.DeleteAsync("Ostap", "MyPassword");

            Assert.True(result.Success);
            Assert.Equal("Видалення акаунту завершено", result.Message);
            Assert.True(result.Data.IsDeleted);

            _mockAccountsRepo.Verify(repo => repo.DeleteByIdAsync(accountId), Times.Once);
            _mockUnitOfWork.Verify(uow => uow.SaveChangesAsync(), Times.Once);
        }
    }
}
