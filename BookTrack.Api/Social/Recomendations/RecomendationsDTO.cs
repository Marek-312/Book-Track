namespace Recomendations;

public class RecomendationsDTO
{
    public string? FriendId { get; set; }
    public string? Username { get; set; }
    public string? BookId { get; set; }
    public string? BookTitle { get; set; }
    public string? ActivityType { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
}
