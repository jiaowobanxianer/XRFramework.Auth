using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Extensions.Logging;

namespace XRFramework.Auth
{
    /// <summary>
    /// 权限守卫结构体，提供基于表达式树的权限检查和方法调用功能，适用于不方便使用接口代理的场景（如 MonoBehaviour），通过手动解析表达式树来提取方法信息和参数，避免了 Compile() 带来的性能开销。
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public readonly struct AuthGuard<T> where T : class
    {
        private readonly T _target;
        private readonly long _perms;

        public AuthGuard(T target, object perms)
        {
            _target = target;
            _perms = Convert.ToInt64(perms);
        }

        public void Call(Expression<Action<T>> expression)
        {
            try
            {
                if (expression.Body is MethodCallExpression methodCall)
                {
                    MethodInfo method = methodCall.Method;

                    if (AuthEngine.CanExecute(method, _perms))
                    {
                        // 优化：手动提取参数，避免 expression.Compile()
                        object[] args = methodCall.Arguments.Select(EvaluateExpression).ToArray();
                        method.Invoke(_target, args);
                    }
                }
            }
            catch (Exception ex)
            {
                AuthEngine.Logger.LogError(ex, $"[Auth] Exception during method call: {ex.Message}");
            }
        }

        // 递归解析表达式树中的常量或变量
        private object EvaluateExpression(Expression expr)
        {
            try
            {
                if (expr is ConstantExpression ce) return ce.Value;
                if (expr is MemberExpression me && me.Expression is ConstantExpression target)
                {
                    if (me.Member is FieldInfo fi) return fi.GetValue(target.Value);
                    if (me.Member is PropertyInfo pi) return pi.GetValue(target.Value);
                }

                // 兜底方案：简单场景推荐使用常量或变量字段
                return Expression.Lambda(expr).Compile().DynamicInvoke();
            }
            catch (Exception ex)
            {
                AuthEngine.Logger.LogError(ex, $"[Auth] Failed to evaluate expression: {ex.Message}");
                return null;
            }
        }
    }
}