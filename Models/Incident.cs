using System.ComponentModel.DataAnnotations;

namespace SecureLogAI.Models
{
    public class Incident
    {
        [Key]
        public int Id { get; set; }
        
        public string IncidentName { get; set; } = string.Empty;
        
        public string Severity { get; set; } = "LOW";
        
        public double RiskScore { get; set; }
        
        public int ThreatCount { get; set; }
        
        public string Status { get; set; } = "OPEN";
        
        public string Description { get; set; } = string.Empty;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}