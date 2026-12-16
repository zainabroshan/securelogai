using System.Text;
using System.Text.Json;

namespace SecureLogAI.Services
{
    public class GeminiAIService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly string _apiKey;
        private readonly string _model;

        public GeminiAIService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _apiKey = configuration["GeminiAI:ApiKey"] ?? throw new Exception("Gemini API Key not configured");
            _model = configuration["GeminiAI:Model"] ?? "gemini-2.5-flash";
        }

        public async Task<ThreatAnalysisResult> AnalyzeSecurityLog(string logText)
        {
            string aiRawResponse = "";
            
            try
            {
                var prompt = BuildAnalysisPrompt(logText);
                aiRawResponse = await CallGeminiApi(prompt);
                var result = ParseAIResponse(aiRawResponse);
                return result;
            }
            catch (Exception ex)
            {
                return new ThreatAnalysisResult
                {
                    ThreatDetected = false,
                    ThreatType = "DEBUG_ERROR",
                    SeverityLevel = "LOW",
                    RiskScore = 0,
                    Description = $"ERROR: {ex.Message}",
                    RecommendedAction = $"Inner Error: {ex.InnerException?.Message ?? "none"}",
                    Analysis = $"AI Response was: {aiRawResponse.Substring(0, Math.Min(800, aiRawResponse.Length))}"
                };
            }
        }

        private string BuildAnalysisPrompt(string logText)
        {
            return $@"Analyze this security log. Respond ONLY with JSON, no markdown, no explanations before or after.

Log: ""{logText}""

Return this JSON format:
{{""threat_detected"":true,""threat_type"":""credential_theft"",""severity_level"":""HIGH"",""risk_score"":85,""description"":""brief explanation"",""recommended_action"":""action to take"",""analysis"":""detailed reasoning""}}

Rules:
- threat_detected: true or false
- threat_type: credential_theft, ransomware, privilege_escalation, ddos, insider_threat, data_exfiltration, malware, or none
- severity_level: LOW, MEDIUM, HIGH, or CRITICAL  
- risk_score: integer 0-100
- Keep description and analysis SHORT (under 100 characters each)
- ONLY return JSON, nothing else";
        }

        private async Task<string> CallGeminiApi(string prompt)
        {
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.3,
                    maxOutputTokens = 2000,
                    responseMimeType = "application/json"
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(url, content);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorText = await response.Content.ReadAsStringAsync();
                throw new Exception($"API failed: {response.StatusCode}. {errorText.Substring(0, Math.Min(300, errorText.Length))}");
            }

            var responseJson = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(responseJson);
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            return text ?? "";
        }

        private ThreatAnalysisResult ParseAIResponse(string aiResponse)
        {
            // Trim and clean
            aiResponse = aiResponse.Trim();
            
            // Remove markdown code blocks if present
            if (aiResponse.StartsWith("```json"))
                aiResponse = aiResponse.Substring(7).Trim();
            else if (aiResponse.StartsWith("```"))
                aiResponse = aiResponse.Substring(3).Trim();
            
            if (aiResponse.EndsWith("```"))
                aiResponse = aiResponse.Substring(0, aiResponse.Length - 3).Trim();

            // Find JSON within text if needed
            var jsonStart = aiResponse.IndexOf('{');
            var jsonEnd = aiResponse.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                aiResponse = aiResponse.Substring(jsonStart, jsonEnd - jsonStart + 1);
            }

            // Make sure JSON is complete (ends with })
            if (!aiResponse.EndsWith("}"))
            {
                throw new Exception($"AI response incomplete. Got: {aiResponse}");
            }

            using var doc = JsonDocument.Parse(aiResponse);
            var root = doc.RootElement;

            // Safe property extraction with defaults
            return new ThreatAnalysisResult
            {
                ThreatDetected = root.TryGetProperty("threat_detected", out var td) && td.GetBoolean(),
                ThreatType = root.TryGetProperty("threat_type", out var tt) ? tt.GetString() ?? "unknown" : "unknown",
                SeverityLevel = root.TryGetProperty("severity_level", out var sl) ? sl.GetString() ?? "LOW" : "LOW",
                RiskScore = root.TryGetProperty("risk_score", out var rs) ? rs.GetDouble() : 0,
                Description = root.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "",
                RecommendedAction = root.TryGetProperty("recommended_action", out var ra) ? ra.GetString() ?? "" : "",
                Analysis = root.TryGetProperty("analysis", out var a) ? a.GetString() ?? "" : ""
            };
        }
    }

    public class ThreatAnalysisResult
    {
        public bool ThreatDetected { get; set; }
        public string ThreatType { get; set; } = "";
        public string SeverityLevel { get; set; } = "LOW";
        public double RiskScore { get; set; }
        public string Description { get; set; } = "";
        public string RecommendedAction { get; set; } = "";
        public string Analysis { get; set; } = "";
    }
}