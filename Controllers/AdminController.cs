using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PVZH_Server.Services;
using System.Net;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PVZH_Server.Controllers;
/// <summary>
/// 检查是否为本地请求属性
/// </summary>
public class RequireLocalPortAttribute : ActionFilterAttribute
{
    private readonly int _port;

    public RequireLocalPortAttribute(int port)
    {
        _port = port;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var httpContext = context.HttpContext;

        var isCorrectPort = httpContext.Connection.LocalPort == _port;

        var ip = httpContext.Connection.RemoteIpAddress;
        var isLocalIp = ip != null && System.Net.IPAddress.IsLoopback(ip);

        if (!isCorrectPort || !isLocalIp)
        {
            context.Result = new NotFoundResult();
        }

        base.OnActionExecuting(context);
    }
}
/// <summary>
/// 管理员专用的请求命令
/// </summary>
[ApiController]
[Route("api/[controller]")]
[RequireLocalPort(5001)]
public class AdminController : ControllerBase
{
    private readonly IBanService _banService;
    public AdminController(IBanService banService)
    {
        _banService = banService;
    }
    private bool IsLocalPost()
    {
        var ip = HttpContext.Connection.RemoteIpAddress;
        return ip != null && IPAddress.IsLoopback(ip);
    }
    public record BanRequest(string PlayerName, int Time);
    public record UnbanRequest(string PlayerName);

    [AllowAnonymous]
    [HttpPost("ban")]
    public async Task<IActionResult> BanPlayer([FromBody] BanRequest request)
    {
        if (!IsLocalPost())
            return NotFound();
        await _banService.BanPlayer(request.PlayerName, request.Time);
        return Ok();
    }
    [AllowAnonymous]
    [HttpPost("unban")]
    public async Task<IActionResult> UnbanPlayer([FromBody] UnbanRequest request)
    {
        if (!IsLocalPost())
            return NotFound();
        await _banService.UnbanPlayer(request.PlayerName);
        return Ok();
    }
}
