using Microsoft.AspNetCore.SignalR;

namespace PVZH_Server.Services;

public class CheaterCleaner : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<CheaterCleaner> _logger;
    public CheaterCleaner(IServiceScopeFactory scopeFactory,ILogger<CheaterCleaner> logger)
    {
        _serviceScopeFactory = scopeFactory;
        _logger = logger;
    }
    protected async override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("作弊者清理器已上线！");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var _banService = scope.ServiceProvider
                    .GetRequiredService<IBanService>();
                await _banService.RemoveOutTimeCheaters();
                await Task.Delay(TimeSpan.FromMinutes(1).Milliseconds, stoppingToken);
            }
            catch
            {
                await Task.Delay(TimeSpan.FromSeconds(5).Milliseconds, stoppingToken);
            }
        }
    }
}
