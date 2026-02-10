using XRFramework.Auth.Api.Entities;
using XRFramework.Auth.Shared.Models;

namespace XRFramework.Auth.Api;

using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<AuditLogEntity> AuditLogs => Set<AuditLogEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 可以在这里初始化种子数据（例如初始化一个 Ultra 用户）
        modelBuilder.Entity<UserEntity>().HasData(new UserEntity
        {
            Id = 1,
            UserName = "ultraadmin",
            Password = BCrypt.Net.BCrypt.HashPassword("123456"), // 建议使用 BCrypt 加密
            Permissions = -1 // Ultra
        });
    }
}