using System.Windows;
using PausaActiva.App.Storage;
using PausaActiva.App.Services; //servicio de el scheduler

namespace PausaActiva.App.Views;

/// <summary>
/// Interaction logic for PauseMainWindow.xaml
/// </summary>
public partial class PauseMainWindow : Window
{
    private readonly LocalLogService _logService;
    private PauseScheduler scheduler;

    public PauseMainWindow(PauseScheduler scheduler)
    {
        InitializeComponent();
        _logService = new LocalLogService();
        this.scheduler = scheduler;

        if (!scheduler.CanPostpone)
        {
            BtnPosponer.Visibility = Visibility.Collapsed;
            BtnClose.Visibility = Visibility.Collapsed;
        }
    }

    //metodo del boton para iniciar la pausa
    private void BtnIniciar_Click(object sender, RoutedEventArgs e)
    {
        scheduler.StartVideo();
        this.Close();
    }

    //metodo del boton para posponer la pausa
    private void BtnPosponer_Click(object sender, RoutedEventArgs e)
    {
        scheduler.PostponePause();
        this.Close();
    }
}
