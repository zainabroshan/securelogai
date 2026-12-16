using Microsoft.AspNetCore.Mvc;
using SecureLogAI.Data;
using SecureLogAI.Models;
using SecureLogAI.Services;

namespace SecureLogAI.Controllers
{
    public class AttackController : Controller
    {
        private readonly AppDbContext _context;
        private readonly GeminiAIService _aiService;

        public AttackController(AppDbContext context, GeminiAIService aiService)
        {
            _context = context;
            _aiService = aiService;
        }

        // GET: /Attack - The attack simulator page
        public IActionResult Index()
        {
            return View();
        }

        // POST: /Attack/Simulate
        [HttpPost]
        public async Task<IActionResult> Simulate(string attackType)
        {
            // Get the REAL IP of the device making the request
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            
            // Clean up IPv6 to IPv4 if needed
            if (ipAddress.Contains("::ffff:"))
            {
                ipAddress = ipAddress.Replace("::ffff:", "");
            }
            if (ipAddress == "::1") ipAddress = "127.0.0.1 (localhost)";

            // Get user agent to identify device type
            var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();
            var deviceType = "Unknown";
            if (userAgent.Contains("Mobile") || userAgent.Contains("Android") || userAgent.Contains("iPhone"))
                deviceType = "Mobile Device";
            else if (userAgent.Contains("Windows"))
                deviceType = "Windows PC";
            else if (userAgent.Contains("Mac"))
                deviceType = "Mac";
            else if (userAgent.Contains("Linux"))
                deviceType = "Linux PC";

            // Pre-defined attack scenarios
            var attackData = GetAttackData(attackType, ipAddress, deviceType);

            try
            {
                // Save the log to database
                var securityLog = new SecurityLog
                {
                    LogText = attackData.LogText,
                    Source = attackData.Source,
                    EventType = attackData.EventType,
                    UserName = attackData.UserName,
                    IpAddress = ipAddress,
                    Resource = attackData.Resource,
                    Action = attackData.Action,
                    Status = attackData.Status,
                    Timestamp = DateTime.UtcNow
                };

                _context.SecurityLogs.Add(securityLog);
                await _context.SaveChangesAsync();

                // Run AI analysis
                var result = await _aiService.AnalyzeSecurityLog(securityLog.LogText);

                // Save analysis
                var analysis = new ThreatAnalysis
                {
                    SecurityLogId = securityLog.Id,
                    ThreatDetected = result.ThreatDetected,
                    ThreatType = result.ThreatType,
                    SeverityLevel = result.SeverityLevel,
                    RiskScore = result.RiskScore,
                    Description = result.Description,
                    RecommendedAction = result.RecommendedAction,
                    AiAnalysis = result.Analysis,
                    AnalyzedAt = DateTime.UtcNow
                };

                _context.ThreatAnalyses.Add(analysis);
                await _context.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = $"Attack simulated from {ipAddress}",
                    ipAddress = ipAddress,
                    deviceType = deviceType,
                    attackType = attackType,
                    severity = result.SeverityLevel,
                    riskScore = result.RiskScore,
                    threatType = result.ThreatType
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private (string LogText, string Source, string EventType, string UserName, string Resource, string Action, string Status) GetAttackData(string attackType, string ip, string device)
        {
            return attackType switch
            {
                "brute_force" => (
                    $"Brute force attack detected - 200 failed login attempts in 60 seconds from {device} at {ip}",
                    "Network IDS",
                    "failed_login",
                    "attacker",
                    "ssh-server",
                    "ssh_login",
                    "BLOCKED"
                ),
                "ddos" => (
                    $"DDoS attack detected - 50000 requests per minute flooding API gateway from {device} at {ip}",
                    "CloudFlare WAF",
                    "ddos",
                    "bot_traffic",
                    "api-gateway",
                    "http_flood",
                    "MITIGATED"
                ),
                "data_exfil" => (
                    $"Data exfiltration attempt - 500GB transferring to external IP from {device} at {ip}",
                    "DLP System",
                    "data_exfiltration",
                    "unknown_user",
                    "s3-sensitive-data",
                    "bulk_download",
                    "DETECTED"
                ),
                "privilege_esc" => (
                    $"Privilege escalation attempt - unauthorized root access granted from {device} at {ip}",
                    "Active Directory",
                    "privilege_escalation",
                    "compromised_account",
                    "domain-controller",
                    "permission_grant",
                    "SUCCESS"
                ),
                "ransomware" => (
                    $"Ransomware activity detected - mass file encryption initiated from {device} at {ip}",
                    "Endpoint Detection",
                    "ransomware",
                    "infected_user",
                    "file-server",
                    "file_modification",
                    "DETECTED"
                ),
                "sql_injection" => (
                    $"SQL injection attack detected - malicious queries from {device} at {ip} attempting to access user database",
                    "Web Application Firewall",
                    "sql_injection",
                    "attacker",
                    "user-database",
                    "sql_query",
                    "BLOCKED"
                ),
                "malware" => (
                    $"Malware C2 communication detected - {device} at {ip} beaconing to known C2 server",
                    "Network IDS",
                    "malware",
                    "infected_system",
                    "endpoint",
                    "outbound_traffic",
                    "DETECTED"
                ),
                _ => (
                    $"Suspicious activity from {device} at {ip}",
                    "Generic IDS",
                    "suspicious",
                    "unknown",
                    "unknown",
                    "unknown",
                    "DETECTED"
                )
            };
        }
    }
}