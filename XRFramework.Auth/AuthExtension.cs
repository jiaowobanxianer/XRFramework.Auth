using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Extensions.Logging;

namespace XRFramework.Auth
{
    public static class AuthExtensions
    {
        // 唯一的扩展方法：将对象转为“受保护的上下文”
        // 这样只有输入 .Auth() 之后才能看到 Call 方法
        /// <summary>
        /// 将任意对象包装成一个权限守卫结构体，提供基于表达式树的权限检查和方法调用功能，适用于不方便使用接口代理的场景（如 MonoBehaviour），通过手动解析表达式树来提取方法信息和参数，避免了 Compile() 带来的性能开销。
        /// </summary>
        /// <param name="target">对象</param>
        /// <param name="userPerms">用户权限</param>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public static AuthGuard<T> Auth<T>(this T target, object userPerms) where T : class
        {
            return new AuthGuard<T>(target, userPerms);
        }
    }
}