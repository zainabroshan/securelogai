using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureLogAI.Data;
using SecureLogAI.Models;

namespace SecureLogAI.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly AppDbContext _context;

    public HomeController(ILogger<HomeController> logger, AppDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Get statistics for dashboard
        var totalLogs = await _context.SecurityLogs.CountAsync();
        var threatsDetected = await _context.ThreatAnalyses.CountAsync(t => t.ThreatDetected);
        var averageRiskScore = await _context.ThreatAnalyses
            .Where(t => t.ThreatDetected)
            .Select(t => (double?)t.RiskScore)
            .AverageAsync() ?? 0;

        // Get severity breakdown
        var severityBreakdown = await _context.ThreatAnalyses
            .Where(t => t.ThreatDetected)
            .GroupBy(t => t.SeverityLevel)
            .Select(g => new { Severity = g.Key, Count = g.Count() })
            .ToListAsync();

        // Get threat type breakdown
        var threatTypeBreakdown = await _context.ThreatAnalyses
            .Where(t => t.ThreatDetected)
            .GroupBy(t => t.ThreatType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .OrderByDescending(g => g.Count)
            .Take(5)
            .ToListAsync();

        // Get recent threats
        var recentThreats = await _context.ThreatAnalyses
            .Where(t => t.ThreatDetected)
            .Include(t => t.SecurityLog)
            .OrderByDescending(t => t.AnalyzedAt)
            .Take(5)
            .ToListAsync();

        // Pass data to view via ViewBag
        ViewBag.TotalLogs = totalLogs;
        ViewBag.ThreatsDetected = threatsDetected;
        ViewBag.AverageRiskScore = Math.Round(averageRiskScore, 1);
        ViewBag.SeverityBreakdown = severityBreakdown;
        ViewBag.ThreatTypeBreakdown = threatTypeBreakdown;
        ViewBag.RecentThreats = recentThreats;

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}