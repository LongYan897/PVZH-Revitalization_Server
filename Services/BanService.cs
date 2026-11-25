using PVZH_Server.Models;
using PVZH_Server.Repositories;

namespace PVZH_Server.Services;

public interface IBanService
{
    Task RemoveOutTimeCheaters();
    Task BanPlayer(string playerName,int time = -1);
    Task UnbanPlayer(string playerName);

}
public class BanService : IBanService
{
    private readonly IPlayerRepository _playerRepository;
    public BanService(IPlayerRepository playerRepository)
    {
        _playerRepository = playerRepository;
    }
    public async Task BanPlayer(string playerName,int time = -1)
    {
        var player = await _playerRepository.GetPlayerByNameAsync(playerName);
        if (player == null) return;
        if (await _playerRepository.IsCheaterByName(playerName)) return;
        await _playerRepository.BanPlayer(player.PlayerID, player.DisplayName,time);
    }

    public async Task RemoveOutTimeCheaters()
    {
        await _playerRepository.RemoveOutTimeCheaters();
    }

    public async Task UnbanPlayer(string playerName)
    {
        if (!await _playerRepository.IsCheaterByName(playerName))
            return;
        await _playerRepository.UnbanPlayer(playerName);
    }
}
