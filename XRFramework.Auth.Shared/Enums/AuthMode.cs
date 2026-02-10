using System;

namespace XRFramework.Auth.Shared.Enums
{
    /// <summary>
    /// 权限检查模式枚举，定义了在进行权限验证时的逻辑关系：
    /// - All：要求用户必须同时满足所有指定的权限条件（逻辑与），即用户的权限值必须包含所有要求的权限位。
    /// - Any：要求用户满足至少一个指定的权限条件（逻辑或），即用户的权限值只需包含任意一个要求的权限位即可通过验证。
    /// </summary>
    [Serializable]
    public enum AuthMode { All, Any }
}