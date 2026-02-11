using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using System.Security.Claims;
using XRFramework.Auth.ManageWeb.Auth;
using XRFramework.Auth.Shared.Models;

public class SimpleAuthStateProvider(
    ProtectedLocalStorage localStorage,
    UserTokenContainer tokenContainer,
    ILogger<SimpleAuthStateProvider> logger)
    : AuthenticationStateProvider
{
    // 注入内存容器
    private ILogger<SimpleAuthStateProvider> _logger { get; set; } = logger;
    private readonly ClaimsPrincipal _anonymous = new(new ClaimsIdentity());

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            var result = await localStorage.GetAsync<CurrentUserInfo>("UserSession");
            if (result is { Success: true, Value: not null })
            {
                // --- 关键修复：恢复内存中的 Token ---
                tokenContainer.Token = result.Value.Token;
                return CreateState(result.Value);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An Error occurred while retrieving the user token, defaulting to anonymous.");
            return new AuthenticationState(_anonymous);
        }

        return new AuthenticationState(_anonymous);
    }

    public async Task UpdateAuthenticationState(CurrentUserInfo? userSession)
    {
        if (userSession != null)
        {
            await localStorage.SetAsync("UserSession", userSession);
            // --- 关键修复：登录时同步更新内存容器 ---
            tokenContainer.Token = userSession.Token;

            var state = CreateState(userSession);
            NotifyAuthenticationStateChanged(Task.FromResult(state));
        }
        else
        {
            await localStorage.DeleteAsync("UserSession");
            tokenContainer.Token = null; // 清空
            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_anonymous)));
        }
    }

    private AuthenticationState CreateState(CurrentUserInfo userInfo)
    {
        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.Name, userInfo.UserName),
            new Claim("Permissions", userInfo.Permissions.ToString() ?? ""),
            new Claim("Token", userInfo.Token ?? "")
        ], "CustomAuth");

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public async Task Logout() => await UpdateAuthenticationState(null);
}