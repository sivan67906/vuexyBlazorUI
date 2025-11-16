using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.Extensions.Logging;

namespace vuexy.Services
{
    /// <summary>
    /// Simple delegating handler that ensures browser cookies are sent with each
    /// HTTP request from the Blazor WASM app to the API Gateway.
    /// It does not implement any token refresh logic.
    /// </summary>
    public class AuthHttpMessageHandler : DelegatingHandler
    {
        private readonly ILogger<AuthHttpMessageHandler> _logger;

        public AuthHttpMessageHandler(ILogger<AuthHttpMessageHandler> logger)
        {
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            try
            {
                // Make sure browser cookies are included in cross-origin calls
                request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set browser request credentials.");
            }

            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending HTTP request to {Url}", request.RequestUri);
                throw;
            }
        }
    }
}