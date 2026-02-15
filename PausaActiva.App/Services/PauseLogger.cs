using System;
using System.IO;
using System.Text.Json;
using PausaActiva.App.Models;

namespace PausaActiva.App.Services
{
    public static class PauseLogger
    {
        private static string path = "pause_logs.json";

        public static void Save(PauseRecord record)
        {
            var json = JsonSerializer.Serialize(record);
            File.AppendAllText(path, json + Environment.NewLine);
        }
    }   
}
