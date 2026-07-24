using Monopoly.Core.Models.Game;
using Monopoly.Core.Models.Game.Cells;

namespace Monopoly.Core.Tests.Models
{
    public class MonopolyTests
    {
        [Fact]
        public void CheckAndApplyMonopoly_WhenAllCellsOwnedBySamePlayer_ReturnsTrueAndUpdatesRent()
        {
            var monopoly = CreateTestMonopoly();
            var player = CreateTestPlayer("Testplayer");

            var cell1 = CreateTestCompanyCell(1);
            var cell2 = CreateTestCompanyCell(3);

            monopoly.Cells.Add(cell1);
            monopoly.Cells.Add(cell2);

            cell1.SetMonopoly(monopoly);
            cell2.SetMonopoly(monopoly);

            cell1.ChangeOwner(player);
            cell2.ChangeOwner(player);

            bool result = monopoly.CheckAndApplyMonopoly();

            Assert.True(result);
            Assert.True(monopoly.IsMonopoly);

            Assert.Equal(Constants.CellBaseMonopolyRents[1], cell1.Rent);
            Assert.Equal(Constants.CellBaseMonopolyRents[3], cell2.Rent);
        }

        [Fact]
        public void CheckAndApplyMonopoly_WhenCellsListIsEmpty_ReturnsFalse()
        {
            var monopoly = CreateTestMonopoly();

            bool result = monopoly.CheckAndApplyMonopoly();

            Assert.False(result);
            Assert.False(monopoly.IsMonopoly);
        }

        [Fact]
        public void CheckAndApplyMonopoly_WhenOneCellHasNoOwner_ReturnsFalseAndSetsStartRent()
        {
            var monopoly = CreateTestMonopoly();
            var player = CreateTestPlayer("Maksym");
            var cell1 = CreateTestCompanyCell(1);
            var cell3 = CreateTestCompanyCell(3);

            monopoly.Cells.Add(cell1);
            monopoly.Cells.Add(cell3);
            cell1.SetMonopoly(monopoly);
            cell3.SetMonopoly(monopoly);

            cell1.ChangeOwner(player);

            bool result = monopoly.CheckAndApplyMonopoly();

            Assert.False(result);
            Assert.False(monopoly.IsMonopoly);
            Assert.Equal(Constants.CellStartRents[1], cell1.Rent);
        }

        [Fact]
        public void CheckAndApplyMonopoly_WhenCellsOwnedByDifferentPlayers_ReturnsFalseAndSetsStartRent()
        {
            var monopoly = CreateTestMonopoly();
            var player1 = CreateTestPlayer("Maksym");
            var player2 = CreateTestPlayer("Ivan");
            var cell1 = CreateTestCompanyCell(1);
            var cell3 = CreateTestCompanyCell(3);

            monopoly.Cells.Add(cell1);
            monopoly.Cells.Add(cell3);
            cell1.SetMonopoly(monopoly);
            cell3.SetMonopoly(monopoly);

            cell1.ChangeOwner(player1);
            cell3.ChangeOwner(player2);

            bool result = monopoly.CheckAndApplyMonopoly();

            Assert.False(result);
            Assert.False(monopoly.IsMonopoly);
            Assert.Equal(Constants.CellStartRents[1], cell1.Rent);
        }

        private Core.Models.Game.Monopoly CreateTestMonopoly()
        {
            return new Core.Models.Game.Monopoly(Guid.NewGuid(), Guid.NewGuid(), 1);
        }

        private Player CreateTestPlayer(string name)
        {
            return new Player(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, name, 1);
        }

        private CompanyCell CreateTestCompanyCell(int number)
        {
            return new CompanyCell(Guid.NewGuid(), Guid.NewGuid(), number, $"Cell_{number}", 100, 10);
        }
    }
}
