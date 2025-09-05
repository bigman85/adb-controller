using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ADBController.Models;

namespace ADBController.Services
{
    /// <summary>
    /// 设备服务接口
    /// </summary>
    public interface IDeviceService
    {
        /// <summary>
        /// 获取设备详细信息
        /// </summary>
        Task<AndroidDevice?> GetDeviceInfoAsync(string deviceId);

        /// <summary>
        /// 获取设备存储信息
        /// </summary>
        Task<List<StorageInfo>> GetStorageInfoAsync(string deviceId);

        /// <summary>
        /// 获取设备已安装的应用列表
        /// </summary>
        Task<List<AppInfo>> GetInstalledAppsAsync(string deviceId, bool includeSystemApps = false);

        /// <summary>
        /// 安装 APK 文件
        /// </summary>
        Task<AdbResult> InstallApkAsync(string deviceId, string apkPath);

        /// <summary>
        /// 卸载应用
        /// </summary>
        Task<AdbResult> UninstallAppAsync(string deviceId, string packageName);

        /// <summary>
        /// 截取屏幕快照
        /// </summary>
        Task<AdbResult> TakeScreenshotAsync(string deviceId, string savePath);

        /// <summary>
        /// 获取设备电池信息
        /// </summary>
        Task<Dictionary<string, string>> GetBatteryInfoAsync(string deviceId);

        /// <summary>
        /// 获取设备 CPU 信息
        /// </summary>
        Task<string> GetCpuInfoAsync(string deviceId);

        /// <summary>
        /// 获取设备内存信息
        /// </summary>
        Task<Dictionary<string, string>> GetMemoryInfoAsync(string deviceId);

        /// <summary>
        /// 重启设备
        /// </summary>
        Task<AdbResult> RebootDeviceAsync(string deviceId);

        /// <summary>
        /// 重启到恢复模式
        /// </summary>
        Task<AdbResult> RebootToRecoveryAsync(string deviceId);

        /// <summary>
        /// 重启到 Bootloader
        /// </summary>
        Task<AdbResult> RebootToBootloaderAsync(string deviceId);
    }
}