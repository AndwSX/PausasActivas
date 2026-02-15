using System;
using System.Windows;
using System.Windows.Threading;
using PausaActiva.App.Views;
using PausaActiva.App.Services;
using PausaActiva.App.Models;
using System.ComponentModel;
using System.Windows.Input;

namespace PausaActiva.App
{
    public partial class MainWindow : Window
    {
        private bool _allowClose = false;

        public MainWindow()
        {
            EarlyLogger.Log("MainWindow constructor iniciado");
            
            try
            {
                InitializeComponent();
                EarlyLogger.Log("InitializeComponent completado");

                if (App.Scheduler == null)
                {
                    EarlyLogger.Log("ERROR: App.Scheduler es null!");
                    MessageBox.Show("Error: Scheduler no inicializado");
                    return;
                }

                EarlyLogger.Log("Suscribiendo eventos...");
                
                App.Scheduler.OnPreNotification += () =>
                {
                    EarlyLogger.Log("OnPreNotification disparado");
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        try
                        {
                            new PreNotificationWindow().Show();
                        }
                        catch (Exception ex)
                        {
                            EarlyLogger.LogException("PreNotificationWindow.Show", ex);
                        }
                    });
                };

                App.Scheduler.OnPauseStart += () =>
                {
                    EarlyLogger.Log("OnPauseStart disparado");
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        try
                        {
                            new PauseMainWindow(App.Scheduler).Show();
                        }
                        catch (Exception ex)
                        {
                            EarlyLogger.LogException("PauseMainWindow.Show", ex);
                        }
                    });
                };

                App.Scheduler.OnVideoStart += () =>
                {
                    EarlyLogger.Log("OnVideoStart disparado");
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        try
                        {
                            var record = new PauseRecord
                            {
                                UserName = Environment.UserName,
                                MachineName = Environment.MachineName,
                                PauseStart = DateTime.Now,
                                Postpones = App.Scheduler.CurrentPostponeCount,
                                ClosedByUser = false
                            };
                            new VideoWindow(record).Show();
                        }
                        catch (Exception ex)
                        {
                            EarlyLogger.LogException("VideoWindow.Show", ex);
                        }
                    });
                };
                
                EarlyLogger.Log("Eventos suscritos");
                
                Loaded += MainWindow_Loaded;
                
                WindowState = WindowState.Minimized;
                ShowInTaskbar = false;
                
                EarlyLogger.Log("MainWindow constructor completado");
            }
            catch (Exception ex)
            {
                EarlyLogger.LogException("MainWindow constructor", ex);
                throw;
            }
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            EarlyLogger.Log("MainWindow.Loaded disparado");
            
            Hide();
            
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    EarlyLogger.Log("Llamando App.Scheduler.Start()...");
                    App.Scheduler?.Start();
                    EarlyLogger.Log("App.Scheduler.Start() completado");
                }
                catch (Exception ex)
                {
                    EarlyLogger.LogException("MainWindow.Loaded -> Start()", ex);
                }
            }), DispatcherPriority.Loaded);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_allowClose)
            {
                EarlyLogger.Log("Cierre cancelado (ocultando ventana)");
                e.Cancel = true;
                Hide();
                return;
            }

            EarlyLogger.Log("Permitiendo cierre");
            base.OnClosing(e);
        }

        public void AllowSafeClose()
        {
            _allowClose = true;
            Application.Current.Shutdown();
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);

            if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) 
                && e.Key == Key.Q)
            {
                EarlyLogger.Log("CTRL+SHIFT+Q presionado - cerrando app");
                _allowClose = true;
                Application.Current.Shutdown();
            }
        }
    }
}