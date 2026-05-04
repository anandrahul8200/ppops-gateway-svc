using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSingleton<AuthClient>();
var app = builder.Build();
app.MapControllers();
app.MapGet("/health", () => "healthy");
app.Run();

namespace GatewaySvc
{
    public class AuthClient
    {
        private readonly HttpClient _http = new();
        private readonly string _baseUrl = Environment.GetEnvironmentVariable("AUTH_SVC_URL") ?? "http://localhost:8084";
        public async Task<string> ValidateTokenAsync(string token) => await _http.GetStringAsync($"{_baseUrl}/api/auth/validate/{token}");
        public async Task<string> GetRolesAsync() => await _http.GetStringAsync($"{_baseUrl}/api/auth/roles");
    }
}

namespace GatewaySvc.Controllers
{
    [ApiController]
    [Route("api/gateway")]
    public class GatewayController : ControllerBase
    {
        private readonly AuthClient _auth;
        public GatewayController(AuthClient auth) { _auth = auth; }

        [HttpGet("validate")]
        public async Task<IActionResult> ValidateRequest([FromHeader(Name = "Authorization")] string token)
        {
            if (string.IsNullOrEmpty(token)) return Unauthorized();
            var result = await _auth.ValidateTokenAsync(token.Replace("Bearer ", ""));
            return Ok(new { Valid = true, AuthResult = result });
        }

        [HttpGet("routes")]
        public IActionResult GetRoutes()
        {
            return Ok(new[]
            {
                new { Path = "/api/generation/*", Service = "ppops-generation-svc", Port = 8081 },
                new { Path = "/api/sensor/*", Service = "ppops-sensor-svc", Port = 8082 },
                new { Path = "/api/notification/*", Service = "ppops-notification-svc", Port = 8083 },
                new { Path = "/api/auth/*", Service = "ppops-auth-svc", Port = 8084 },
                new { Path = "/api/reports/*", Service = "ppops-reporting-svc", Port = 8085 },
                new { Path = "/api/scheduling/*", Service = "ppops-scheduling-svc", Port = 8086 },
                new { Path = "/api/safety/*", Service = "ppops-safety-svc", Port = 8087 },
                new { Path = "/api/analytics/*", Service = "ppops-analytics-svc", Port = 8088 },
            });
        }
    }
}
