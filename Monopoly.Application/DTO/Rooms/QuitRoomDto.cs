using Monopoly.Application.DTO.Games;

namespace Monopoly.Application.DTO.Rooms
{
    public class QuitRoomDto
    {
        public bool IsRoomDeleted { get; set; }
       
        public string? PlayerName { get; set; }
        public PlayerDto? Winner { get; set; }
        
        public int? RemainingPlayers { get; set; }

        public RoomDto? RoomDto { get; set; }
    }
}
