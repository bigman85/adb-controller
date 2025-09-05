using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ADBController.Models;
using Microsoft.Extensions.Logging;

namespace ADBController.Services
{
    /// <summary>
    /// ADB 服务实现
    /// </summary>
    public class ADBService : IADBService
    {
        private readonly ILogger<ADBService> _logger;
        private readonly string _adbPath;

        public ADBService(ILogger<ADBService> logger)
        {
            _logger = logger;
            _adbPath = FindAdbPath();
        }

        /// <summary>
        /// 查找 ADB 可执行文件路径
        /// </summary>
        private string FindAdbPath()
        {
            // 1. 检查环境变量 PATH
            var pathVariable = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(pathVariable))
            {
                var paths = pathVariable.Split(Path.PathSeparator);
                foreach (var path in paths)
                {
                    var adbPath = Path.Combine(path, "adb.exe");
                    if (File.Exists(adbPath))
                    {
                        _logger.LogInformation($"Found ADB in PATH: {adbPath}");
                        return adbPath;
                    }
                }
            }

            // 2. 检查常见的 Android SDK 安装路径
            var commonPaths = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Android", "Sdk", "platform-tools", "adb.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Android", "android-sdk", "platform-tools", "adb.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Android", "android-sdk", "platform-tools", "adb.exe"),
                "C:\\Android\\platform-tools\\adb.exe",
                "C:\\android-sdk\\platform-tools\\adb.exe"
            };

            foreach (var path in commonPaths)
            {
                if (File.Exists(path))
                {
                    _logger.LogInformation($"Found ADB at: {path}");
                    return path;
                }
            }

            // 3. 检查当前目录
            var currentDirAdb = Path.Combine(Directory.GetCurrentDirectory(), "adb.exe");
            if (File.Exists(currentDirAdb))
            {
                _logger.LogInformation($"Found ADB in current directory: {currentDirAdb}");
                return currentDirAdb;
            }

            _logger.LogWarning("ADB not found in common locations");
            return "adb"; // 假设在 PATH 中
        }

        public async Task<bool> IsAdbAvailableAsync()
        {
            try
            {
                var result = await ExecuteCommandAsync("version");
                return result.Success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking ADB availability");
                return false;
            }
        }

        public async Task<string> GetAdbVersionAsync()
        {
            try
            {
                var result = await ExecuteCommandAsync("version");
                return result.Success ? result.Output : "Unknown";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ADB version");
                return "Error";
            }
        }

        public async Task<AdbResult> ExecuteCommandAsync(string command, int timeoutMs = 30000)
        {
            try
            {
                _logger.LogDebug($"Executing ADB command: {command}");

                using var process = new Process();
                process.StartInfo.FileName = _adbPath;
                process.StartInfo.Arguments = command;
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.RedirectStandardError = true;
                process.StartInfo.CreateNoWindow = true;
                process.StartInfo.StandardOutputEncoding = Encoding.UTF8;
                process.StartInfo.StandardErrorEncoding = Encoding.UTF8;

                var output = new StringBuilder();
                var error = new StringBuilder();

                process.OutputDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                        output.AppendLine(e.Data);
                };

                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                        error.AppendLine(e.Data);
                };

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                bool finished = await Task.Run(() => process.WaitForExit(timeoutMs));

                if (!finished)
                {
                    process.Kill();
                    _logger.LogWarning($"ADB command timed out: {command}");
                    return new AdbResult
                    {
                        Success = false,
                        Error = "Command timed out",
                        ExitCode = -1
                    };
                }

                var result = new AdbResult
                {
                    Success = process.ExitCode == 0,
                    Output = output.ToString().Trim(),
                    Error = error.ToString().Trim(),
                    ExitCode = process.ExitCode
                };

                if (!result.Success)
                {
                    _logger.LogWarning($"ADB command failed: {command}, Exit code: {process.ExitCode}, Error: {result.Error}");
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error executing ADB command: {command}");
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message,
                    ExitCode = -1
                };
            }
        }

        public async Task<AdbResult> ExecuteShellCommandAsync(string deviceId, string command, int timeoutMs = 30000)
        {
            var adbCommand = $"-s {deviceId} shell {command}";
            return await ExecuteCommandAsync(adbCommand, timeoutMs);
        }

        public async Task<List<AndroidDevice>> GetDevicesAsync()
        {
            var devices = new List<AndroidDevice>();

            try
            {
                var result = await ExecuteCommandAsync("devices -l");
                if (!result.Success)
                {
                    _logger.LogError($"Failed to get devices: {result.Error}");
                    return devices;
                }

                var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                
                foreach (var line in lines.Skip(1)) // 跳过第一行 "List of devices attached"
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 2) continue;

                    var device = new AndroidDevice
                    {
                        Id = parts[0],
                        Status = parts[1]
                    };

                    // 解析设备信息
                    if (parts.Length > 2)
                    {
                        foreach (var part in parts.Skip(2))
                        {
                            if (part.StartsWith("model:"))
                                device.Model = part.Substring(6);
                            else if (part.StartsWith("product:"))
                                device.Brand = part.Substring(8);
                        }
                    }

                    // 如果设备在线，获取更多详细信息
                    if (device.IsOnline)
                    {
                        await GetDeviceDetailsAsync(device);
                    }

                    devices.Add(device);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting device list");
            }

            return devices;
        }

        private async Task GetDeviceDetailsAsync(AndroidDevice device)
        {
            try
            {
                // 获取设备型号
                if (string.IsNullOrEmpty(device.Model))
                {
                    var modelResult = await ExecuteShellCommandAsync(device.Id, "getprop ro.product.model");
                    if (modelResult.Success)
                        device.Model = modelResult.Output.Trim();
                }

                // 获取品牌
                if (string.IsNullOrEmpty(device.Brand))
                {
                    var brandResult = await ExecuteShellCommandAsync(device.Id, "getprop ro.product.brand");
                    if (brandResult.Success)
                        device.Brand = brandResult.Output.Trim();
                }

                // 获取 Android 版本
                var versionResult = await ExecuteShellCommandAsync(device.Id, "getprop ro.build.version.release");
                if (versionResult.Success)
                    device.AndroidVersion = versionResult.Output.Trim();

                // 获取 API 级别
                var apiResult = await ExecuteShellCommandAsync(device.Id, "getprop ro.build.version.sdk");
                if (apiResult.Success)
                    device.ApiLevel = apiResult.Output.Trim();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting device details for {device.Id}");
            }
        }

        public async Task<AdbResult> RestartAdbServerAsync()
        {
            await KillAdbServerAsync();
            await Task.Delay(1000); // 等待服务器完全停止
            return await StartAdbServerAsync();
        }

        public async Task<AdbResult> StartAdbServerAsync()
        {
            return await ExecuteCommandAsync("start-server");
        }

        public async Task<AdbResult> KillAdbServerAsync()
        {
            return await ExecuteCommandAsync("kill-server");
        }
    }
}