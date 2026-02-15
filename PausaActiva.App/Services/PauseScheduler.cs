using System;
using System.Windows.Threading;

namespace PausaActiva.App.Services
{
    public class PauseScheduler
    {
        private DispatcherTimer checkTimer;
        private readonly PauseEngine engine;
        private bool isStarted = false;
        
        public event Action<int>? OnPostpone;
        public event Action? OnPreNotification;
        public event Action? OnPauseStart;
        public event Action? OnVideoStart;
        
        public bool CanPostpone => engine.CanPostpone;
        public int CurrentPostponeCount => engine.CurrentPostponeCount;
        
        public PauseScheduler()
        {
            EarlyLogger.Log("PauseScheduler constructor iniciado");
            
            try
            {
                engine = new PauseEngine();
                EarlyLogger.Log("PauseEngine creado");
                
                engine.OnPreNotification += () => 
                {
                    EarlyLogger.Log("Engine → OnPreNotification");
                    OnPreNotification?.Invoke();
                };
                
                engine.OnPauseStart += () => 
                {
                    EarlyLogger.Log("Engine → OnPauseStart");
                    OnPauseStart?.Invoke();
                };
                
                engine.OnVideoStart += () => 
                {
                    EarlyLogger.Log("Engine → OnVideoStart");
                    OnVideoStart?.Invoke();
                };
                
                engine.OnPostpone += (count) => 
                {
                    EarlyLogger.Log($"Engine → OnPostpone ({count})");
                    OnPostpone?.Invoke(count);
                };
                
                checkTimer = new DispatcherTimer();
                checkTimer.Interval = TimeSpan.FromSeconds(1);
                checkTimer.Tick += CheckTimer_Tick;
                
                EarlyLogger.Log("PauseScheduler constructor completado");
            }
            catch (Exception ex)
            {
                EarlyLogger.LogException("PauseScheduler constructor", ex);
                throw;
            }
        }
        
        private void CheckTimer_Tick(object? sender, EventArgs e)
        {
            try
            {
                engine.CheckCurrentState();
            }
            catch (Exception ex)
            {
                EarlyLogger.LogException("CheckTimer_Tick", ex);
            }
        }
        
        public void Start()
        {
            EarlyLogger.Log("=== START() LLAMADO ===");
            
            if (isStarted)
            {
                EarlyLogger.Log("Ya estaba started - ignorando");
                return;
            }
            
            isStarted = true;
            
            try
            {
                EarlyLogger.Log("Intentando RestoreState()...");
                bool restored = engine.RestoreState();
                EarlyLogger.Log($"RestoreState resultado: {restored}");
                
                if (!restored)
                {
                    EarlyLogger.Log("Iniciando nuevo ciclo (StartCycle)...");
                    engine.StartCycle();
                    EarlyLogger.Log("StartCycle completado");
                }
                else
                {
                    var state = engine.CurrentState;
                    EarlyLogger.Log($"Estado restaurado: {state}");
                    
                    // Manejar cada estado específicamente
                    switch (state)
                    {
                        case PauseEngine.PauseState.InPause:
                            EarlyLogger.Log("Estabamos en pausa - mostrando video");
                            OnVideoStart?.Invoke();
                            break;
                            
                        case PauseEngine.PauseState.PauseRequired:
                            EarlyLogger.Log("Estado PauseRequired - mostrando ventana de pausa");
                            OnPauseStart?.Invoke();
                            break;
                            
                        case PauseEngine.PauseState.PreNotification:
                            EarlyLogger.Log("Estado PreNotification - mostrando preaviso");
                            OnPreNotification?.Invoke();
                            break;
                            
                        case PauseEngine.PauseState.Idle:
                            EarlyLogger.Log("Estado Idle - iniciando nuevo ciclo");
                            engine.StartCycle();
                            break;
                            
                        case PauseEngine.PauseState.Working:
                        case PauseEngine.PauseState.Postponed:
                            EarlyLogger.Log($"Estado {state} - dejando que CheckTimer lo maneje");
                            break;
                    }
                }
                
                EarlyLogger.Log("Iniciando checkTimer...");
                checkTimer.Start();
                EarlyLogger.Log("START() completado exitosamente");
            }
            catch (Exception ex)
            {
                EarlyLogger.LogException("Start()", ex);
                
                try
                {
                    EarlyLogger.Log("Intentando recuperacion - StartCycle limpio");
                    engine.StartCycle();
                    checkTimer.Start();
                }
                catch (Exception ex2)
                {
                    EarlyLogger.LogException("Recuperacion fallida", ex2);
                }
            }
        }
        
        public void Stop()
        {
            checkTimer.Stop();
        }
        
        public void PostponePause()
        {
            engine.PostponePause();
        }
        
        public void StartVideo()
        {
            engine.StartVideo();
        }
        
        public void CompletePause()
        {
            engine.CompletePause();
            engine.StartCycle();
        }

        public void Shutdown()
        {
            EarlyLogger.Log("Scheduler.Shutdown() llamado");
            checkTimer.Stop();
            engine.SetAppClosed(true);
        }
    }
}