

using XRFramework.Auth.Shared.Enums;
using XRFramework.Auth.Shared.Models;

namespace XRFramework.Auth.ManageWeb.Models
{
    public static class MockDatabase
    {
        // 模拟内存中的用户表
        public static List<UserEntity> Users = new()
        {
            new UserEntity()
            {
                UserName = "ultraadmin",
                Password = "123", // 实际项目必须加密
                Permissions = (long)UserPermissions.Ultra // 超超超超超管，拥有所有权限
            },
            new()
            {
                UserName = "admin",
                Password = "123", // 实际项目必须加密
                Permissions = (long)UserPermissions.ManageUsers | (long)UserPermissions.ConfigureSystem
            },
            new()
            {
                UserName = "guest",
                Password = "123",
                Permissions = (long)UserPermissions.ViewTwin // 没有 ManageUsers 权限
            }
        };
    }
}