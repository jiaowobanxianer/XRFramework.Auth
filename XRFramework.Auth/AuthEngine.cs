using System;
using System.Reflection;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using XRFramework.Auth.Attributes;
using XRFramework.Auth.Shared.Enums;

namespace XRFramework.Auth
{
    public static class AuthEngine
    {
        private static readonly ConcurrentDictionary<MemberInfo, (long Value, AuthMode Mode)?> _cache =
            new ConcurrentDictionary<MemberInfo, (long Value, AuthMode Mode)?>();

        static readonly Dictionary<UserRole, UserPermissions> RolePermissions =
            new Dictionary<UserRole, UserPermissions>
            {
                [UserRole.Guest] = UserPermissions.ViewTwin,
                [UserRole.Engineer] =
                    UserPermissions.ViewTwin |
                    UserPermissions.ControlDevice |
                    UserPermissions.ExportData,
                [UserRole.Admin] =
                    UserPermissions.ViewTwin |
                    UserPermissions.ControlDevice |
                    UserPermissions.ConfigureSystem |
                    UserPermissions.ManageUsers |
                    UserPermissions.ExportData,
                [UserRole.UltraAdmin] = UserPermissions.Ultra
            };

        /// <summary>
        /// 日志记录器，默认使用 NullLogger 实现，用户可以通过设置 Logger 属性来启用实际的日志记录功能，以便在权限检查失败时记录详细的日志信息，帮助调试和审计权限问题。
        /// </summary>
        public static ILogger Logger { get; set; } = NullLogger.Instance;

        /// <summary>
        /// 核心权限检查方法，接受一个成员信息（方法、类或属性）和用户权限值，返回一个布尔值表示是否满足权限要求。
        /// 方法内部使用缓存来存储成员的权限要求，避免重复反射获取特性带来的性能开销。
        /// 权限检查逻辑根据特性的 AuthMode 来决定是全匹配还是任意匹配，并在权限不足时记录详细的日志信息以便调试和审计。
        /// </summary>
        /// <param name="member">判断是否可执行的成员</param>
        /// <param name="userPerms">权限</param>
        /// <returns>是否可执行</returns>
        public static bool CanExecute(MemberInfo member, long userPerms)
        {
            var requirement = _cache.GetOrAdd(member, m =>
            {
                // 获取特性，注意这里加上 true 以支持继承
                var attr = m.GetCustomAttribute<RequirePermissionAttribute>(true)
                           ?? m.DeclaringType?.GetCustomAttribute<RequirePermissionAttribute>(true);

                // 显式强转 null，或者确保返回类型一致
                return attr != null
                    ? (attr.RequiredValue, attr.Mode)
                    : ((long, AuthMode)?)null;
            });

            if (requirement == null) return true;

            var (reqValue, mode) = requirement.Value;
            bool passed = mode == AuthMode.All
                ? (userPerms & reqValue) == reqValue
                : (userPerms & reqValue) != 0;

            if (!passed)
            {
                Logger.LogWarning($"[Auth] Access Denied: Member '{member.Name}'. " +
                                  $"Required: {reqValue} ({mode}), User has: {userPerms}");
            }

            return passed;
        }

        public static long GetPermissionsForRole(UserRole role)
        {
            return (long)(RolePermissions.GetValueOrDefault(role, UserPermissions.None));
        }
    }
}