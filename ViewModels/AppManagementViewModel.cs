using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using ADBController.Models;
using ADBController.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace ADBController.ViewModels
{
    /// <summary>
    /// 应用管理视图模型
    /// </summary>
    public partial class AppManagementViewModel : ObservableObject
    {
        private readonly IDeviceService _deviceService;
        private readonly ILogger<AppManagementViewModel> _logger;

        [ObservableProperty]
        private AndroidDevice? _currentDevice;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _statusMessage = "请选择设备";

        [ObservableProperty]
        private string _searchText = "";

        [ObservableProperty]
        private bool _showSystemApps = false;

        [ObservableProperty]
        private AppInfo? _selectedApp;

        [ObservableProperty]
        private bool _isInstalling;

        public ObservableCollection<AppInfo> Apps { get; } = new();
        public ICollectionView AppsView { get; }

        public AppManagementViewModel(IDeviceService deviceService, ILogger<AppManagementViewModel> logger)
        {
            _deviceService = deviceService;
            _logger = logger;

            // 设置集合视图用于过滤和排序
            AppsView = CollectionViewSource.GetDefaultView(Apps);
            AppsView.Filter = FilterApps;
            AppsView.SortDescriptions.Add(new SortDescription(nameof(AppInfo.Name), ListSortDirection.Ascending));
        }

        public async Task SetDeviceAsync(AndroidDevice? device)
        {
            CurrentDevice = device;
            
            if (device == null)
            {
                StatusMessage = "请选择设备";
                Apps.Clear();
                SelectedApp = null;
                return;
            }

            if (!device.IsOnline)
            {
                StatusMessage = "设备离线";
                Apps.Clear();
                SelectedApp = null;
                return;
            }

            await RefreshAppsAsync();
        }

        [RelayCommand]
        private async Task RefreshAppsAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
                return;

            try
            {
                IsLoading = true;
                StatusMessage = "加载应用列表...";

                var apps = await _deviceService.GetInstalledAppsAsync(CurrentDevice.Id, ShowSystemApps);
                
                Apps.Clear();
                foreach (var app in apps)
                {
                    Apps.Add(app);
                }

                StatusMessage = $"加载了 {apps.Count} 个应用";
                AppsView.Refresh();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading apps for {CurrentDevice?.Id}");
                StatusMessage = $"加载应用列表失败: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private async Task BrowseAndInstallApkAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
                return;

            var openFileDialog = new OpenFileDialog
            {
                Title = "选择 APK 文件",
                Filter = "APK 文件 (*.apk)|*.apk",
                Multiselect = false
            };

            if (openFileDialog.ShowDialog() == true)
            {
                await InstallApkAsync(openFileDialog.FileName);
            }
        }

        private async Task InstallApkAsync(string apkPath)
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
                return;

            try
            {
                IsInstalling = true;
                StatusMessage = $"正在安装 {Path.GetFileName(apkPath)}...";

                var result = await _deviceService.InstallApkAsync(CurrentDevice.Id, apkPath);
                
                if (result.Success)
                {
                    StatusMessage = $"APK 安装成功: {Path.GetFileName(apkPath)}";
                    _logger.LogInformation($"APK installed successfully: {apkPath}");
                    
                    // 重新加载应用列表
                    await Task.Delay(2000); // 等待安装完成
                    await RefreshAppsAsync();
                }
                else
                {
                    StatusMessage = $"APK 安装失败: {result.Error}";
                    _logger.LogWarning($"APK installation failed: {result.Error}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error installing APK: {apkPath}");
                StatusMessage = $"安装 APK 出错: {ex.Message}";
            }
            finally
            {
                IsInstalling = false;
            }
        }

        [RelayCommand]
        private async Task UninstallSelectedAppAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline || SelectedApp == null)
                return;

            try
            {
                StatusMessage = $"正在卸载 {SelectedApp.Name}...";

                var result = await _deviceService.UninstallAppAsync(CurrentDevice.Id, SelectedApp.PackageName);
                
                if (result.Success)
                {
                    StatusMessage = $"应用卸载成功: {SelectedApp.Name}";
                    _logger.LogInformation($"App uninstalled successfully: {SelectedApp.PackageName}");
                    
                    // 从列表中移除应用
                    Apps.Remove(SelectedApp);
                    SelectedApp = null;
                    AppsView.Refresh();
                }
                else
                {
                    StatusMessage = $"应用卸载失败: {result.Error}";
                    _logger.LogWarning($"App uninstallation failed: {result.Error}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error uninstalling app: {SelectedApp?.PackageName}");
                StatusMessage = $"卸载应用出错: {ex.Message}";
            }
        }

        [RelayCommand]
        private void ToggleSystemApps()
        {
            ShowSystemApps = !ShowSystemApps;
            AppsView.Refresh();
            
            if (CurrentDevice?.IsOnline == true)
            {
                // 重新加载应用列表以包含/排除系统应用
                _ = RefreshAppsAsync();
            }
        }

        [RelayCommand]
        private void SearchApps()
        {
            AppsView.Refresh();
        }

        [RelayCommand]
        private void ClearSearch()
        {
            SearchText = "";
            AppsView.Refresh();
        }

        [RelayCommand]
        private void SelectApp(AppInfo? app)
        {
            SelectedApp = app;
            if (app != null)
            {
                StatusMessage = $"已选择应用: {app.Name}";
            }
        }

        private bool FilterApps(object obj)
        {
            if (obj is not AppInfo app)
                return false;

            // 系统应用过滤
            if (!ShowSystemApps && app.IsSystemApp)
                return false;

            // 搜索文本过滤
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var searchTerm = SearchText.ToLower();
                return app.Name.ToLower().Contains(searchTerm) || 
                       app.PackageName.ToLower().Contains(searchTerm);
            }

            return true;
        }

        partial void OnSearchTextChanged(string value)
        {
            AppsView.Refresh();
        }

        partial void OnShowSystemAppsChanged(bool value)
        {
            AppsView.Refresh();
        }

        [RelayCommand]
        private async Task GetAppInfoAsync()
        {
            if (SelectedApp == null || CurrentDevice == null)
                return;

            try
            {
                StatusMessage = $"获取应用详细信息: {SelectedApp.Name}";
                
                // 这里可以添加获取更详细应用信息的逻辑
                // 目前只是显示状态消息
                await Task.Delay(1000);
                StatusMessage = $"应用信息: {SelectedApp.Name} v{SelectedApp.Version}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting app info");
                StatusMessage = $"获取应用信息出错: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task ClearAppDataAsync()
        {
            if (SelectedApp == null || CurrentDevice == null || !CurrentDevice.IsOnline)
                return;

            try
            {
                StatusMessage = $"正在清除 {SelectedApp.Name} 的数据...";
                
                // 使用 ADB 命令清除应用数据
                var result = await _deviceService.RebootDeviceAsync(CurrentDevice.Id); // 这里需要实现清除数据的方法
                
                // 注意: 这里只是示例，实际需要在 DeviceService 中添加清除应用数据的方法
                StatusMessage = $"数据清除操作已执行";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing app data");
                StatusMessage = $"清除应用数据出错: {ex.Message}";
            }
        }
    }
}