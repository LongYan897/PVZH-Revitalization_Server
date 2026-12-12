using PVZH_Server.DTOs;

namespace PVZH_Server.Models;
public class Room
{
    public required string Id { get; set; }
    public required (string Id, MatchInfo Info) player1 { get; set; }
    public required (string Id, MatchInfo Info) player2 { get; set; }
    public (string Id, MatchInfo Info) GetOpponent(string playerId)
    {
        if (player1.Id == playerId) return player2;
        if (player2.Id == playerId) return player1;
        throw new Exception("Player not in room");
    }
}
