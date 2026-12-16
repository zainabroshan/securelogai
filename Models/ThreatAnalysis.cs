using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace SecureLogAI.Models
{
    public class ThreatAnalysis
    {
        [Key]
        public int Id { get; set; }
        
        [ForeignKey("SecurityLog")]
        public int SecurityLogId { get; set; }
        
        public bool ThreatDetected { get; set; }
        
        public string ThreatType { get; set; } = string.Empty;
        
        public string SeverityLevel { get; set; } = "LOW";
        
        public double RiskScore { get; set; }
        
        public string Description { get; set; } = string.Empty;
        
        public string RecommendedAction { get; set; } = string.Empty;
        
        public string AiAnalysis { get; set; } = string.Empty;
        
        public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation property
        public SecurityLog? SecurityLog { get; set; }
    }
}