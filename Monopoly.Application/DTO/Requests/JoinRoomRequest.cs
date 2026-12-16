namespace Monopoly.Application.DTO.Requests
{
    public class JoinRoomRequest
    {
        public Guid RoomId { get; set; }
        public string? Password { get; set; }
    }
}
