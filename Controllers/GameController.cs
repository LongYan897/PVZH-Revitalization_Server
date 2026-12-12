using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Org.BouncyCastle.Bcpg.Sig;
using PVZH_Server.DTOs;
using PVZH_Server.Repositories;
using PVZH_Server.Services;
using System.Security.Claims;

namespace PVZH_Server.Controllers;

/// <summary>
/// <br>客户端初级api请求处理类</br>
/// <br>操作有限，登录后请用 GameHub </br>
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class GameController : ControllerBase
{
    private readonly IPlayerService _playerService;
    public GameController(IPlayerService playerService)
    {
        _playerService = playerService;
    }
    /// <summary>
    /// 注册玩家
    /// </summary>
    /// <param name="request">注册请求体</param>
    /// <returns></returns>
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] DTOs.RegisterRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.DisplayName) || string.IsNullOrWhiteSpace(request.DisplayName) ||
                string.IsNullOrWhiteSpace(request.Password) || string.IsNullOrEmpty(request.Password))
                return Ok(
                    new LoginMessage()
                    {
                        Code = LoginCode.RegisterNameCannotBeWhiteSpace,
                        DisplayName = request.DisplayName,
                        Token = null
                    }
                );
            var ip = HttpContext.Connection.RemoteIpAddress;
            return Ok(await _playerService.Register(request, ip?.MapToIPv4().ToString() ?? ""));
        }
        catch (Exception ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }
    /// <summary>
    /// 登录玩家
    /// </summary>
    /// <param name="request">登录请求体</param>
    /// <returns></returns>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] DTOs.LoginRequest request)
    {
        return Ok(await _playerService.LoginByName(request));
    }
    /// <summary>
    /// 获得玩家基础信息，只有名字和玩家拥有的钻石
    /// </summary>
    /// <returns></returns>
    [Authorize]
    [HttpGet("get/profile")]
    public async Task<IActionResult> GetProfile()
    {
        var playerId = User.FindFirst(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(playerId)) return Unauthorized();
        return Ok(await _playerService.GetPlayerAsync(playerId));
    }
}
