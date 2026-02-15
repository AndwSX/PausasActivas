namespace PausaActiva.App.Models
{
    public class PauseRecord
    {
        public string? UserName { get; set; }
        public string? MachineName { get; set; }
        public DateTime PauseStart { get; set; }
        public DateTime PauseEnd { get; set; }
        public int Postpones { get; set; }
        public bool Completed { get; set; }
        public bool ClosedByUser { get; set; }
    }
}