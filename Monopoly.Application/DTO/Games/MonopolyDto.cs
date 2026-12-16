using CoreMonopoly = Monopoly.Core.Models.Game.Monopoly;

namespace Monopoly.Application.DTO.Games
{
    public class MonopolyDto
    {
        public int Index { get; set; }
        public string Type { get; set; }

        public bool IsMonopoly { get; set; }

        public MonopolyDto(CoreMonopoly monopoly)
        {
            Index = monopoly.Index;
            Type = monopoly.Type;
            IsMonopoly = monopoly.IsMonopoly;
        }
        public MonopolyDto() { }
    }
}
