using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using ADBController.Models;
using ADBController.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace ADBController.ViewModels
{
    /// <summary>
    /// 主窗口视图模型
    /// </summary>
    public partial class MainViewModel : ObservableObject
    {
        private readonly IADBService _adbService;
        private readonly ILogger<MainViewModel> _logger;
        private readonly System.Timers.Timer _deviceRefreshTimer;

        [ObservableProperty]
        private bool _isAdbAvailable;

        [ObservableProperty]
        private string _adbVersion = "未知";

        [ObservableProperty]
        private AndroidDevice? _selectedDevice;

        [ObservableProperty]
        private bool _isRefreshing;

        [ObservableProperty]
        private string _statusMessage = "就绪";

        [ObservableProperty]
        private int _selectedTabIndex;

        public ObservableCollection<AndroidDevice> Devices { get; } = new();

        public MainViewModel(IADBService adbService, ILogger<MainViewModel> logger)
        {
            _adbService = adbService;
            _logger = logger;

            // 设置定时器，每5秒检查一次设备状态
            _deviceRefreshTimer = new System.Timers.Timer(5000);
            _deviceRefreshTimer.Elapsed += async (s, e) => await RefreshDevicesAsync();
            _deviceRefreshTimer.AutoReset = true;
        }

        public async Task InitializeAsync()
        {
            try
            {
                StatusMessage = "检查 ADB 可用性...";
                IsAdbAvailable = await _adbService.IsAdbAvailableAsync();
                
                if (IsAdbAvailable)
                {
                    AdbVersion = await _adbService.GetAdbVersionAsync();
                    StatusMessage = "ADB 可用";
                    await RefreshDevicesAsync();
                    _deviceRefreshTimer.Start();
                }
                else
                {
                    StatusMessage = "ADB 不可用，请检查安装路径";
                    _logger.LogWarning("ADB is not available");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing MainViewModel");
                StatusMessage = $"初始化失败: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task RefreshDevicesAsync()
        {
            if (IsRefreshing) return;

            try
            {
                IsRefreshing = true;
                StatusMessage = "刷新设备列表...";

                var devices = await _adbService.GetDevicesAsync();
                
                // 在 UI 线程上更新设备列表
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Devices.Clear();
                    foreach (var device in devices)
                    {
                        Devices.Add(device);
                    }

                    // 如果当前选中的设备不在列表中，清除选择
                    if (SelectedDevice != null && !devices.Any(d => d.Id == SelectedDevice.Id))
                    {
                        SelectedDevice = null;
                    }
                });

                StatusMessage = $"找到 {devices.Count} 个设备";
                _logger.LogInformation($"Found {devices.Count} devices");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing devices");
                StatusMessage = $"刷新设备失败: {ex.Message}";
            }
            finally
            {
                IsRefreshing = false;
            }
        }

        [RelayCommand]
        private async Task RestartAdbServerAsync()
        {
            try
            {
                StatusMessage = "重启 ADB 服务器...";
                
                var result = await _adbService.RestartAdbServerAsync();
                if (result.Success)
                {
                    StatusMessage = "ADB 服务器重启成功";
                    await Task.Delay(2000); // 等待服务器启动
                    await RefreshDevicesAsync();
                }
                else
                {
                    StatusMessage = $"重启 ADB 服务器失败: {result.Error}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restarting ADB server");
                StatusMessage = $"重启 ADB 服务器出错: {ex.Message}";
            }
        }

        [RelayCommand]
        private void SelectDevice(AndroidDevice? device)
        {
            SelectedDevice = device;
            if (device != null)
            {
                StatusMessage = $"已选择设备: {device}";
                _logger.LogInformation($"Selected device: {device.Id}");
            }
            else
            {
                StatusMessage = "未选择设备";
            }
        }

        [RelayCommand]
        private void ChangeTab(int tabIndex)
        {
            SelectedTabIndex = tabIndex;
        }

        partial void OnSelectedDeviceChanged(AndroidDevice? value)
        {
            // 通知设备选择变化
            DeviceSelectionChanged?.Invoke(value);
        }

        public event Action<AndroidDevice?>? DeviceSelectionChanged;

        public void Dispose()
        {
            _deviceRefreshTimer?.Stop();
            _deviceRefreshTimer?.Dispose();
        }
    }
}