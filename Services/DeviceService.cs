using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ADBController.Models;
using Microsoft.Extensions.Logging;

namespace ADBController.Services
{
    /// <summary>
    /// 设备服务实现
    /// </summary>
    public class DeviceService : IDeviceService
    {
        private readonly IADBService _adbService;
        private readonly ILogger<DeviceService> _logger;

        public DeviceService(IADBService adbService, ILogger<DeviceService> logger)
        {
            _adbService = adbService;
            _logger = logger;
        }

        public async Task<AndroidDevice?> GetDeviceInfoAsync(string deviceId)
        {
            try
            {
                var devices = await _adbService.GetDevicesAsync();
                return devices.FirstOrDefault(d => d.Id == deviceId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting device info for {deviceId}");
                return null;
            }
        }

        public async Task<List<StorageInfo>> GetStorageInfoAsync(string deviceId)
        {
            var storageList = new List<StorageInfo>();

            try
            {
                var result = await _adbService.ExecuteShellCommandAsync(deviceId, "df -h");
                if (!result.Success)
                {
                    _logger.LogError($"Failed to get storage info: {result.Error}");
                    return storageList;
                }

                var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                
                foreach (var line in lines.Skip(1)) // 跳过标题行
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 6)
                    {
                        var storage = new StorageInfo
                        {
                            Filesystem = parts[0],
                            Size = parts[1],
                            Used = parts[2],
                            Available = parts[3],
                            UsagePercentage = parts[4],
                            MountPoint = parts[5]
                        };

                        storageList.Add(storage);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting storage info for {deviceId}");
            }

            return storageList;
        }

        public async Task<List<AppInfo>> GetInstalledAppsAsync(string deviceId, bool includeSystemApps = false)
        {
            var apps = new List<AppInfo>();

            try
            {
                string command = includeSystemApps ? "pm list packages -f" : "pm list packages -f -3";
                var result = await _adbService.ExecuteShellCommandAsync(deviceId, command);
                
                if (!result.Success)
                {
                    _logger.LogError($"Failed to get app list: {result.Error}");
                    return apps;
                }

                var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    // 解析格式: package:/data/app/com.example.app-1/base.apk=com.example.app
                    var match = Regex.Match(line, @"package:(.+?)=(.+)");
                    if (match.Success)
                    {
                        var packageName = match.Groups[2].Value.Trim();
                        var apkPath = match.Groups[1].Value.Trim();

                        var app = new AppInfo
                        {
                            PackageName = packageName,
                            IsSystemApp = !apkPath.StartsWith("/data/app/")
                        };

                        // 获取应用详细信息
                        await GetAppDetailsAsync(deviceId, app);
                        apps.Add(app);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting app list for {deviceId}");
            }

            return apps.OrderBy(a => a.Name).ToList();
        }

        private async Task GetAppDetailsAsync(string deviceId, AppInfo app)
        {
            try
            {
                // 获取应用包信息
                var result = await _adbService.ExecuteShellCommandAsync(deviceId, $"dumpsys package {app.PackageName}");
                if (result.Success)
                {
                    var output = result.Output;

                    // 解析版本名称
                    var versionNameMatch = Regex.Match(output, @"versionName=([^\s]+)");
                    if (versionNameMatch.Success)
                        app.Version = versionNameMatch.Groups[1].Value;

                    // 解析版本代码
                    var versionCodeMatch = Regex.Match(output, @"versionCode=(\d+)");
                    if (versionCodeMatch.Success)
                        app.VersionCode = versionCodeMatch.Groups[1].Value;

                    // 解析安装时间
                    var installTimeMatch = Regex.Match(output, @"firstInstallTime=([^\s]+)");
                    if (installTimeMatch.Success && long.TryParse(installTimeMatch.Groups[1].Value, out var installTime))
                        app.InstallTime = installTime;

                    // 解析更新时间
                    var updateTimeMatch = Regex.Match(output, @"lastUpdateTime=([^\s]+)");
                    if (updateTimeMatch.Success && long.TryParse(updateTimeMatch.Groups[1].Value, out var updateTime))
                        app.UpdateTime = updateTime;

                    // 检查是否启用
                    app.IsEnabled = !output.Contains("enabled=false");
                }

                // 获取应用名称（通过 pm 命令）
                if (string.IsNullOrEmpty(app.Name))
                {
                    var nameResult = await _adbService.ExecuteShellCommandAsync(deviceId, $"pm list packages -f {app.PackageName}");
                    if (nameResult.Success)
                    {
                        // 从输出中提取应用名称，如果无法获取，使用包名
                        app.Name = app.PackageName;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting app details for {app.PackageName}");
                app.Name = app.PackageName; // 使用包名作为后备
            }
        }

        public async Task<AdbResult> InstallApkAsync(string deviceId, string apkPath)
        {
            try
            {
                if (!File.Exists(apkPath))
                {
                    return new AdbResult
                    {
                        Success = false,
                        Error = "APK 文件不存在"
                    };
                }

                _logger.LogInformation($"Installing APK: {apkPath} to device: {deviceId}");
                return await _adbService.ExecuteCommandAsync($"-s {deviceId} install -r \"{apkPath}\"", 60000);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error installing APK {apkPath} to {deviceId}");
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        public async Task<AdbResult> UninstallAppAsync(string deviceId, string packageName)
        {
            try
            {
                _logger.LogInformation($"Uninstalling package: {packageName} from device: {deviceId}");
                return await _adbService.ExecuteCommandAsync($"-s {deviceId} uninstall {packageName}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error uninstalling {packageName} from {deviceId}");
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        public async Task<AdbResult> TakeScreenshotAsync(string deviceId, string savePath)
        {
            try
            {
                var tempPath = "/sdcard/screenshot_temp.png";
                
                // 在设备上截图
                var screenshotResult = await _adbService.ExecuteShellCommandAsync(deviceId, $"screencap -p {tempPath}");
                if (!screenshotResult.Success)
                {
                    return screenshotResult;
                }

                // 拉取到本地
                var pullResult = await _adbService.ExecuteCommandAsync($"-s {deviceId} pull {tempPath} \"{savePath}\"");
                
                // 清理临时文件
                await _adbService.ExecuteShellCommandAsync(deviceId, $"rm {tempPath}");

                return pullResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error taking screenshot for {deviceId}");
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        public async Task<Dictionary<string, string>> GetBatteryInfoAsync(string deviceId)
        {
            var batteryInfo = new Dictionary<string, string>();

            try
            {
                var result = await _adbService.ExecuteShellCommandAsync(deviceId, "dumpsys battery");
                if (result.Success)
                {
                    var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines)
                    {
                        var trimmed = line.Trim();
                        if (trimmed.Contains(':'))
                        {
                            var parts = trimmed.Split(':', 2);
                            if (parts.Length == 2)
                            {
                                batteryInfo[parts[0].Trim()] = parts[1].Trim();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting battery info for {deviceId}");
            }

            return batteryInfo;
        }

        public async Task<string> GetCpuInfoAsync(string deviceId)
        {
            try
            {
                var result = await _adbService.ExecuteShellCommandAsync(deviceId, "cat /proc/cpuinfo");
                return result.Success ? result.Output : "无法获取 CPU 信息";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting CPU info for {deviceId}");
                return "获取 CPU 信息时出错";
            }
        }

        public async Task<Dictionary<string, string>> GetMemoryInfoAsync(string deviceId)
        {
            var memInfo = new Dictionary<string, string>();

            try
            {
                var result = await _adbService.ExecuteShellCommandAsync(deviceId, "cat /proc/meminfo");
                if (result.Success)
                {
                    var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines.Take(10)) // 只取前10行重要信息
                    {
                        var trimmed = line.Trim();
                        if (trimmed.Contains(':'))
                        {
                            var parts = trimmed.Split(':', 2);
                            if (parts.Length == 2)
                            {
                                memInfo[parts[0].Trim()] = parts[1].Trim();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting memory info for {deviceId}");
            }

            return memInfo;
        }

        public async Task<AdbResult> RebootDeviceAsync(string deviceId)
        {
            try
            {
                _logger.LogInformation($"Rebooting device: {deviceId}");
                return await _adbService.ExecuteCommandAsync($"-s {deviceId} reboot");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error rebooting device {deviceId}");
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        public async Task<AdbResult> RebootToRecoveryAsync(string deviceId)
        {
            try
            {
                _logger.LogInformation($"Rebooting device to recovery: {deviceId}");
                return await _adbService.ExecuteCommandAsync($"-s {deviceId} reboot recovery");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error rebooting device to recovery {deviceId}");
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        public async Task<AdbResult> RebootToBootloaderAsync(string deviceId)
        {
            try
            {
                _logger.LogInformation($"Rebooting device to bootloader: {deviceId}");
                return await _adbService.ExecuteCommandAsync($"-s {deviceId} reboot bootloader");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error rebooting device to bootloader {deviceId}");
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }
    }
}