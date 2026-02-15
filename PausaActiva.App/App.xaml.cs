using System;
using System.Threading;
using System.Windows;
using PausaActiva.App.Services;

namespace PausaActiva.App;

public partial class App : Application
{
    private static Mutex? _mutex;
    private const string MutexName = "Global\\PausaActivaAppMutex";
    
    public static Services.PauseScheduler? Scheduler { get; private set; }

    public App()
    {
        EarlyLogger.Log("========================================");
        EarlyLogger.Log("App constructor iniciado");
        
        // Capturar excepciones no manejadas
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            EarlyLogger.LogException("UnhandledException", e.ExceptionObject as Exception);
        };
        
        DispatcherUnhandledException += (s, e) =>
        {
            EarlyLogger.LogException("DispatcherUnhandledException", e.Exception);
            e.Handled = true; // Prevenir crash
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        EarlyLogger.Log("OnStartup iniciado");
        
        try
        {
            bool createdNew;
            _mutex = new Mutex(true, MutexName, out createdNew);
            
            EarlyLogger.Log($"Mutex creado: {createdNew}");

            if (!createdNew)
            {
                EarlyLogger.Log("App ya está corriendo - cerrando");
                MessageBox.Show(
                    "La aplicación ya está en ejecución.",
                    "Pausa Activa",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                Shutdown();
                return;
            }

            EarlyLogger.Log("Creando PauseScheduler...");
            Scheduler = new Services.PauseScheduler();
            EarlyLogger.Log("PauseScheduler creado");
            
            // 👇 NUEVO: Monitorear kill del proceso
            ProcessMonitor.Start();
            ProcessMonitor.OnProcessKilled += () =>
            {
                EarlyLogger.Log("ProcessMonitor detectó kill - guardando estado");
                Scheduler?.Shutdown();
            };

            base.OnStartup(e);
            EarlyLogger.Log("base.OnStartup completado");
            
            EarlyLogger.Log("Creando MainWindow...");
            MainWindow = new MainWindow();
            EarlyLogger.Log("MainWindow creada");
            
            EarlyLogger.Log("Mostrando MainWindow...");
            MainWindow.Show();
            EarlyLogger.Log("MainWindow mostrada");
        }
        catch (Exception ex)
        {
            EarlyLogger.LogException("OnStartup", ex);
            MessageBox.Show($"Error fatal al iniciar:\n{ex.Message}\n\nRevisa el log en %TEMP%", 
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        EarlyLogger.Log("OnExit llamado");
        
        try
        {
            Scheduler?.Shutdown();
            _mutex?.ReleaseMutex();
            _mutex?.Dispose();
            
            EarlyLogger.Log("Shutdown completado");
        }
        catch (Exception ex)
        {
            EarlyLogger.LogException("OnExit", ex);
        }
        
        base.OnExit(e);
    }
}