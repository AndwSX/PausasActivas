using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Threading.Tasks;
using PausaActiva.App.Models;
using PausaActiva.App.Services;

namespace PausaActiva.App.Views
{
    public partial class VideoWindow : Window
    {
        private DispatcherTimer timer;
        private int secondsLeft = 15;
        private readonly PauseRecord _record;
        private readonly ApiService _apiService;
        private bool _isCompleting = false;

        public VideoWindow(PauseRecord record)
        {
            EarlyLogger.Log("VideoWindow: Constructor iniciado");
            InitializeComponent();
            _record = record;
            _apiService = new ApiService();
            
            StartVideo();
            StartTimer();
            
            Loaded += (s, e) => EarlyLogger.Log("VideoWindow: Loaded");
        }

        private void StartVideo()
        {
            try
            {
                string basePath = AppDomain.CurrentDomain.BaseDirectory;
                string videoPath = Path.Combine(basePath, "Assets", "video.mp4");

                if (!File.Exists(videoPath))
                {
                    EarlyLogger.Log($"VideoWindow: No se encontró el video en: {videoPath}");
                    MessageBox.Show($"No se encontró el video en: {videoPath}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    this.Close();
                    return;
                }

                VideoPlayer.Source = new Uri(videoPath, UriKind.Absolute);
                VideoPlayer.Play();
                EarlyLogger.Log("VideoWindow: Video iniciado");
            }
            catch (Exception ex)
            {
                EarlyLogger.LogException("VideoWindow.StartVideo", ex);
                MessageBox.Show($"Error al reproducir video: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
            }
        }

        private void StartTimer()
        {
            Progress.Maximum = secondsLeft;
            Progress.Value = secondsLeft;

            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += async (s, e) =>
            {
                secondsLeft--;
                TimerText.Text = $"Tiempo restante: {secondsLeft}s";
                Progress.Value = secondsLeft;

                if (secondsLeft <= 0 && !_isCompleting)
                {
                    timer.Stop();
                    await CompletePauseFlowAsync();
                }
            };
            timer.Start();
        }

        private async Task CompletePauseFlowAsync()
        {
            if (_isCompleting) return;
            _isCompleting = true;

            EarlyLogger.Log("VideoWindow: Iniciando flujo de finalización de pausa");

            try
            {
                if (_record != null)
                {
                    _record.PauseEnd = DateTime.Now;
                    _record.Completed = true;

                    PauseLogger.Save(_record);
                    EarlyLogger.Log("VideoWindow: Record guardado localmente (PauseLogger)");

                    EarlyLogger.Log($"VideoWindow: Enviando registro a API - Postpones: {_record.Postpones}");
                    bool success = await _apiService.SendPauseRecordAsync(_record);
                    
                    if (success)
                        EarlyLogger.Log("VideoWindow: Registro enviado a API exitosamente");
                    else
                        EarlyLogger.Log("VideoWindow: Error al enviar registro a API");
                    
                    App.Scheduler?.CompletePause();
                    EarlyLogger.Log("VideoWindow: Scheduler.CompletePause() llamado");
                }
            }
            catch (Exception ex)
            {
                EarlyLogger.LogException("VideoWindow.CompletePauseFlowAsync", ex);
            }
            finally
            {
                EarlyLogger.Log("VideoWindow: Cerrando ventana (sin cerrar app)");
                this.Close();
            }
        }

        private async void VideoPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            EarlyLogger.Log("VideoWindow: Media ended");
            if (timer != null) timer.Stop();
            await CompletePauseFlowAsync();
        }
    }
}