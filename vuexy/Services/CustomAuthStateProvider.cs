
using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using System.Text.Json;

namespace vuexy.Services
{
    public class CustomAuthStateProvider : AuthenticationStateProvider
    {
        private readonly HttpClient _http;
        private readonly ILogger<CustomAuthStateProvider> _logger;

        public CustomAuthStateProvider(HttpClient http, ILogger<CustomAuthStateProvider> logger)
        {
            _http = http;
            _logger = logger;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            try
            {
                var req = new HttpRequestMessage(HttpMethod.Get, "/user/profile");
                req.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
                var resp = await _http.SendAsync(req);
                if (!resp.IsSuccessStatusCode)
                {
                    return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
                }

                var text = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(text);
                var data = doc.RootElement.GetProperty("data");
                var claims = new System.Collections.Generic.List<Claim>();
                try
                {
                    claims.Add(new Claim(ClaimTypes.NameIdentifier, data.GetProperty("id").GetGuid().ToString()));
                    claims.Add(new Claim(ClaimTypes.Email, data.GetProperty("email").GetString() ?? ""));
                    claims.Add(new Claim(ClaimTypes.GivenName, data.GetProperty("firstName").GetString() ?? ""));
                    claims.Add(new Claim(ClaimTypes.Surname, data.GetProperty("lastName").GetString() ?? ""));
                }
                catch { }

                var identity = new ClaimsIdentity(claims, "serverAuth");
                var user = new ClaimsPrincipal(identity);
                return new AuthenticationState(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting auth state");
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }
        }

        public void MarkUserAuthenticated(string accessToken)
        {
            var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(accessToken);
            var identity = new ClaimsIdentity(jwt.Claims, "jwt");
            var user = new ClaimsPrincipal(identity);
            NotifyAuthenticationStateChanged(System.Threading.Tasks.Task.FromResult(new AuthenticationState(user)));
        }

        public void SetAuthState(System.Security.Claims.ClaimsPrincipal principal)
        {
            // Public wrapper to update auth state from other services
            NotifyAuthenticationStateChanged(System.Threading.Tasks.Task.FromResult(new AuthenticationState(principal)));
        }

        public void MarkUserLoggedOut()
        {
            var anon = new ClaimsPrincipal(new ClaimsIdentity());
            NotifyAuthenticationStateChanged(System.Threading.Tasks.Task.FromResult(new AuthenticationState(anon)));
        }
    }
}
