using XRFramework.Auth.Shared.Models;

namespace XRFramework.Auth.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        // 1. 查找用户
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == request.UserName);

        // 2. 校验密码（使用 BCrypt）
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
        {
            return Unauthorized("用户名或密码错误");
        }

        // 3. 权限预校验：如果不是 Ultra 且没有管理权限，直接拒绝签发 Token
        long manageUsersBit = 8; // UserPermissions.ManageUsers
        if (user.Permissions != -1 && (user.Permissions & manageUsersBit) == 0)
        {
            return Forbid("权限不足：您不具备管理后台访问权限");
        }

        // 4. 生成 JWT
        var token = GenerateJwtToken(user);

        return Ok(new
        {
            Token = token,
            UserName = user.UserName,
            Permissions = user.Permissions
        });
    }

    private string GenerateJwtToken(UserEntity user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim("Permissions", user.Permissions.ToString()),
            // 如果以后有角色逻辑，也可以加在这里
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Issuer"],
            claims: claims,
            expires: DateTime.Now.AddDays(7),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public record LoginRequest(string UserName, string Password);