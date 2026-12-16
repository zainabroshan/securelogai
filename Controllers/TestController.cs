using Microsoft.AspNetCore.Mvc;
using SecureLogAI.Data;
using SecureLogAI.Models;
using SecureLogAI.Services;

namespace SecureLogAI.Controllers
{
    public class TestController : Controller
    {
        private readonly GeminiAIService _aiService;
        private readonly AppDbContext _context;

        public TestController(GeminiAIService aiService, AppDbContext context)
        {
            _aiService = aiService;
            _context = context;
        }

        // GET: /Test
        public IActionResult Index()
        {
            return View();
        }

        // POST: /Test/Analyze
        [HttpPost]
        public async Task<IActionResult> Analyze(string logText)
        {
            if (string.IsNullOrWhiteSpace(logText))
            {
                ViewBag.Error = "Please enter a log to analyze";
                return View("Index");
            }

            try
            {
                // 1. Save the log to database first
                var securityLog = new SecurityLog
                {
                    LogText = logText,
                    Source = "Manual Input",
                    EventType = "user_submitted",
                    UserName = "demo_user",
                    IpAddress = "127.0.0.1",
                    Resource = "test_endpoint",
                    Action = "analyze",
                    Status = "PROCESSING",
                    Timestamp = DateTime.UtcNow
                };

                _context.SecurityLogs.Add(securityLog);
                await _context.SaveChangesAsync();

                // 2. Call the AI service
                var result = await _aiService.AnalyzeSecurityLog(logText);

                // 3. Save the analysis to database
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

                // 4. Pass results to view
                ViewBag.LogText = logText;
                ViewBag.Result = result;
                ViewBag.LogId = securityLog.Id;
                
                return View("Result");
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"Error: {ex.Message}";
                return View("Index");
            }
        }
    }
}