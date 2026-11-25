using PVZH_Server.DTOs;

namespace PVZH_Server.Models;
public enum Turn
{
    ZombieUnit,
    Plant,
    ZombieBag,
    Battle
}
public class Room
{
    public required string Id { get; set; }
    public required (string Id, MatchInfo Info) player1 { get; set; }
    public required (string Id, MatchInfo Info) player2 { get; set; }
    private Turn CurrentTurn = Turn.Battle;
    public (string Id, MatchInfo Info) GetOpponent(string playerId)
    {
        if (player1.Id == playerId) return player2;
        if (player2.Id == playerId) return player1;
        throw new Exception("Player not in room");
    }
    public async Task ConductAction(ActionRequest request,string playerId)
    {
        ActionStack? stack = request.Action switch{
            ActionType.Play => request.Stack as PlayStack,
            ActionType.Choose => request.Stack as ChooseStack,
            ActionType.Skip => null,
            _ => throw new Exception("Invalid action type")
        };
        if (stack == null)
        {

        }
    }
}
