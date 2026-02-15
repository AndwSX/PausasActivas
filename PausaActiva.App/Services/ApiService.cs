using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using PausaActiva.App.Models;

namespace PausaActiva.App.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private const string API_BASE_URL = "https://tu-api.com/api";
        
        public ApiService()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }
        
        public async Task<bool> SendPauseRecordAsync(PauseRecord record)
        {
            EarlyLogger.Log($"ApiService: Enviando registro de pausa - User: {record.UserName}, Postpones: {record.Postpones}");
            
            try
            {
                var json = JsonSerializer.Serialize(record, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
                
                EarlyLogger.Log($"ApiService: JSON a enviar: {json}");
                
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync($"{API_BASE_URL}/pause-records", content);
                
                if (response.IsSuccessStatusCode)
                {
                    EarlyLogger.Log($"ApiService: Envio exitoso - StatusCode: {response.StatusCode}");
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    EarlyLogger.Log($"ApiService: Error en envio - StatusCode: {response.StatusCode}, Body: {errorContent}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                EarlyLogger.LogException("ApiService.SendPauseRecordAsync", ex);
                return false;
            }
        }
    }
}