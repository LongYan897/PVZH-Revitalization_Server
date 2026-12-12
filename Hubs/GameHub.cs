using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using PVZH_Server.DTOs;
using PVZH_Server.Models;
using PVZH_Server.Services;
using System.Security.Claims;

namespace PVZH_Server.Hubs;

/// <summary>
/// <br>玩家实现非战斗操作的主体类</br>
/// <br>必须携带服务端发放的token访问</br>
/// <br>token有效期为30天，30天后需要重新登录获取token</br>
/// </summary>
[Authorize]
public class GameHub : Hub
{
    private readonly IPlayerService _playerService;
    private readonly IMatchService _matchService;
    private readonly IBattleService _battleService;
    public GameHub(IPlayerService playerService, IMatchService matchService,IBattleService battleService)
    {
        _playerService = playerService;
        _matchService = matchService;
        _battleService = battleService;
    }
    private string UserId => Context.UserIdentifier ?? "";
    private string UserName => Context.User?.FindFirst(ClaimTypes.Name)?.Value ?? "未知玩家";
    /// <summary>
    /// 发送好友请求
    /// </summary>
    /// <param name="request">请求体</param>
    /// <returns></returns>
    public async Task<FriendRMessage> SendFriendRequest(FriendRequest request)
    {
        Console.WriteLine($"正在发送请求 {request.FriendName}");
        var message = await _playerService.SendFriendRequest(UserId, request);
        if (message.Code == PlayerCode.Success) await Clients.User(message.FriendId??"").SendAsync("CheckFriendRequest");
        return new FriendRMessage()
        { Code = message.Code, FriendId = null };
    }
    /// <summary>
    /// 获取所有待处理的好友请求
    /// </summary>
    /// <returns></returns>
    public async Task<CheckFRMessages> GetFriendRequest()
    {
        Console.WriteLine($"正在获取好友请求，请求者{UserName}");
        return await _playerService.CheckFriendRequest(UserId);
    }
    /// <summary>
    /// 处理一个好友请求
    /// </summary>
    /// <param name="request">请求体</param>
    /// <returns></returns>
    public async Task<FRProcessMessage> ApproveFriendRequest(ApproveFRRequest request)
    {
        Console.WriteLine($"正在处理请求，请求对象{request.FriendName}, 请求者{UserName}");
        var frpm = await _playerService.ProcessFRMessage(UserId,request);
        if (frpm.RequestResult == FRCode.Accept) 
            await Clients.User(frpm.FriendId??"").SendAsync("ApproveFriendRequest",true);
        else await Clients.User(frpm.FriendId ?? "").SendAsync("ApproveFriendRequest", false);
        Console.WriteLine($"请求处理完毕，请求码{frpm.Code}，结果{frpm.RequestResult}");
        return new FRProcessMessage()
        {
            Code = frpm.Code,
            FriendId = null,
            RequestResult = frpm.RequestResult
        };
    }
    /// <summary>
    /// 获取玩家所有的好友关系
    /// </summary>
    /// <returns></returns>
    public async Task<RelationMessages> GetRelation() {
        Console.WriteLine($"玩家{UserName}请求查看关系");
        return await _playerService.GetRelationAsync(UserId); 
    } 
    /// <summary>
    /// <br>获取段位内容</br>
    /// <br>当查询排行榜时只会查对应页数的信息，限制为50人/页</br>
    /// </summary>
    /// <param name="request"></param>
    /// <returns></returns>
    public async Task<RankMessage> GetRank(RankRequest request)
    {
        Console.WriteLine($"玩家{UserName}请求查看排行榜");
        return await _playerService.GetRank(UserId, request);
    }
    /// <summary>
    /// 向好友发送消息
    /// </summary>
    /// <param name="request">请求体</param>
    /// <returns></returns>
    public async Task<FriendMessage> SendMessage(FriendMessageRequest request)
    {
        Console.WriteLine($"玩家{UserName}请求发送消息给{request.FriendName}");
        var result = await _playerService.SendMessage(UserId, request);
        if (result.Code == PlayerCode.Success)
        {
            await Clients.User(result.FriendId ?? "")
                .SendAsync("ReceiveMessage",request.Message, UserName);
        }
        return new FriendMessage()
        { Code = result.Code, FriendId = null };
    }
    /// <summary>
    /// 加入匹配
    /// </summary>
    /// <param name="request">请求体</param>
    /// <returns></returns>
    public async Task JoinMatch(MatchRequest request)
    {
        try
        {
            Console.WriteLine($"用户{UserName}尝试加入匹配，匹配模式：{request.Mode}");
            if (await _matchService.IsInQueue(UserId))
            {
                await _matchService.LeaveQueue(UserId);
            }
            if (await _battleService.GetRoom(UserId) != null)
            {
                Console.WriteLine($"{UserName} 已经加入对局");
                return;
            }
            var rank = await _playerService.GetRank(UserId,
                new RankRequest()
                {
                    Mode = request.Mode,
                    Type = CheckRankType.Person,
                    Page = null
                });
            await _matchService.JoinQueue(
                (int)request.Mode,
                new Models.MatchInfo()
                {
                    DisplayName = UserName,
                    Score = rank.Score.TryGetValue(UserId, out var score) ? score : 0,
                    ConnectionId = Context.ConnectionId,
                    Camp = request.Camp
                }
                , UserId);
            Console.WriteLine($"请求处理完毕，加入队列？：{await _matchService.IsInQueue(UserId)}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"玩家{UserName}请求加入匹配时发生异常: {ex.Message}");
        }
    }
    /// <summary>
    /// 离开匹配
    /// </summary>
    /// <returns></returns>
    public async Task LeaveMatch()
    {
        await _matchService.LeaveQueue(UserId);
    }
    /// <summary>
    /// <br>获取好友发送的信息</br>
    /// <br>每个好友关系保留50条信息</br>
    /// <br>注意：获取的消息创建时间是UTC时间，请转时区</br>
    /// </summary>
    /// <param name="request">请求体</param>
    /// <returns></returns>
    public async Task<FMMessages> GetFriendMessages(GetFMRequest request)
    {
        return await _playerService.GetFMMessages(UserId,request);
    }
    /// <summary>
    /// 玩家在房间内时请求操作
    /// </summary>
    /// <param name="request">请求体</param>
    /// <returns></returns>
    public async Task SubmitAction(ActionRequest request)
    {
        var player = await _playerService.GetPlayerAsync(UserId);
        if (player == null) return;
        var room = await _battleService.GetRoom(UserId);
        if (room == null) return;
        Console.WriteLine($"玩家{UserName}操作：Action{request.Action},stack{request.Stack}");
        await Clients.User(room.GetOpponent(UserId).Id).SendAsync("ReceiveAction", request.Action,request.Stack);
    }
    /// <summary>
    /// 玩家退出游戏时运行
    /// </summary>
    /// <param name="exception">错误</param>
    /// <returns></returns>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        Console.WriteLine($"{UserName} 断线");
        await _matchService.LeaveQueue(UserId);
        Room? room = await _battleService.GetRoom(UserId);
        if (room != null)
        {
            await _battleService.RemoveRoom(room.Id);
            var opponent = room.GetOpponent(UserId);
            if (opponent.Id != null)
            {
                await Clients.Client(opponent.Info.ConnectionId).SendAsync("OpponentDisconnected");
            }
        }
        await base.OnDisconnectedAsync(exception);
    }
    /// <summary>
    /// <br>存储玩家基础信息<br/>
    /// 添加新的自定义卡组
    /// </summary>
    /// <param name="request">请求体</param>
    /// <returns></returns>
    public async Task<SaveMessage> Save(SaveRequest request)
    {
        return await _playerService.Save(UserId,request);
    }
    /// <summary>
    /// 删除卡组
    /// </summary>
    /// <param name="request">请求体</param>
    /// <returns></returns>
    public async Task<PlayerMessage> DeleteDeck(DeleteDeckRequest request) 
    {
        return await _playerService.DeleteDeck(UserId, request);
    }
}