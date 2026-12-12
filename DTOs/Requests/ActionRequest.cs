namespace PVZH_Server.DTOs;

public record ActionRequest(ActionType Action,ActionStack? Stack);
public record ActionStack(int MainId);
public record PlayStack(int CardId,int? TargetId) : ActionStack(CardId);
public record ChooseStack(int TargetId) : ActionStack(TargetId);
public record SkipStack() : ActionStack(-1);
public enum ActionType
{
    Play = 0,
    Choose = 1,
    Skip = 2
}