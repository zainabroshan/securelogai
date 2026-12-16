using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureLogAI.Data;
using SecureLogAI.Models;

namespace SecureLogAI.Controllers
{
    public class LogsController : Controller
    {
        private readonly AppDbContext _context;

        public LogsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Logs
        public async Task<IActionResult> Index(string? search = null, string? severity = null)
        {
            var query = _context.SecurityLogs
                .Include(l => l.Analysis)
                .AsQueryable();

            // Search filter
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(l => 
                    l.LogText.Contains(search) ||
                    l.Source.Contains(search) ||
                    l.UserName.Contains(search) ||
                    l.IpAddress.Contains(search));
            }

            // Severity filter
            if (!string.IsNullOrWhiteSpace(severity) && severity != "ALL")
            {
                query = query.Where(l => l.Analysis != null && l.Analysis.SeverityLevel == severity);
            }

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Take(100)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.Severity = severity ?? "ALL";
            ViewBag.TotalCount = logs.Count;

            return View(logs);
        }

        // GET: /Logs/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var log = await _context.SecurityLogs
                .Include(l => l.Analysis)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (log == null)
                return NotFound();

            return View(log);
        }

        // POST: /Logs/Delete/5
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var log = await _context.SecurityLogs.FindAsync(id);
            if (log != null)
            {
                _context.SecurityLogs.Remove(log);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /Logs/Upload
        public IActionResult Upload()
        {
            return View();
        }

        // POST: /Logs/Upload
        [HttpPost]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                ViewBag.Error = "Please select a CSV file";
                return View();
            }

            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.Error = "Only CSV files are allowed";
                return View();
            }

            try
            {
                var logs = new List<SecurityLog>();
                using (var reader = new StreamReader(file.OpenReadStream()))
                {
                    // Skip header line
                    var headerLine = await reader.ReadLineAsync();
                    
                    while (!reader.EndOfStream)
                    {
                        var line = await reader.ReadLineAsync();
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        var values = ParseCsvLine(line);
                        
                        if (values.Length >= 8)
                        {
                            logs.Add(new SecurityLog
                            {
                                LogText = values[0].Trim(),
                                Source = values[1].Trim(),
                                EventType = values[2].Trim(),
                                UserName = values[3].Trim(),
                                IpAddress = values[4].Trim(),
                                Resource = values[5].Trim(),
                                Action = values[6].Trim(),
                                Status = values[7].Trim(),
                                Timestamp = DateTime.UtcNow
                            });
                        }
                    }
                }

                if (logs.Count > 0)
                {
                    _context.SecurityLogs.AddRange(logs);
                    await _context.SaveChangesAsync();
                    
                    ViewBag.Success = $"Successfully imported {logs.Count} log(s)!";
                    ViewBag.ImportedCount = logs.Count;
                }
                else
                {
                    ViewBag.Error = "No valid logs found in the CSV file";
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"Error processing file: {ex.Message}";
            }

            return View();
        }

        // Helper to parse CSV line
        private string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            var inQuotes = false;
            var currentValue = new System.Text.StringBuilder();

            foreach (var c in line)
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(currentValue.ToString());
                    currentValue.Clear();
                }
                else
                {
                    currentValue.Append(c);
                }
            }
            result.Add(currentValue.ToString());

            return result.ToArray();
        }
    }
}