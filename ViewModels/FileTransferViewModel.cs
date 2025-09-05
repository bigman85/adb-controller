using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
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
    /// 文件传输视图模型
    /// </summary>
    public partial class FileTransferViewModel : ObservableObject
    {
        private readonly IFileService _fileService;
        private readonly ILogger<FileTransferViewModel> _logger;

        [ObservableProperty]
        private AndroidDevice? _currentDevice;

        [ObservableProperty]
        private bool _isTransferring;

        [ObservableProperty]
        private string _statusMessage = "请选择设备";

        [ObservableProperty]
        private string _localFilePath = "";

        [ObservableProperty]
        private string _remoteFilePath = "/sdcard/";

        [ObservableProperty]
        private string _remotePullPath = "/sdcard/";

        [ObservableProperty]
        private int _transferProgress;

        [ObservableProperty]
        private string _transferProgressText = "";

        public ObservableCollection<FileTransferRecord> TransferHistory { get; } = new();
        public ObservableCollection<string> CommonRemotePaths { get; } = new()
        {
            "/sdcard/",
            "/sdcard/Download/",
            "/sdcard/Pictures/",
            "/sdcard/Documents/",
            "/sdcard/Music/",
            "/sdcard/Movies/",
            "/data/local/tmp/",
            "/system/",
            "/vendor/"
        };

        public FileTransferViewModel(IFileService fileService, ILogger<FileTransferViewModel> logger)
        {
            _fileService = fileService;
            _logger = logger;
            
            LoadTransferHistory();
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
        private void BrowseLocalFile()
        {
            var openFileDialog = new OpenFileDialog
            {
                Title = "选择要推送的文件",
                Filter = "所有文件 (*.*)|*.*",
                Multiselect = false
            };

            if (openFileDialog.ShowDialog() == true)
            {
                LocalFilePath = openFileDialog.FileName;
                
                // 自动设置远程路径
                if (string.IsNullOrEmpty(RemoteFilePath) || RemoteFilePath == "/sdcard/")
                {
                    var fileName = Path.GetFileName(LocalFilePath);
                    RemoteFilePath = $"/sdcard/{fileName}";
                }
            }
        }

        [RelayCommand]
        private async Task PushFileAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
            {
                StatusMessage = "设备未连接";
                return;
            }

            if (string.IsNullOrWhiteSpace(LocalFilePath) || string.IsNullOrWhiteSpace(RemoteFilePath))
            {
                StatusMessage = "请指定本地文件路径和远程路径";
                return;
            }

            if (!File.Exists(LocalFilePath))
            {
                StatusMessage = "本地文件不存在";
                return;
            }

            try
            {
                IsTransferring = true;
                TransferProgress = 0;
                TransferProgressText = "准备推送文件...";
                StatusMessage = "正在推送文件...";

                var progress = new Progress<int>(percent =>
                {
                    TransferProgress = percent;
                    TransferProgressText = $"推送进度: {percent}%";
                });

                var result = await _fileService.PushFileAsync(CurrentDevice.Id, LocalFilePath, RemoteFilePath, progress);
                
                if (result.Success)
                {
                    StatusMessage = $"文件推送成功: {Path.GetFileName(LocalFilePath)}";
                    TransferProgressText = "推送完成";
                    LoadTransferHistory();
                }
                else
                {
                    StatusMessage = $"文件推送失败: {result.Error}";
                    TransferProgressText = "推送失败";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pushing file");
                StatusMessage = $"推送文件出错: {ex.Message}";
                TransferProgressText = "推送出错";
            }
            finally
            {
                IsTransferring = false;
                TransferProgress = 0;
            }
        }

        [RelayCommand]
        private async Task PullFileAsync()
        {
            if (CurrentDevice == null || !CurrentDevice.IsOnline)
            {
                StatusMessage = "设备未连接";
                return;
            }

            if (string.IsNullOrWhiteSpace(RemotePullPath))
            {
                StatusMessage = "请指定远程文件路径";
                return;
            }

            try
            {
                IsTransferring = true;
                TransferProgress = 0;
                TransferProgressText = "准备拉取文件...";
                StatusMessage = "正在拉取文件...";

                // 检查远程文件是否存在
                var fileExists = await _fileService.FileExistsAsync(CurrentDevice.Id, RemotePullPath);
                if (!fileExists)
                {
                    StatusMessage = "远程文件不存在";
                    TransferProgressText = "文件不存在";
                    return;
                }

                // 生成本地保存路径
                var fileName = Path.GetFileName(RemotePullPath);
                if (string.IsNullOrEmpty(fileName))
                {
                    fileName = "pulled_file";
                }

                var downloadPath = _fileService.GetDefaultDownloadPath();
                var localPath = Path.Combine(downloadPath, fileName);

                // 如果文件已存在，添加时间戳
                if (File.Exists(localPath))
                {
                    var nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                    var extension = Path.GetExtension(fileName);
                    var timestamp = DateTime.Now.ToString("_yyyy-MM-dd_HH-mm-ss");
                    fileName = $"{nameWithoutExt}{timestamp}{extension}";
                    localPath = Path.Combine(downloadPath, fileName);
                }

                var progress = new Progress<int>(percent =>
                {
                    TransferProgress = percent;
                    TransferProgressText = $"拉取进度: {percent}%";
                });

                var result = await _fileService.PullFileAsync(CurrentDevice.Id, RemotePullPath, localPath, progress);
                
                if (result.Success)
                {
                    StatusMessage = $"文件拉取成功，已保存到: {localPath}";
                    TransferProgressText = "拉取完成";
                    LoadTransferHistory();
                    
                    // 询问是否打开文件夹
                    await OpenFileLocationAsync(localPath);
                }
                else
                {
                    StatusMessage = $"文件拉取失败: {result.Error}";
                    TransferProgressText = "拉取失败";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pulling file");
                StatusMessage = $"拉取文件出错: {ex.Message}";
                TransferProgressText = "拉取出错";
            }
            finally
            {
                IsTransferring = false;
                TransferProgress = 0;
            }
        }

        private async Task OpenFileLocationAsync(string filePath)
        {
            try
            {
                await Task.Run(() =>
                {
                    var argument = $"/select, \"{filePath}\"";
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = argument,
                        UseShellExecute = true
                    };
                    System.Diagnostics.Process.Start(psi);
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error opening file location");
            }
        }

        [RelayCommand]
        private void SelectRemotePath(string path)
        {
            RemoteFilePath = path;
        }

        [RelayCommand]
        private void SelectRemotePullPath(string path)
        {
            RemotePullPath = path;
        }

        [RelayCommand]
        private void ClearLocalPath()
        {
            LocalFilePath = "";
        }

        [RelayCommand]
        private void ClearRemotePath()
        {
            RemoteFilePath = "/sdcard/";
        }

        [RelayCommand]
        private void ClearRemotePullPath()
        {
            RemotePullPath = "/sdcard/";
        }

        [RelayCommand]
        private void LoadTransferHistory()
        {
            try
            {
                var history = _fileService.GetTransferHistory();
                
                TransferHistory.Clear();
                foreach (var record in history.Take(50)) // 只显示最近50条记录
                {
                    TransferHistory.Add(record);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading transfer history");
            }
        }

        [RelayCommand]
        private void ClearTransferHistory()
        {
            try
            {
                _fileService.ClearTransferHistory();
                TransferHistory.Clear();
                StatusMessage = "传输历史已清除";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing transfer history");
                StatusMessage = $"清除历史记录失败: {ex.Message}";
            }
        }

        [RelayCommand]
        private void RetryTransfer(FileTransferRecord record)
        {
            if (record.Operation == "Push")
            {
                LocalFilePath = record.LocalPath;
                RemoteFilePath = record.RemotePath;
            }
            else if (record.Operation == "Pull")
            {
                RemotePullPath = record.RemotePath;
            }
        }

        [RelayCommand]
        private async Task OpenDownloadFolderAsync()
        {
            try
            {
                var downloadPath = _fileService.GetDefaultDownloadPath();
                await Task.Run(() =>
                {
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = downloadPath,
                        UseShellExecute = true
                    };
                    System.Diagnostics.Process.Start(psi);
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error opening download folder");
                StatusMessage = $"打开下载文件夹失败: {ex.Message}";
            }
        }
    }
}