using AuxiliumSoftware.AuxiliumServices.Common.Services;
using AuxiliumSoftware.AuxiliumServices.Common.Superclasses;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AuxiliumSoftware.AuxiliumServices.TaskRunner.BackgroundServices
{
    public sealed class AuxLfsSweepWorker : CronBackgroundService
    {
        private const string Schedule = "23 3 * * *"; // daily, overnight

        private static readonly TimeSpan MinimumAge = TimeSpan.FromHours(24);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AuxLfsSweepWorker> _logger;

        public AuxLfsSweepWorker(IServiceScopeFactory scopeFactory, ILogger<AuxLfsSweepWorker> logger)
            : base(Schedule, TimeZoneInfo.Utc, logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task DoWorkAsync(CancellationToken stoppingToken)
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            IFileDocumentService fileService = scope.ServiceProvider.GetRequiredService<IFileDocumentService>();

            int removed = await fileService.SweepOrphanedFileContentsAsync(MinimumAge, stoppingToken);

            if (removed > 0)
            {
                _logger.LogWarning("Removed {Count} orphaned file(s) from AuxLFS", removed);
            }
        }
    }
}
