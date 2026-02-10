using System;

namespace XRFramework.Auth.Shared.Enums
{
    [Serializable]
    [Flags]
    public enum UserPermissions
    {
        None = 0,
        ViewTwin = 1 << 0,       // 1 (游客基础)
        ControlDevice = 1 << 1,  // 2 (工程师核心)
        ConfigureSystem = 1 << 2, // 4 (管理员核心)
        ManageUsers = 1 << 3,    // 8 (超管核心)
        ExportData = 1 << 4,     // 16
        Ultra = -1, // 组合权限，包含所有权限（超超超超超管专用）
        // 组合权限（快捷定义）
        
    }
}