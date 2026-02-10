using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using System.Security.Claims;
using XRFramework.Auth.ManageWeb.Auth;
using XRFramework.Auth.Shared.Models;

public class SimpleAuthStateProvider : AuthenticationStateProvider
{
    private readonly ProtectedLocalStorage _localStorage;
    private readonly UserTokenContainer _tokenContainer; // 注入内存容器
    private ClaimsPrincipal _anonymous = new(new ClaimsIdentity());

    public SimpleAuthStateProvider(ProtectedLocalStorage localStorage, UserTokenContainer tokenContainer)
    {
        _localStorage = localStorage;
        _tokenContainer = tokenContainer;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            var result = await _localStorage.GetAsync<CurrentUserInfo>("UserSession");
            if (result.Success && result.Value != null)
            {
                // --- 关键修复：恢复内存中的 Token ---
                _tokenContainer.Token = result.Value.Token; 
                return CreateState(result.Value);
            }
        }
        catch (Exception ex)
        {
            return new AuthenticationState(_anonymous);
        }

        return new AuthenticationState(_anonymous);
    }

    public async Task UpdateAuthenticationState(CurrentUserInfo? userSession)
    {
        if (userSession != null)
        {
            await _localStorage.SetAsync("UserSession", userSession);
            // --- 关键修复：登录时同步更新内存容器 ---
            _tokenContainer.Token = userSession.Token; 
            
            var state = CreateState(userSession);
            NotifyAuthenticationStateChanged(Task.FromResult(state));
        }
        else
        {
            await _localStorage.DeleteAsync("UserSession");
            _tokenContainer.Token = null; // 清空
            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_anonymous)));
        }
    }

    private AuthenticationState CreateState(CurrentUserInfo userInfo)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, userInfo.UserName),
            new Claim("Permissions", userInfo.Permissions.ToString() ?? ""),
            new Claim("Token", userInfo.Token ?? "") 
        }, "CustomAuth");

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public async Task Logout() => await UpdateAuthenticationState(null);
}