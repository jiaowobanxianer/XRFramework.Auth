using System;

namespace XRFramework.Auth.Shared.Models
{
    [Serializable]
    public class UserEntity
    {
        public int Id { get; set; } // 必须有这个，否则 Put/Delete 找不到人
        public string? UserName { get; set; }
        public long Permissions { get; set; } // 核心位掩码
        public string? Password { get; set; }
    }

    // SimpleUser.cs
    public class CurrentUserInfo
    {
        public string? UserName { get; set; }
        public long Permissions { get; set; }
        public string? Token { get; set; }
    }

    public class ChangePasswordModel
    {
        public string OldPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }
}