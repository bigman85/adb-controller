using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using ADBController.Models;
using ADBController.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace ADBController.ViewModels
{
    /// <summary>
    /// Shell命令视图模型
    /// </summary>
    public partial class ShellCommandViewModel : ObservableObject
    {
        private readonly IADBService _adbService;
        private readonly ILogger<ShellCommandViewModel> _logger;

        [ObservableProperty]
        private AndroidDevice? _currentDevice;

        [ObservableProperty]
        private bool _isExecuting;

        [ObservableProperty]
        private string _statusMessage = "请选择设备";

        [ObservableProperty]
        private string _commandInput = "";

        [ObservableProperty]
        private string _commandOutput = "";

        [ObservableProperty]
        private ShellCommandRecord? _selectedHistoryItem;

        public ObservableCollection<ShellCommandRecord> CommandHistory { get; } = new();
        public ObservableCollection<string> QuickCommands { get; } = new()
        {
            "ls -la /sdcard/",
            "ps",
            "df -h",
            "cat /proc/meminfo",
            "cat /proc/cpuinfo",
            "dumpsys battery",
            "getprop",
            "netstat",
            "top -n 1",
            "logcat -d",
            "pm list packages",
            "am start-activity",
            "input keyevent KEYCODE_HOME",
            "input keyevent KEYCODE_BACK",
            "input keyevent KEYCODE_MENU",
            "screencap -p /sdcard/screenshot.png",
            "settings list system",
            "settings list global",
            "wm size",
            "wm density"
        };

        public ShellCommandViewModel(IADBService adbService, ILogger<ShellCommandViewModel> logger)
        {
            _adbService = adbService;
            _logger = logger;
        }

        public async Task SetDeviceAsync(AndroidDevice? device)
        {
            CurrentDevice = device;
            
            if (device == null)
            {
                StatusMessage = "请选择设备";
                return;
            }

            if (!device.IsOnline)
            {
                StatusMessage = "设备离线";
                return;
            }

            StatusMessage = $"已连接到设备: {device}";
        }

        [RelayCommand]
        private async Task ExecuteCommandAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
            {
                StatusMessage = "设备未连接";
                return;
            }

            if (string.IsNullOrWhiteSpace(CommandInput))
            {
                StatusMessage = "请输入命令";
                return;
            }

            try
            {
                IsExecuting = true;
                StatusMessage = "正在执行命令...";
                CommandOutput = "执行中...\n";

                var command = CommandInput.Trim();
                var result = await _adbService.ExecuteShellCommandAsync(CurrentDevice.Id, command);
                
                var record = new ShellCommandRecord
                {
                    Timestamp = DateTime.Now,
                    Command = command,
                    Output = result.Output,
                    Success = result.Success,
                    ExitCode = result.ExitCode
                };

                CommandHistory.Insert(0, record);
                
                // 限制历史记录数量
                while (CommandHistory.Count > 100)
                {
                    CommandHistory.RemoveAt(CommandHistory.Count - 1);
                }

                if (result.Success)
                {
                    CommandOutput = result.Output;
                    StatusMessage = "命令执行完成";
                }
                else
                {
                    CommandOutput = $"命令执行失败\n错误信息: {result.Error}\n退出代码: {result.ExitCode}";
                    StatusMessage = "命令执行失败";
                }

                _logger.LogInformation($"Executed shell command: {command}, Success: {result.Success}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing shell command");
                CommandOutput = $"执行命令时出错: {ex.Message}";
                StatusMessage = $"执行命令出错: {ex.Message}";
            }
            finally
            {
                IsExecuting = false;
            }
        }

        [RelayCommand]
        private void ExecuteQuickCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
                return;

            CommandInput = command;
            _ = ExecuteCommandAsync();
        }

        [RelayCommand]
        private void ExecuteHistoryCommand(ShellCommandRecord record)
        {
            if (record == null)
                return;

            CommandInput = record.Command;
            _ = ExecuteCommandAsync();
        }

        [RelayCommand]
        private void CopyCommandToInput(ShellCommandRecord record)
        {
            if (record == null)
                return;

            CommandInput = record.Command;
        }

        [RelayCommand]
        private void ClearOutput()
        {
            CommandOutput = "";
            StatusMessage = "输出已清除";
        }

        [RelayCommand]
        private void ClearHistory()
        {
            CommandHistory.Clear();
            StatusMessage = "历史记录已清除";
        }

        [RelayCommand]
        private void ClearInput()
        {
            CommandInput = "";
        }

        [RelayCommand]
        private async Task CopyOutputToClipboardAsync()
        {
            try
            {
                if (!string.IsNullOrEmpty(CommandOutput))
                {
                    await Task.Run(() =>
                    {
                        System.Windows.Clipboard.SetText(CommandOutput);
                    });
                    StatusMessage = "输出已复制到剪贴板";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error copying to clipboard");
                StatusMessage = "复制失败";
            }
        }

        [RelayCommand]
        private async Task SaveOutputToFileAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(CommandOutput))
                {
                    StatusMessage = "没有输出可保存";
                    return;
                }

                var saveDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "ADBController",
                    "CommandOutputs"
                );
                Directory.CreateDirectory(saveDir);

                var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                var filename = $"command_output_{timestamp}.txt";
                var filePath = Path.Combine(saveDir, filename);

                await File.WriteAllTextAsync(filePath, CommandOutput);
                StatusMessage = $"输出已保存到: {filePath}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving output to file");
                StatusMessage = $"保存文件失败: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task GetDevicePropertiesAsync()
        {
            CommandInput = "getprop";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private async Task GetRunningProcessesAsync()
        {
            CommandInput = "ps";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private async Task GetStorageInfoAsync()
        {
            CommandInput = "df -h";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private async Task GetMemoryInfoAsync()
        {
            CommandInput = "cat /proc/meminfo";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private async Task GetCpuInfoAsync()
        {
            CommandInput = "cat /proc/cpuinfo";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private async Task GetBatteryInfoAsync()
        {
            CommandInput = "dumpsys battery";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private async Task GetInstalledPackagesAsync()
        {
            CommandInput = "pm list packages";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private async Task GetLogcatAsync()
        {
            CommandInput = "logcat -d";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private async Task SendKeyEventHomeAsync()
        {
            CommandInput = "input keyevent KEYCODE_HOME";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private async Task SendKeyEventBackAsync()
        {
            CommandInput = "input keyevent KEYCODE_BACK";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private async Task SendKeyEventMenuAsync()
        {
            CommandInput = "input keyevent KEYCODE_MENU";
            await ExecuteCommandAsync();
        }

        [RelayCommand]
        private void SelectHistoryItem(ShellCommandRecord? record)
        {
            SelectedHistoryItem = record;
        }

        [RelayCommand]
        private void DeleteHistoryItem(ShellCommandRecord record)
        {
            if (record != null)
            {
                CommandHistory.Remove(record);
                StatusMessage = "历史记录项已删除";
            }
        }
    }
}