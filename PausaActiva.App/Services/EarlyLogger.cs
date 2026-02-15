using System;
using System.IO;

namespace PausaActiva.App.Services
{
    public static class EarlyLogger
    {
        private static readonly string LogPath;
        
        static EarlyLogger()
        {
            // Usar TEMP para evitar problemas de permisos
            LogPath = Path.Combine(Path.GetTempPath(), "PausaActiva_Debug.log");
            
            // Limpiar log viejo al iniciar
            try 
            { 
                if (File.Exists(LogPath))
                    File.Delete(LogPath);
            } 
            catch { }
        }
        
        public static void Log(string message)
        {
            try
            {
                string logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}";
                File.AppendAllText(LogPath, logMessage + Environment.NewLine);
            }
            catch (Exception ex)
            {
                // Último recurso: escribir en consola
                Console.WriteLine($"LOG ERROR: {ex.Message}");
                Console.WriteLine(message);
            }
        }
        
        public static void LogException(string context, Exception ex)
        {
            Log($"❌ EXCEPTION in {context}:");
            Log($"   Message: {ex.Message}");
            Log($"   Type: {ex.GetType().Name}");
            Log($"   Stack: {ex.StackTrace}");
        }
        
        public static void OpenLog()
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = LogPath,
                    UseShellExecute = true
                });
            }
            catch { }
        }
    }
}