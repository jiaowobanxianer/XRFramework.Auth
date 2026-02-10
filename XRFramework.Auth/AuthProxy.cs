using System;
using System.Reflection;

namespace XRFramework.Auth
{
    /// <summary>
    /// 权限代理类，使用 DispatchProxy 实现动态代理，拦截方法调用并进行权限检查，因为使用DispatchProxy，所以仅支持接口使用。
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class AuthProxy<T> : DispatchProxy where T : class
    {
        private T _decorated;
        private long _perms;

        public static T Create(T decorated, object perms)
        {
            object proxy = Create<T, AuthProxy<T>>();
            ((AuthProxy<T>)proxy)._decorated = decorated;
            ((AuthProxy<T>)proxy)._perms = Convert.ToInt64(perms);
            return (T)proxy;
        }

        protected override object? Invoke(MethodInfo targetMethod, object[] args)
        {
            if (!AuthEngine.CanExecute(targetMethod, _perms))
            {
                return targetMethod.ReturnType.IsValueType
                    ? Activator.CreateInstance(targetMethod.ReturnType)
                    : null;
            }

            return targetMethod.Invoke(_decorated, args);
        }
    }
}