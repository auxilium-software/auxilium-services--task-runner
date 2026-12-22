using AuxiliumSoftware.AuxiliumServices.Common.DataTransferObjects;
using AuxiliumSoftware.AuxiliumServices.Common.Services;
using AuxiliumSoftware.AuxiliumServices.Common.Superclasses;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AuxiliumSoftware.AuxiliumServices.TaskRunner.BackgroundServices
{
    public sealed class CaseDeletionWorker : CronBackgroundService
    {
        private const string Schedule = "7 * * * *"; // hourly, off the hour so it doesn't land on top of the metrics workers

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<CaseDeletionWorker> _logger;

        public CaseDeletionWorker(IServiceScopeFactory scopeFactory, ILogger<CaseDeletionWorker> logger)
            : base(Schedule, TimeZoneInfo.Utc, logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task DoWorkAsync(CancellationToken stoppingToken)
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            ICaseDeletionService caseDeletionService = scope.ServiceProvider.GetRequiredService<ICaseDeletionService>();

            List<CaseDeletionResultDTO> deleted = await caseDeletionService.ExecuteDueAsync(DateTime.UtcNow, stoppingToken);

            if (deleted.Count > 0)
            {
                _logger.LogInformation("Permanently deleted {Count} case(s) whose grace period had ended", deleted.Count);
            }
        }
    }
}
