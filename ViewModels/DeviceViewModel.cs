using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using ADBController.Models;
using ADBController.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace ADBController.ViewModels
{
    /// <summary>
    /// 设备信息视图模型
    /// </summary>
    public partial class DeviceViewModel : ObservableObject
    {
        private readonly IDeviceService _deviceService;
        private readonly ILogger<DeviceViewModel> _logger;

        [ObservableProperty]
        private AndroidDevice? _currentDevice;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _statusMessage = "请选择设备";

        public ObservableCollection<StorageInfo> StorageInfos { get; } = new();
        public ObservableCollection<KeyValuePair<string, string>> BatteryInfo { get; } = new();
        public ObservableCollection<KeyValuePair<string, string>> MemoryInfo { get; } = new();

        [ObservableProperty]
        private string _cpuInfo = "";

        public DeviceViewModel(IDeviceService deviceService, ILogger<DeviceViewModel> logger)
        {
            _deviceService = deviceService;
            _logger = logger;
        }

        public async Task SetDeviceAsync(AndroidDevice? device)
        {
            CurrentDevice = device;
            
            if (device == null)
            {
                StatusMessage = "请选择设备";
                StorageInfos.Clear();
                BatteryInfo.Clear();
                MemoryInfo.Clear();
                CpuInfo = "";
                return;
            }

            if (!device.IsOnline)
            {
                StatusMessage = "设备离线";
                return;
            }

            await RefreshDeviceInfoAsync();
        }

        [RelayCommand]
        private async Task RefreshDeviceInfoAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
                return;

            try
            {
                IsLoading = true;
                StatusMessage = "加载设备信息...";

                // 并行获取各种信息
                var tasks = new[]
                {
                    LoadStorageInfoAsync(),
                    LoadBatteryInfoAsync(),
                    LoadMemoryInfoAsync(),
                    LoadCpuInfoAsync()
                };

                await Task.WhenAll(tasks);
                StatusMessage = "设备信息加载完成";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error refreshing device info for {CurrentDevice?.Id}");
                StatusMessage = $"加载设备信息失败: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadStorageInfoAsync()
        {
            if (CurrentDevice?.Id == null) return;

            try
            {
                var storageList = await _deviceService.GetStorageInfoAsync(CurrentDevice.Id);
                
                StorageInfos.Clear();
                foreach (var storage in storageList)
                {
                    StorageInfos.Add(storage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading storage info");
            }
        }

        private async Task LoadBatteryInfoAsync()
        {
            if (CurrentDevice?.Id == null) return;

            try
            {
                var batteryDict = await _deviceService.GetBatteryInfoAsync(CurrentDevice.Id);
                
                BatteryInfo.Clear();
                foreach (var kvp in batteryDict)
                {
                    BatteryInfo.Add(kvp);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading battery info");
            }
        }

        private async Task LoadMemoryInfoAsync()
        {
            if (CurrentDevice?.Id == null) return;

            try
            {
                var memoryDict = await _deviceService.GetMemoryInfoAsync(CurrentDevice.Id);
                
                MemoryInfo.Clear();
                foreach (var kvp in memoryDict)
                {
                    MemoryInfo.Add(kvp);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading memory info");
            }
        }

        private async Task LoadCpuInfoAsync()
        {
            if (CurrentDevice?.Id == null) return;

            try
            {
                CpuInfo = await _deviceService.GetCpuInfoAsync(CurrentDevice.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading CPU info");
                CpuInfo = "获取 CPU 信息失败";
            }
        }

        [RelayCommand]
        private async Task TakeScreenshotAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
                return;

            try
            {
                StatusMessage = "正在截图...";

                // 创建Screenshots目录
                var screenshotDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "ADBController",
                    "Screenshots"
                );
                Directory.CreateDirectory(screenshotDir);

                // 生成文件名
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                var filename = $"screenshot_{CurrentDevice.Id}_{timestamp}.png";
                var savePath = Path.Combine(screenshotDir, filename);

                var result = await _deviceService.TakeScreenshotAsync(CurrentDevice.Id, savePath);
                
                if (result.Success)
                {
                    StatusMessage = $"截图已保存到: {savePath}";
                    _logger.LogInformation($"Screenshot saved to: {savePath}");
                    
                    // 询问是否打开截图
                    await OpenScreenshotAsync(savePath);
                }
                else
                {
                    StatusMessage = $"截图失败: {result.Error}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error taking screenshot");
                StatusMessage = $"截图出错: {ex.Message}";
            }
        }

        private async Task OpenScreenshotAsync(string imagePath)
        {
            try
            {
                await Task.Run(() =>
                {
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = imagePath,
                        UseShellExecute = true
                    };
                    System.Diagnostics.Process.Start(psi);
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error opening screenshot");
            }
        }

        [RelayCommand]
        private async Task RebootDeviceAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
                return;

            try
            {
                StatusMessage = "正在重启设备...";
                
                var result = await _deviceService.RebootDeviceAsync(CurrentDevice.Id);
                
                if (result.Success)
                {
                    StatusMessage = "设备重启命令已发送";
                }
                else
                {
                    StatusMessage = $"重启设备失败: {result.Error}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rebooting device");
                StatusMessage = $"重启设备出错: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task RebootToRecoveryAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
                return;

            try
            {
                StatusMessage = "正在重启到恢复模式...";
                
                var result = await _deviceService.RebootToRecoveryAsync(CurrentDevice.Id);
                
                if (result.Success)
                {
                    StatusMessage = "设备重启到恢复模式命令已发送";
                }
                else
                {
                    StatusMessage = $"重启到恢复模式失败: {result.Error}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rebooting to recovery");
                StatusMessage = $"重启到恢复模式出错: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task RebootToBootloaderAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
                return;

            try
            {
                StatusMessage = "正在重启到 Bootloader...";
                
                var result = await _deviceService.RebootToBootloaderAsync(CurrentDevice.Id);
                
                if (result.Success)
                {
                    StatusMessage = "设备重启到 Bootloader 命令已发送";
                }
                else
                {
                    StatusMessage = $"重启到 Bootloader 失败: {result.Error}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rebooting to bootloader");
                StatusMessage = $"重启到 Bootloader 出错: {ex.Message}";
            }
        }
    }
}