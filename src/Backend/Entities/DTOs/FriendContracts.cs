namespace Entities.DTOs;

public class SendFriendRequestDto
{
    public Guid ReceiverId { get; set; }
}

public class RespondFriendRequestDto
{
    public int RequestId { get; set; }
    public bool Accept { get; set; }
}

public class FriendDto
{
    public Guid FriendId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public int Level { get; set; }
    public int Elo { get; set; }
}
