using System.ComponentModel.DataAnnotations;

namespace SecureLogAI.Models
{
    public class SecurityLog
    {
        [Key]
        public int Id { get; set; }
        
        public string LogText { get; set; } = string.Empty;
        
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        
        public string Source { get; set; } = string.Empty;
        
        public string EventType { get; set; } = string.Empty;
        
        public string UserName { get; set; } = string.Empty;
        
        public string IpAddress { get; set; } = string.Empty;
        
        public string Resource { get; set; } = string.Empty;
        
        public string Action { get; set; } = string.Empty;
        
        public string Status { get; set; } = string.Empty;
        
        // Navigation property for related analysis
        public ThreatAnalysis? Analysis { get; set; }
    }
}