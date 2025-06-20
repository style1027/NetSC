﻿#if NOGUI

using Engine;
using Game.NetWork;
using LiteNetLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Event
{
    /// <summary>
    /// 密码验证事件处理接口
    /// </summary>
    public interface IPasswordValidationEventHandle
    {
        /// <summary>
        /// 优先等级，数值越小优先级越高
        /// </summary>
        byte FirstLevel { get; }

        /// <summary>
        /// 自定义密码验证逻辑
        /// </summary>
        /// <param name="inputPassword">用户输入的密码</param>
        /// <param name="serverPassword">服务器设置的密码</param>
        /// <param name="useExternalPassword">是否使用外部密码验证</param>
        /// <param name="nickname">用户昵称</param>
        /// <param name="communityAccountId">社区账户ID</param>
        /// <param name="ipAddress">客户端IP地址</param>
        /// <param name="netNode">网络节点</param>
        /// <param name="client">客户端信息</param>
        /// <param name="errorMessage">自定义错误消息</param>
        /// <returns>true表示验证通过，false表示验证失败</returns>
        bool ValidatePassword(string inputPassword, string serverPassword, bool useExternalPassword, 
            string nickname, string communityAccountId, string ipAddress, NetNode netNode, Client client, 
            out string errorMessage);
    }

    /// <summary>
    /// 密码验证事件管理器
    /// </summary>
    public static class PasswordValidationEventManager
    {
        private static List<IPasswordValidationEventHandle> HandleList = new List<IPasswordValidationEventHandle>();

        /// <summary>
        /// 添加密码验证处理器
        /// </summary>
        /// <param name="handleObject">处理器对象</param>
        public static void AddObject(IPasswordValidationEventHandle handleObject)
        {
            if (!HandleList.Contains(handleObject))
            {
                HandleList.Add(handleObject);
                // 按优先级排序，数值越小优先级越高
                HandleList = HandleList.OrderBy(h => h.FirstLevel).ToList();
            }
        }

        /// <summary>
        /// 移除密码验证处理器
        /// </summary>
        /// <param name="handleObject">处理器对象</param>
        public static void RemoveObject(IPasswordValidationEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject))
            {
                HandleList.Remove(handleObject);
            }
        }

        /// <summary>
        /// 执行密码验证
        /// </summary>
        /// <param name="inputPassword">用户输入的密码</param>
        /// <param name="serverPassword">服务器设置的密码</param>
        /// <param name="useExternalPassword">是否使用外部密码验证</param>
        /// <param name="nickname">用户昵称</param>
        /// <param name="communityAccountId">社区账户ID</param>
        /// <param name="ipAddress">客户端IP地址</param>
        /// <param name="netNode">网络节点</param>
        /// <param name="client">客户端信息</param>
        /// <param name="errorMessage">错误消息</param>
        /// <returns>true表示有自定义验证器处理了验证（无论成功失败），false表示没有自定义验证器处理，应使用默认验证</returns>
        public static bool ValidatePassword(string inputPassword, string serverPassword, bool useExternalPassword,
            string nickname, string communityAccountId, string ipAddress, NetNode netNode, Client client,
            out string errorMessage)
        {
            errorMessage = string.Empty;
            bool hasCustomValidation = false;

            foreach (var handler in HandleList)
            {
                try
                {
                    string customError;
                    bool validationResult = handler.ValidatePassword(inputPassword, serverPassword, useExternalPassword,
                        nickname, communityAccountId, ipAddress, netNode, client, out customError);

                    hasCustomValidation = true;

                    if (!validationResult)
                    {
                        // 验证失败，记录错误消息
                        if (!string.IsNullOrEmpty(customError))
                        {
                            if (!string.IsNullOrEmpty(errorMessage))
                            {
                                errorMessage += Environment.NewLine;
                            }
                            errorMessage += customError;
                        }
                        return true; // 有自定义验证器处理了验证，且验证失败
                    }
                    // 如果验证成功，继续检查下一个处理器
                }
                catch (Exception e)
                {
                    Log.Warning($"PasswordValidationEventManager.ValidatePassword: {e.Message}");
                    // 发生异常时继续处理下一个验证器
                }
            }

            // 如果有自定义验证器且都验证成功，返回true表示验证通过
            // 如果没有自定义验证器，返回false表示使用默认验证
            return hasCustomValidation;
        }

        /// <summary>
        /// 获取当前注册的处理器数量
        /// </summary>
        /// <returns>处理器数量</returns>
        public static int GetHandlerCount()
        {
            return HandleList.Count;
        }

        /// <summary>
        /// 清空所有处理器
        /// </summary>
        public static void ClearAllHandlers()
        {
            HandleList.Clear();
        }
    }
}

#endif
