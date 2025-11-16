
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using System.Text.Json;

namespace vuexy.Services
{
    public class AuthService
    {
        private readonly HttpClient _client;
        private readonly IConfiguration _cfg;
        private readonly ILogger<AuthService> _logger;
        private readonly CustomAuthStateProvider _authStateProvider;
        private readonly NotificationService _notification;

        public AuthService(IHttpClientFactory httpFactory, IConfiguration cfg, ILogger<AuthService> logger, CustomAuthStateProvider authStateProvider, NotificationService notification)
        {
            _client = httpFactory.CreateClient("ApiClient");
            _cfg = cfg;
            _logger = logger;
            _authStateProvider = authStateProvider;
            _notification = notification;
        }

        public async Task<(bool Success, string[] Errors)> LoginAsync(string email, string password)
        {
            try
            {
                var req = new HttpRequestMessage(HttpMethod.Post, "/auth/login");
                req.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
                req.Content = JsonContent.Create(new { Email = email, Password = password });
                var resp = await _client.SendAsync(req);
                var text = await resp.Content.ReadAsStringAsync();
                if (resp.IsSuccessStatusCode)
                {
                    // cookies set by gateway; get profile to set auth state
                    var meReq = new HttpRequestMessage(HttpMethod.Get, "/user/profile");
                    meReq.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
                    var meResp = await _client.SendAsync(meReq);
                    if (meResp.IsSuccessStatusCode)
                    {
                        var meText = await meResp.Content.ReadAsStringAsync();
                        using var doc = JsonDocument.Parse(meText);
                        var data = doc.RootElement.GetProperty("data");
                        // build auth state from profile claims
                        try
                        {
                            var id = data.GetProperty("id").GetGuid().ToString();
                            var claims = new System.Collections.Generic.List<System.Security.Claims.Claim>();
                            claims.Add(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, id));
                            claims.Add(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Email, data.GetProperty("email").GetString() ?? ""));
                            claims.Add(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.GivenName, data.GetProperty("firstName").GetString() ?? ""));
                            claims.Add(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Surname, data.GetProperty("lastName").GetString() ?? ""));
                            var identity = new System.Security.Claims.ClaimsIdentity(claims, "serverAuth");
                            var principal = new System.Security.Claims.ClaimsPrincipal(identity);
                            _authStateProvider.SetAuthState(principal);
                        }
                        catch { }
                        
                    }

                    _notification.Notify("Login", "Signed in successfully.");
                    return (true, new string[]{});
                }
                else
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(text);
                        if (doc.RootElement.TryGetProperty("errors", out var errors))
                        {
                            var list = new System.Collections.Generic.List<string>();
                            foreach (var e in errors.EnumerateArray()) list.Add(e.GetString() ?? "");
                            return (false, list.ToArray());
                        }
                        if (doc.RootElement.TryGetProperty("message", out var msg))
                        {
                            return (false, new [] { msg.GetString() ?? "Login failed" });
                        }
                    }
                    catch { }
                    return (false, new [] { resp.ReasonPhrase ?? "Login failed" });
                }
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Login error");
                return (false, new [] { ex.Message });
            }
        }

        public async Task LogoutAsync()
        {
            try
            {
                var req = new HttpRequestMessage(HttpMethod.Post, "/auth/logout");
                req.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
                await _client.SendAsync(req);
            }
            catch { }

            _authStateProvider.MarkUserLoggedOut();
            _notification.Notify("Logout", "You have been signed out.");
        }

        public async Task<(bool Success, string[] Errors)> RegisterAsync(string firstName, string lastName, string email, string password)
        {
            try
            {
                var req = new HttpRequestMessage(HttpMethod.Post, "/auth/register");
                req.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
                req.Content = JsonContent.Create(new { FirstName = firstName, LastName = lastName, Email = email, Password = password });
                var resp = await _client.SendAsync(req);
                var text = await resp.Content.ReadAsStringAsync();
                if (resp.IsSuccessStatusCode)
                {
                    _notification.Notify("Register", "Registration successful. Please verify your email if required.");
                    return (true, new string[]{});
                }

                try
                {
                    using var doc = JsonDocument.Parse(text);
                    if (doc.RootElement.TryGetProperty("errors", out var errors))
                    {
                        var list = new System.Collections.Generic.List<string>();
                        foreach (var e in errors.EnumerateArray()) list.Add(e.GetString() ?? "");
                        return (false, list.ToArray());
                    }
                    if (doc.RootElement.TryGetProperty("message", out var msg))
                    {
                        return (false, new [] { msg.GetString() ?? "Register failed" });
                    }
                }
                catch { }
                return (false, new [] { resp.ReasonPhrase ?? "Register failed" });
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Register error");
                return (false, new [] { ex.Message });
            }
        }

        public async Task<(bool Success, string[] Errors)> ForgotPasswordAsync(string email)
        {
            try
            {
                var req = new HttpRequestMessage(HttpMethod.Post, "/auth/forgot-password");
                req.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
                req.Content = JsonContent.Create(new { Email = email });
                var resp = await _client.SendAsync(req);
                var text = await resp.Content.ReadAsStringAsync();
                if (resp.IsSuccessStatusCode)
                {
                    _notification.Notify("Password Reset", "If your email exists you will receive reset instructions.");
                    return (true, new string[]{});
                }

                try
                {
                    using var doc = JsonDocument.Parse(text);
                    if (doc.RootElement.TryGetProperty("errors", out var errors))
                    {
                        var list = new System.Collections.Generic.List<string>();
                        foreach (var e in errors.EnumerateArray()) list.Add(e.GetString() ?? "");
                        return (false, list.ToArray());
                    }
                    if (doc.RootElement.TryGetProperty("message", out var msg))
                    {
                        return (false, new [] { msg.GetString() ?? "Request failed" });
                    }
                }
                catch { }
                return (false, new [] { resp.ReasonPhrase ?? "Request failed" });
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Forgot error");
                return (false, new [] { ex.Message });
            }
        }

        public async Task<(bool Success, string[] Errors)> ResetPasswordAsync(string token, string email, string newPassword)
        {
            try
            {
                var req = new HttpRequestMessage(HttpMethod.Post, "/auth/reset-password");
                req.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
                req.Content = JsonContent.Create(new { Token = token, Email = email, NewPassword = newPassword });
                var resp = await _client.SendAsync(req);
                var text = await resp.Content.ReadAsStringAsync();
                if (resp.IsSuccessStatusCode)
                {
                    _notification.Notify("Password Reset", "Password has been reset successfully.");
                    return (true, new string[]{});
                }

                try
                {
                    using var doc = JsonDocument.Parse(text);
                    if (doc.RootElement.TryGetProperty("errors", out var errors))
                    {
                        var list = new System.Collections.Generic.List<string>();
                        foreach (var e in errors.EnumerateArray()) list.Add(e.GetString() ?? "");
                        return (false, list.ToArray());
                    }
                    if (doc.RootElement.TryGetProperty("message", out var msg))
                    {
                        return (false, new [] { msg.GetString() ?? "Request failed" });
                    }
                }
                catch { }
                return (false, new [] { resp.ReasonPhrase ?? "Request failed" });
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Reset error");
                return (false, new [] { ex.Message });
            }
        }
    }
}
