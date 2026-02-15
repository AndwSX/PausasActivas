using System.IO;
using System.Linq;
using System.Diagnostics;

namespace PausaActiva.Service;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;

                string watchdogPath = Path.Combine(baseDir, "PausaActiva.Watchdog.exe");
                string appPath = @"C:\PausaActiva\PausaActiva.App.exe";

                //  WATCHDOG
                var watchdogRunning = Process.GetProcessesByName("PausaActiva.Watchdog");

                if (!watchdogRunning.Any() && File.Exists(watchdogPath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = watchdogPath,
                        UseShellExecute = true,
                        CreateNoWindow = true
                    });

                    _logger.LogInformation("Watchdog iniciado");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en ciclo del servicio");
            }

            await Task.Delay(10000, stoppingToken);
        }
    }
}