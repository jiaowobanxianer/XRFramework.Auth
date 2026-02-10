using System;
using XRFramework.Auth.Shared.Enums;

namespace XRFramework.Auth.Attributes
{
    /// <summary>
    /// 权限要求特性，用于标注需要特定权限才能访问的方法、类或属性。
    /// 通过指定一个权限值（通常是一个位掩码）和一个权限检查模式（All 或 Any），来定义访问控制规则。
    /// 在运行时，权限系统会根据当前用户的权限值和特性中定义的要求进行验证，决定是否允许访问被标注的成员。
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class | AttributeTargets.Property, Inherited = true)]
    public class RequirePermissionAttribute : Attribute
    {
        public long RequiredValue { get; }
        public AuthMode Mode { get; set; }

        public RequirePermissionAttribute(object permissions, AuthMode mode = AuthMode.All)
        {
            RequiredValue = Convert.ToInt64(permissions);
            Mode = mode;
        }
    }
}