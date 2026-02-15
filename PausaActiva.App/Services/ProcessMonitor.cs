using System;
using System.Runtime.InteropServices;
using System.Windows;

namespace PausaActiva.App.Services
{
    public static class ProcessMonitor
    {
        private delegate bool ConsoleEventDelegate(int eventType);
        private static ConsoleEventDelegate? handler;

        [DllImport("Kernel32")]
        private static extern bool SetConsoleCtrlHandler(ConsoleEventDelegate handler, bool add);

        private const int CTRL_CLOSE_EVENT = 2;
        private const int CTRL_LOGOFF_EVENT = 5;
        private const int CTRL_SHUTDOWN_EVENT = 6;

        public static event Action? OnProcessKilled;

        public static void Start()
        {
            EarlyLogger.Log("ProcessMonitor iniciado");
            
            handler = new ConsoleEventDelegate(ConsoleEventCallback);
            SetConsoleCtrlHandler(handler, true);
            
            // También monitorear cierre de aplicación
            Application.Current.Exit += (s, e) =>
            {
                EarlyLogger.Log("Application.Exit disparado");
            };
        }

        private static bool ConsoleEventCallback(int eventType)
        {
            EarlyLogger.Log($"ConsoleEvent recibido: {eventType}");
            
            if (eventType == CTRL_CLOSE_EVENT || 
                eventType == CTRL_LOGOFF_EVENT || 
                eventType == CTRL_SHUTDOWN_EVENT)
            {
                EarlyLogger.Log("Proceso siendo terminado - guardando estado");
                OnProcessKilled?.Invoke();
                
                // Dar tiempo para guardar
                System.Threading.Thread.Sleep(500);
            }
            
            return false;
        }
    }
}