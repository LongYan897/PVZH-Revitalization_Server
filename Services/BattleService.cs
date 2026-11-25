using Microsoft.AspNetCore.SignalR;
using PVZH_Server.Models;
using System.Collections.Concurrent;

namespace PVZH_Server.Services;
public interface IBattleService
{
    Task AddRoom(string roomId, string player1Id, string player2Id, MatchInfo player1, MatchInfo player2);
    Task RemoveRoom(string roomId);
    Task<Room?> GetRoom(string playerId);
}
public class BattleService : IBattleService
{
    private readonly List<Room> _rooms
        = new List<Room>();
    public Task AddRoom(string roomId, string player1Id, string player2Id, MatchInfo player1, MatchInfo player2)
    {
        _rooms.Add(new Room()
        {
            Id = roomId,
            player1 = (player1Id, player1),
            player2 = (player2Id, player2)
        });
        return Task.CompletedTask;
    }

    public Task<Room?> GetRoom(string playerId)
    {
        var room = _rooms.FirstOrDefault(r => r.player2.Id == playerId || r.player1.Id == playerId);
        return Task.FromResult<Room?>(room??null);
    }

    public Task RemoveRoom(string roomId)
    {
        var room = _rooms.FirstOrDefault(r => r.Id == roomId);
        if (room != null)
        {
            _rooms.Remove(room);
        }
        return Task.CompletedTask;
    }
}