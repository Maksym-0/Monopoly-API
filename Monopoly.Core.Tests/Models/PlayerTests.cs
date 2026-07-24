using Monopoly.Core.Models.Game;

namespace Monopoly.Core.Tests.Models
{
    public class PlayerTests
    {
        [Fact]
        public void ApplyToBalance_AddingMoney_IncreasesBalanceAndReturnsTrue()
        {
            Player player = CreateTestPlayer();
            int initialBalance = player.Balance;

            bool result = player.ApplyToBalance(500);

            Assert.True(result);
            Assert.Equal(initialBalance +  500, player.Balance);
        }

        [Fact]
        public void ApplyToBalance_RemovingValidAmount_DecreasesBalanceAndReturnsTrue()
        {
            Player player = CreateTestPlayer();
            int initialBalance = player.Balance;

            bool result = player.ApplyToBalance(-1000);

            Assert.True(result);
            Assert.Equal(initialBalance - 1000, player.Balance);
        }

        [Fact]
        public void ApplyToBalance_RemovingMoreThanBalance_ReturnsFalseAndDoesNotChangeBalance()
        {
            Player player = CreateTestPlayer();
            int initialBalance = player.Balance;

            bool result = player.ApplyToBalance(-100000);

            Assert.False(result);
            Assert.Equal(initialBalance, player.Balance);
        }

        [Fact]
        public void Imprison_ChangesStateToPrisonerAndSetsLocation()
        {
            Player player = CreateTestPlayer();
            player.RollDices();

            player.Imprison();

            Assert.True(player.IsPrisoner);
            Assert.Equal(11, player.Location);
            Assert.Equal(3, player.CantAction);
            Assert.Equal(0, player.Dices.CountOfDubles);
        }

        [Fact]
        public void LeavePrison_WhenNotPrisoner_ThrowsException()
        {
            Player player = CreateTestPlayer();

            var exception = Assert.Throws<Exception>(() => player.LeavePrison());
            Assert.Equal("Гравець не є ув'язненим", exception.Message);
        }

        [Fact]
        public void LeavePrison_WhenPrisoner_ChangesStateAndCantActionToZero()
        {
            Player player = CreateTestPlayer();
            player.RollDices();
            player.Imprison();

            player.LeavePrison();

            Assert.False(player.IsPrisoner);
            Assert.Equal(0, player.CantAction);
        }

        [Fact]
        public void PayToLeavePrison_WhenNotPrisoner_ThrowsException()
        {
            Player player = CreateTestPlayer();

            var exception = Assert.Throws<Exception>(() => player.PayToLeavePrison(200));
            Assert.Equal("Гравець не є ув'язненим", exception.Message);
        }

        [Fact]
        public void PayToLeavePrison_WhenPrisonerHasMoney_DecreasesBalanceAndReturnsTrue()
        {
            Player player = CreateTestPlayer();
            int initialBalance = player.Balance;
            player.RollDices();
            player.Imprison();

            bool result = player.PayToLeavePrison(200);

            Assert.True(result);
            Assert.Equal(initialBalance - 200, player.Balance);
        }

        [Fact]
        public void PayToLeavePrison_WhenPrisonerHasNoMoney_ReturnsFalseAndKeepsBalance()
        {
            Player player = CreateTestPlayer();
            player.ApplyToBalance(-player.Balance); 
            player.RollDices();
            player.Imprison();
            int balanceBeforePay = player.Balance;

            bool result = player.PayToLeavePrison(200);

            Assert.False(result);
            Assert.Equal(balanceBeforePay, player.Balance);
        }

        private Player CreateTestPlayer()
        {
            return new Player(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, "TestPlayer", 1);
        }
    }
}
