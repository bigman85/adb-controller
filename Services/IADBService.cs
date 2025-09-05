using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ADBController.Models;

namespace ADBController.Services
{
    /// <summary>
    /// ADB 服务接口
    /// </summary>
    public interface IADBService
    {
        /// <summary>
        /// 检查 ADB 是否可用
        /// </summary>
        Task<bool> IsAdbAvailableAsync();

        /// <summary>
        /// 获取 ADB 版本信息
        /// </summary>
        Task<string> GetAdbVersionAsync();

        /// <summary>
        /// 执行 ADB 命令
        /// </summary>
        Task<AdbResult> ExecuteCommandAsync(string command, int timeoutMs = 30000);

        /// <summary>
        /// 执行 ADB Shell 命令
        /// </summary>
        Task<AdbResult> ExecuteShellCommandAsync(string deviceId, string command, int timeoutMs = 30000);

        /// <summary>
        /// 获取连接的设备列表
        /// </summary>
        Task<List<AndroidDevice>> GetDevicesAsync();

        /// <summary>
        /// 重启 ADB 服务器
        /// </summary>
        Task<AdbResult> RestartAdbServerAsync();

        /// <summary>
        /// 启动 ADB 服务器
        /// </summary>
        Task<AdbResult> StartAdbServerAsync();

        /// <summary>
        /// 停止 ADB 服务器
        /// </summary>
        Task<AdbResult> KillAdbServerAsync();
    }
}