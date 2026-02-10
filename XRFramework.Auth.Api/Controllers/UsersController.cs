using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using XRFramework.Auth.Api.Entities;
using XRFramework.Auth.Shared.Enums;
using XRFramework.Auth.Shared.Models;

namespace XRFramework.Auth.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db) => _db = db;

    /// <summary>
    /// 获取所有用户列表
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserEntity>>> GetUsers()
    {
        // 建议：此处只返回前端展示需要的字段，避免返回 PasswordHash
        return await _db.Users
            .Select(u => new UserEntity
            {
                Id = u.Id,
                UserName = u.UserName,
                Permissions = u.Permissions
            })
            .ToListAsync();
    }

    /// <summary>
    /// 获取单个用户详情
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetUserById(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();
        return Ok(new { user.Id, user.UserName, user.Permissions });
    }

    /// <summary>
    /// 创建新用户 (仅限 Ultra 权限)
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] AddUserModel model)
    {
        // 1. 获取操作者权限
        var operatorPerms = GetOperatorPermissions();

        // 2. 只有 Ultra (-1) 允许创建用户
        if (operatorPerms != -1)
            return Forbid("权限不足：仅限超级管理员(Ultra)创建用户。");

        // 3. 校验重复
        if (await _db.Users.AnyAsync(u => u.UserName == model.UserName))
            return Conflict("该用户名已存在。");

        // 4. 创建并加密
        var newUser = new UserEntity
        {
            UserName = model.UserName,
            Password = BCrypt.Net.BCrypt.HashPassword(model.Password),
            Permissions = (long)UserPermissions.ViewTwin // 默认初始权限
        };

        _db.Users.Add(newUser);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetUserById), new { id = newUser.Id },
            new { newUser.Id, newUser.UserName, newUser.Permissions });
    }

    /// <summary>
    /// 更新用户权限
    /// </summary>
    [HttpPut("{id}/permissions")]
    public async Task<IActionResult> UpdatePermissions(int id, [FromBody] long newPermissions)
    {
        var operatorName = User.Identity?.Name ?? "Unknown";
        var operatorPerms = GetOperatorPermissions(); // 假设你已实现此方法

        var targetUser = await _db.Users.FindAsync(id);
        if (targetUser == null) return NotFound();

        // ================== 你的原逻辑开始 (原封不动) ==================

        // A. Ultra 保护
        if (targetUser.Permissions == -1 && operatorPerms != -1)
            return Forbid("权限不足：普通管理员无法修改 Ultra 用户的权限。");

        // B. 权力制衡：禁止非 Ultra 修改 ManageUsers 位
        long manageBit = (long)UserPermissions.ManageUsers;
        bool isChangingManageBit = (targetUser.Permissions & manageBit) != (newPermissions & manageBit);
        if (operatorPerms != -1 && isChangingManageBit)
            return BadRequest("安全限制：您没有权限修改‘管理用户’这一核心权限位。");

        // C. 自我保护：不能取消自己的管理权
        if (operatorName == targetUser.UserName && (newPermissions & manageBit) == 0)
            return BadRequest("操作终止：您不能移除自己的管理权限。");

        // ================== 你的原逻辑结束 ==================

        // --- 日志准备：计算差异 (仅当逻辑通过后执行) ---
        var added = (newPermissions ^ targetUser.Permissions) & newPermissions;
        var removed = (newPermissions ^ targetUser.Permissions) & targetUser.Permissions;

        string detail = $"[权限变更] ";
        if (added != 0) detail += $"+新增:{FormatPerms(added)} ";
        if (removed != 0) detail += $"-移除:{FormatPerms(removed)}";
        if (added == 0 && removed == 0) detail = "无实际权限变动";

        // --- 创建日志对象 ---
        var log = new AuditLogEntity
        {
            OperatorName = operatorName,
            TargetName = targetUser.UserName,
            OldPermissions = targetUser.Permissions,
            NewPermissions = newPermissions,
            ChangeDetail = detail,
            CreateTime = DateTime.Now,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        };

        // 3. 执行更新与记录
        targetUser.Permissions = newPermissions;
        _db.AuditLogs.Add(log); // 记录日志

        await _db.SaveChangesAsync();

        return Ok();
    }

    private string FormatPerms(long p) =>
        string.Join(", ", Enum.GetValues<UserPermissions>()
            .Cast<UserPermissions>()
            .Where(x => (long)x > 0 && (p & (long)x) != 0));

    /// <summary>
    /// 删除用户 (仅限 Ultra 权限)
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var operatorPerms = GetOperatorPermissions();
        if (operatorPerms != -1) return Forbid("权限不足：仅限超级管理员(Ultra)删除用户。");

        var targetUser = await _db.Users.FindAsync(id);
        if (targetUser == null) return NotFound();

        // 禁止删除自己
        if (targetUser.UserName == User.Identity?.Name)
            return BadRequest("非法操作：您不能删除当前登录的账号。");

        _db.Users.Remove(targetUser);
        await _db.SaveChangesAsync();

        return NoContent();
    }


    /// <summary>
    /// 修改个人密码 (任何已登录用户)
    /// </summary>
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
    {
        // 1. 从 Token 获取当前登录的用户名 (绝对安全，不可伪造)
        var currentUserName = User.Identity?.Name;
        if (string.IsNullOrEmpty(currentUserName)) return Unauthorized();

        // 2. 查找用户
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == currentUserName);
        if (user == null) return NotFound("用户不存在。");

        // 3. 校验旧密码
        if (!BCrypt.Net.BCrypt.Verify(model.OldPassword, user.Password))
        {
            return BadRequest("旧密码输入错误。");
        }

        // 4. 加密并保存新密码
        user.Password = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
        await _db.SaveChangesAsync();

        return Ok("密码修改成功。");
    }

    /// <summary>
    /// 重置他人密码 (仅限管理员/Ultra)
    /// </summary>
    [HttpPut("{id}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] string newPassword)
    {
        var operatorPerms = GetOperatorPermissions();

        // 只有拥有 ManageUsers 权限的人才能重置他人密码
        if (operatorPerms != -1 && (operatorPerms & (long)UserPermissions.ManageUsers) == 0)
            return Forbid("权限不足：您没有重置他人密码的权限。");

        var targetUser = await _db.Users.FindAsync(id);
        if (targetUser == null) return NotFound();

        // 安全保护：普通管理员不能重置 Ultra 的密码
        if (targetUser.Permissions == -1 && operatorPerms != -1)
            return Forbid("权限不足：无法重置超级管理员的密码。");

        targetUser.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await _db.SaveChangesAsync();

        return Ok($"用户 {targetUser.UserName} 的密码已重置。");
    }

    // 私有辅助方法：获取操作者权限位
    private long GetOperatorPermissions()
    {
        var claim = User.FindFirst("Permissions")?.Value;
        return long.TryParse(claim, out var p) ? p : 0;
    }
}