namespace PVZH_Server.Models;
public class MatchInfo
{
    public required string DisplayName { get; set; }
    public required int Score { get; set; }
    public required string ConnectionId { get; set; }
    public required Camp Camp { get; set; }
}
