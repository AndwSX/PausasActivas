using System;
using System.IO;
using System.Text.Json;

namespace PausaActiva.App.Services
{
    public class PauseEngine
    {
        private DateTime cycleStartTime;
        private int postponeCount = 0;
        private int dailyCompletedPauses = 0;
        private PauseState currentState = PauseState.Idle;
        private bool hasDispatchedPreNotification = false;
        private bool hasDispatchedPauseStart = false;
        
        private ScheduledPause currentScheduledPause;
        private DateTime scheduledPauseTime;
        private DateTime scheduledPreNotificationTime;
        
        public event Action? OnPreNotification;
        public event Action? OnPauseStart;
        public event Action? OnVideoStart;
        public event Action<int>? OnPostpone;
        
        public bool CanPostpone => postponeCount < PauseConfiguration.MaxPostpones;
        public int CurrentPostponeCount => postponeCount;
        public PauseState CurrentState => currentState;
        public int DailyCompletedPauses => dailyCompletedPauses;
        
        private string StateFilePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PausaActiva",
            "pause_state.json"
        );
        
        public void StartCycle()
        {
            var now = DateTime.Now;
            
            if (cycleStartTime.Date != now.Date)
            {
                dailyCompletedPauses = 0;
                EarlyLogger.Log("StartCycle: Nuevo dia - reseteando contador diario");
            }

            if (dailyCompletedPauses >= PauseConfiguration.GetTotalDailyPauses())
            {
                EarlyLogger.Log($"StartCycle: Ya se completaron {dailyCompletedPauses} pausas hoy - modo Idle");
                currentState = PauseState.Idle;
                SaveState();
                return;
            }

            currentScheduledPause = PauseConfiguration.GetNextScheduledPause(now, dailyCompletedPauses);
            
            if (currentScheduledPause == null)
            {
                EarlyLogger.Log("StartCycle: No hay mas pausas programadas hoy");
                currentState = PauseState.Idle;
                SaveState();
                return;
            }
            
            scheduledPauseTime = currentScheduledPause.GetNextOccurrence(now);
            scheduledPreNotificationTime = currentScheduledPause.GetPreNotificationTime(scheduledPauseTime);
            
            cycleStartTime = now;
            postponeCount = 0;
            currentState = PauseState.Working;
            hasDispatchedPreNotification = false;
            hasDispatchedPauseStart = false;
            
            EarlyLogger.Log($"StartCycle: Pausa #{currentScheduledPause.PauseNumber} programada");
            EarlyLogger.Log($"  - Preaviso: {scheduledPreNotificationTime:HH:mm:ss}");
            EarlyLogger.Log($"  - Pausa: {scheduledPauseTime:HH:mm:ss}");
            
            SaveState();
        }
        
        public void CheckCurrentState()
        {
            if (currentState == PauseState.Idle)
                return;

            var now = DateTime.Now;
            
            if (cycleStartTime.Date != now.Date)
            {
                dailyCompletedPauses = 0;
                hasDispatchedPreNotification = false;
                hasDispatchedPauseStart = false;
                EarlyLogger.Log("CheckCurrentState: Cambio de dia detectado");
            }
            
            if (currentState == PauseState.Postponed)
            {
                TimeSpan elapsed = now - cycleStartTime;
                
                if (elapsed >= PauseConfiguration.PostponeTime && !hasDispatchedPauseStart)
                {
                    EarlyLogger.Log("CheckCurrentState: Tiempo de postpone cumplido - mostrando pausa");
                    currentState = PauseState.PauseRequired;
                    hasDispatchedPauseStart = true;
                    SaveState();
                    OnPauseStart?.Invoke();
                }
                return;
            }
            
            if (now >= scheduledPreNotificationTime && 
                currentState == PauseState.Working && 
                !hasDispatchedPreNotification)
            {
                EarlyLogger.Log($"CheckCurrentState: Hora de preaviso alcanzada ({scheduledPreNotificationTime:HH:mm:ss})");
                currentState = PauseState.PreNotification;
                hasDispatchedPreNotification = true;
                SaveState();
                OnPreNotification?.Invoke();
            }
            
            if (now >= scheduledPauseTime && 
                currentState == PauseState.PreNotification && 
                !hasDispatchedPauseStart)
            {
                EarlyLogger.Log($"CheckCurrentState: Hora de pausa alcanzada ({scheduledPauseTime:HH:mm:ss})");
                currentState = PauseState.PauseRequired;
                hasDispatchedPauseStart = true;
                SaveState();
                OnPauseStart?.Invoke();
            }
        }
        
        public TimeSpan? GetTimeUntilNextEvent()
        {
            if (currentState == PauseState.Idle)
                return null;
                
            var now = DateTime.Now;
            
            if (currentState == PauseState.Postponed)
            {
                TimeSpan elapsed = now - cycleStartTime;
                TimeSpan remaining = PauseConfiguration.PostponeTime - elapsed;
                return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
            }
            
            if (currentState == PauseState.Working)
            {
                TimeSpan remaining = scheduledPreNotificationTime - now;
                return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
            }
            else if (currentState == PauseState.PreNotification)
            {
                TimeSpan remaining = scheduledPauseTime - now;
                return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
            }
            
            return null;
        }
        
        public void PostponePause()
        {
            EarlyLogger.Log($"PostponePause: CanPostpone={CanPostpone}, Count={postponeCount}");
            
            if (!CanPostpone)
            {
                EarlyLogger.Log("PostponePause: No se puede posponer mas - mostrando pausa");
                OnPauseStart?.Invoke();
                return;
            }
            
            postponeCount++;
            currentState = PauseState.Postponed;
            cycleStartTime = DateTime.Now;
            hasDispatchedPauseStart = false;
            
            EarlyLogger.Log($"PostponePause: Pospuesta #{postponeCount}, proxima pausa en {PauseConfiguration.PostponeTime.TotalMinutes}m");
            
            SaveState();
            OnPostpone?.Invoke(postponeCount);
        }
        
        public void StartVideo()
        {
            EarlyLogger.Log("StartVideo: Iniciando video de pausa");
            currentState = PauseState.InPause;
            SaveState();
            OnVideoStart?.Invoke();
        }
        
        public void CompletePause()
        {
            dailyCompletedPauses++;
            EarlyLogger.Log($"CompletePause: Pausa completada - Total hoy: {dailyCompletedPauses}");
            currentState = PauseState.Idle;
            SaveState();
        }

        public bool RestoreState()
        {
            EarlyLogger.Log($"RestoreState: Buscando archivo en {StateFilePath}");
            
            try
            {
                if (!File.Exists(StateFilePath))
                {
                    EarlyLogger.Log("RestoreState: Archivo no existe");
                    return false;
                }
                
                string json = File.ReadAllText(StateFilePath);
                EarlyLogger.Log($"RestoreState: JSON leido: {json}");
                
                var state = JsonSerializer.Deserialize<PauseStateData>(json);
                
                if (state == null)
                {
                    EarlyLogger.Log("RestoreState: Deserializacion retorno null");
                    return false;
                }
                
                if (DateTime.Now - state.SavedAt > TimeSpan.FromHours(24))
                {
                    EarlyLogger.Log("RestoreState: Estado expirado (>24h)");
                    return false;
                }

                if (state.CycleStartTime.Date == DateTime.Now.Date)
                {
                    dailyCompletedPauses = state.DailyCompletedPauses;
                }
                else
                {
                    dailyCompletedPauses = 0;
                }
                
                cycleStartTime = state.CycleStartTime;
                postponeCount = state.PostponeCount;
                currentState = state.CurrentState;
                scheduledPauseTime = state.ScheduledPauseTime;
                scheduledPreNotificationTime = state.ScheduledPreNotificationTime;
                
                currentScheduledPause = PauseConfiguration.GetNextScheduledPause(DateTime.Now, dailyCompletedPauses);
                
                EarlyLogger.Log($"RestoreState: Estado restaurado - State={currentState}, Postpones={postponeCount}, DailyCompleted={dailyCompletedPauses}");
                
                CheckCurrentState();
                
                return true;
            }
            catch (Exception ex)
            {
                EarlyLogger.LogException("RestoreState", ex);
                return false;
            }
        }
        
        public void SetAppClosed(bool closed)
        {
            try
            {
                SaveState(closed);
            }
            catch (Exception ex)
            {
                EarlyLogger.LogException("SetAppClosed", ex);
            }
        }

        public void SaveState(bool closedByUser = false)
        {
            try
            {
                var state = new PauseStateData
                {
                    CycleStartTime = cycleStartTime,
                    PostponeCount = postponeCount,
                    CurrentState = currentState,
                    SavedAt = DateTime.Now,
                    ClosedByUser = closedByUser,
                    DailyCompletedPauses = dailyCompletedPauses,
                    ScheduledPauseTime = scheduledPauseTime,
                    ScheduledPreNotificationTime = scheduledPreNotificationTime
                };
                
                string? directory = Path.GetDirectoryName(StateFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);
                
                string json = JsonSerializer.Serialize(state, new JsonSerializerOptions 
                { 
                    WriteIndented = true 
                });
                
                File.WriteAllText(StateFilePath, json);
            }
            catch (Exception ex)
            {
                EarlyLogger.LogException("SaveState", ex);
            }
        }
        
        public void ClearState()
        {
            try
            {
                if (File.Exists(StateFilePath))
                    File.Delete(StateFilePath);
            }
            catch { }
        }
        
        public enum PauseState
        {
            Idle,
            Working,
            PreNotification,
            PauseRequired,
            Postponed,
            InPause
        }
        
        public class PauseStateData
        {
            public DateTime CycleStartTime { get; set; }
            public int PostponeCount { get; set; }
            public PauseState CurrentState { get; set; }
            public DateTime SavedAt { get; set; }
            public bool ClosedByUser { get; set; }
            public int DailyCompletedPauses { get; set; }
            public DateTime ScheduledPauseTime { get; set; }
            public DateTime ScheduledPreNotificationTime { get; set; }
        }
    }
}