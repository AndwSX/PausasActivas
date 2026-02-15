using System;
using System.Collections.Generic;
using System.Linq;

namespace PausaActiva.App.Services
{
    public class ScheduledPause
    {
        public int PauseNumber { get; set; }
        public TimeSpan PauseTime { get; set; }
        public TimeSpan PreNotificationTime { get; set; }
        
        public DateTime GetNextOccurrence(DateTime from)
        {
            var today = from.Date;
            var pauseDateTime = today.Add(PauseTime);
            
            if (pauseDateTime <= from)
            {
                pauseDateTime = today.AddDays(1).Add(PauseTime);
            }
            
            return pauseDateTime;
        }
        
        public DateTime GetPreNotificationTime(DateTime pauseDateTime)
        {
            return pauseDateTime.Date.Add(PreNotificationTime);
        }
    }
    
    public static class PauseConfiguration
    {   

        //Para produccion descomentar y comentar el de abajo
         public static List<ScheduledPause> GetDailyPauses()
         {
             return new List<ScheduledPause>
             {
                 new ScheduledPause 
                 { 
                     PauseNumber = 1,
                     PauseTime = new TimeSpan(9, 0, 0),
                     PreNotificationTime = new TimeSpan(8, 55, 0)
                 },
                 new ScheduledPause 
                 { 
                     PauseNumber = 2,
                     PauseTime = new TimeSpan(11, 0, 0),
                     PreNotificationTime = new TimeSpan(10, 55, 0)
                 },
                 new ScheduledPause 
                 { 
                     PauseNumber = 3,
                     PauseTime = new TimeSpan(15, 0, 0),
                     PreNotificationTime = new TimeSpan(14, 55, 0)
                 }
             };
         }

        //Para pruebas
        // public static List<ScheduledPause> GetDailyPauses()
        // {
        //     var now = DateTime.Now;
            
        //     return new List<ScheduledPause>
        //     {
        //         new ScheduledPause 
        //         { 
        //             PauseNumber = 1,
        //             PauseTime = new TimeSpan(now.Hour, now.Minute + 2, 0),
        //             PreNotificationTime = new TimeSpan(now.Hour, now.Minute + 1, 0)
        //         },
        //         new ScheduledPause 
        //         { 
        //             PauseNumber = 2,
        //             PauseTime = new TimeSpan(now.Hour, now.Minute + 4, 0),
        //             PreNotificationTime = new TimeSpan(now.Hour, now.Minute + 3, 0)
        //         },
        //         new ScheduledPause 
        //         { 
        //             PauseNumber = 3,
        //             PauseTime = new TimeSpan(now.Hour, now.Minute + 6, 0),
        //             PreNotificationTime = new TimeSpan(now.Hour, now.Minute + 5, 0)
        //         }
        //     };
        // }
        
        public static TimeSpan PostponeTime => TimeSpan.FromMinutes(1);
        public static int MaxPostpones => 3;
        
        public static ScheduledPause GetNextScheduledPause(DateTime now, int completedToday)
        {
            var dailyPauses = GetDailyPauses();
            
            if (completedToday >= dailyPauses.Count)
                return null;
            
            var pausesForToday = dailyPauses
                .Where(p => p.PauseNumber > completedToday)
                .OrderBy(p => p.PauseTime)
                .ToList();
            
            if (pausesForToday.Any())
            {
                foreach (var pause in pausesForToday)
                {
                    if (now.TimeOfDay < pause.PauseTime)
                        return pause;
                }
            }
            
            return dailyPauses.First();
        }
        
        public static int GetTotalDailyPauses()
        {
            return 3;
        }
    }
}