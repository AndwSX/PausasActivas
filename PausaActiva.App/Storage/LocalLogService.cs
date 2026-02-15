using System;
using System.IO;
using System.Text.Json;

namespace PausaActiva.App.Storage;

/// <summary>
/// Servicio para guardar registros locales de pausas activas
/// Útil para trazabilidad y cumplimiento de SST
/// </summary>
public class LocalLogService
{
    private readonly string _logFilePath;

    public LocalLogService(string? logFilePath = null)
    {
        // Si no se especifica ruta, usar la carpeta de la aplicación
        _logFilePath = logFilePath ?? Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, 
            "pausas.json"
        );
    }

    /// <summary>
    /// Guarda un registro de pausa activa con información del usuario y equipo
    /// </summary>
    public void SaveLog(object data)
    {
        try
        {
            // Serializar a JSON con formato legible
            var options = new JsonSerializerOptions 
            { 
                WriteIndented = true 
            };
            string json = JsonSerializer.Serialize(data, options);
            
            // Agregar al archivo (crear si no existe)
            File.AppendAllText(_logFilePath, json + ",\n");
        }
        catch (Exception ex)
        {
            // En producción, podrías registrar esto en un log de errores
            Console.WriteLine($"Error al guardar log: {ex.Message}");
        }
    }

    /// <summary>
    /// Crea un registro completo de pausa activa
    /// </summary>
    public void LogPauseActivity(string action, string? notes = null)
    {
        var logEntry = new
        {
            Fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            Usuario = Environment.UserName,
            Equipo = Environment.MachineName,
            Accion = action,
            Notas = notes
        };

        SaveLog(logEntry);
    }
}
