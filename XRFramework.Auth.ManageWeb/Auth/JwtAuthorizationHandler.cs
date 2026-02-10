using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using XRFramework.Auth.Shared.Models;

namespace XRFramework.Auth.ManageWeb.Auth;

public class JwtAuthorizationHandler : DelegatingHandler
{
    // 直接依赖注入，确保作用域一致
    private readonly AuthenticationStateProvider _authStateProvider;
    private readonly UserTokenContainer _tokenContainer;

    public JwtAuthorizationHandler(AuthenticationStateProvider authStateProvider, UserTokenContainer tokenContainer)
    {
        _authStateProvider = authStateProvider;
        _tokenContainer = tokenContainer;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var authState = await _authStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;

        // 从 Claim 中直接抓取 Token
        var token = user.FindFirst("Token")?.Value;

        // 如果 claim 没恢复，兜底从内存容器取
        if (string.IsNullOrEmpty(token))
        {
            token = _tokenContainer.Token;
        }

        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}