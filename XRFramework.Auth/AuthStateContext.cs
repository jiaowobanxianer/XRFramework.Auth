using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace XRFramework.Auth
{
    /// <summary>
    /// 全局权限状态管理器，负责存储当前用户的权限值，并通知订阅者更新状态。
    /// </summary>
    public static class AuthStateContext
    {
        private static long _currentUserPermissions;

        // 订阅列表：Action<当前权限值>
        private static readonly List<Action<long>> _listeners = new List<Action<long>>();

        public static long CurrentPermissions
        {
            get => _currentUserPermissions;
            set
            {
                if (_currentUserPermissions == value) return;
                _currentUserPermissions = value;
                NotifyListeners();
            }
        }

        public static void Subscribe(Action<long> onPermissionsChanged)
        {
            _listeners.Add(onPermissionsChanged);
            // 订阅时立即触发一次，确保 UI 初始化状态正确
            onPermissionsChanged?.Invoke(_currentUserPermissions);
        }

        public static void Unsubscribe(Action<long> onPermissionsChanged)
        {
            _listeners.Remove(onPermissionsChanged);
        }

        public static void ChangePermissionsWithoutNotify(long newPermissions)
        {
            _currentUserPermissions = newPermissions;
        }

        public static void NotifyListeners()
        {
            NotifyListenersInternal();
        }

        private static void NotifyListenersInternal()
        {
            foreach (var listener in _listeners)
            {
                try
                {
                    listener?.Invoke(_currentUserPermissions);
                }
                catch (Exception ex)
                {
                    AuthEngine.Logger.LogError(ex, $"[AuthStateContext] Exception in listener: {ex.Message}");
                }
            }
        }
    }
}