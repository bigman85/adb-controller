using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ADBController.Models;
using Microsoft.Extensions.Logging;

namespace ADBController.Services
{
    /// <summary>
    /// 文件服务实现
    /// </summary>
    public class FileService : IFileService
    {
        private readonly IADBService _adbService;
        private readonly ILogger<FileService> _logger;
        private readonly ConcurrentBag<FileTransferRecord> _transferHistory;
        private readonly string _downloadPath;

        public FileService(IADBService adbService, ILogger<FileService> logger)
        {
            _adbService = adbService;
            _logger = logger;
            _transferHistory = new ConcurrentBag<FileTransferRecord>();
            
            // 设置默认下载路径
            _downloadPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "ADBController",
                "Downloads"
            );
            
            // 确保目录存在
            Directory.CreateDirectory(_downloadPath);
        }

        public async Task<AdbResult> PushFileAsync(string deviceId, string localPath, string remotePath, IProgress<int>? progress = null)
        {
            var record = new FileTransferRecord
            {
                Timestamp = DateTime.Now,
                Operation = "Push",
                LocalPath = localPath,
                RemotePath = remotePath
            };

            try
            {
                if (!File.Exists(localPath))
                {
                    record.Success = false;
                    record.ErrorMessage = "本地文件不存在";
                    _transferHistory.Add(record);
                    
                    return new AdbResult
                    {
                        Success = false,
                        Error = "本地文件不存在"
                    };
                }

                var fileInfo = new FileInfo(localPath);
                record.FileSize = fileInfo.Length;

                _logger.LogInformation($"Pushing file: {localPath} -> {remotePath} on device: {deviceId}");
                
                // 执行推送命令
                var result = await _adbService.ExecuteCommandAsync($"-s {deviceId} push \"{localPath}\" \"{remotePath}\"", 120000);
                
                record.Success = result.Success;
                if (!result.Success)
                {
                    record.ErrorMessage = result.Error;
                }

                _transferHistory.Add(record);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error pushing file {localPath} to {deviceId}");
                
                record.Success = false;
                record.ErrorMessage = ex.Message;
                _transferHistory.Add(record);
                
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        public async Task<AdbResult> PullFileAsync(string deviceId, string remotePath, string localPath, IProgress<int>? progress = null)
        {
            var record = new FileTransferRecord
            {
                Timestamp = DateTime.Now,
                Operation = "Pull",
                LocalPath = localPath,
                RemotePath = remotePath
            };

            try
            {
                // 确保本地目录存在
                var localDir = Path.GetDirectoryName(localPath);
                if (!string.IsNullOrEmpty(localDir))
                {
                    Directory.CreateDirectory(localDir);
                }

                // 获取远程文件大小
                record.FileSize = await GetFileSizeAsync(deviceId, remotePath);

                _logger.LogInformation($"Pulling file: {remotePath} -> {localPath} from device: {deviceId}");
                
                // 执行拉取命令
                var result = await _adbService.ExecuteCommandAsync($"-s {deviceId} pull \"{remotePath}\" \"{localPath}\"", 120000);
                
                record.Success = result.Success;
                if (!result.Success)
                {
                    record.ErrorMessage = result.Error;
                }

                _transferHistory.Add(record);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error pulling file {remotePath} from {deviceId}");
                
                record.Success = false;
                record.ErrorMessage = ex.Message;
                _transferHistory.Add(record);
                
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        public async Task<List<string>> ListDirectoryAsync(string deviceId, string remotePath)
        {
            var files = new List<string>();

            try
            {
                var result = await _adbService.ExecuteShellCommandAsync(deviceId, $"ls -la \"{remotePath}\"");
                if (result.Success)
                {
                    var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                    
                    foreach (var line in lines.Skip(1)) // 跳过总计行
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        
                        var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 9)
                        {
                            var fileName = string.Join(" ", parts.Skip(8));
                            if (fileName != "." && fileName != "..")
                            {
                                files.Add(fileName);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error listing directory {remotePath} on {deviceId}");
            }

            return files;
        }

        public async Task<AdbResult> CreateDirectoryAsync(string deviceId, string remotePath)
        {
            try
            {
                _logger.LogInformation($"Creating directory: {remotePath} on device: {deviceId}");
                return await _adbService.ExecuteShellCommandAsync(deviceId, $"mkdir -p \"{remotePath}\"");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating directory {remotePath} on {deviceId}");
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        public async Task<AdbResult> DeleteFileAsync(string deviceId, string remotePath)
        {
            try
            {
                _logger.LogInformation($"Deleting file/directory: {remotePath} on device: {deviceId}");
                return await _adbService.ExecuteShellCommandAsync(deviceId, $"rm -rf \"{remotePath}\"");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting {remotePath} on {deviceId}");
                return new AdbResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        public async Task<bool> FileExistsAsync(string deviceId, string remotePath)
        {
            try
            {
                var result = await _adbService.ExecuteShellCommandAsync(deviceId, $"test -e \"{remotePath}\" && echo \"exists\"");
                return result.Success && result.Output.Trim() == "exists";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking if file exists {remotePath} on {deviceId}");
                return false;
            }
        }

        public async Task<long> GetFileSizeAsync(string deviceId, string remotePath)
        {
            try
            {
                var result = await _adbService.ExecuteShellCommandAsync(deviceId, $"stat -c%s \"{remotePath}\"");
                if (result.Success && long.TryParse(result.Output.Trim(), out var size))
                {
                    return size;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting file size for {remotePath} on {deviceId}");
            }

            return 0;
        }

        public List<FileTransferRecord> GetTransferHistory()
        {
            return _transferHistory.OrderByDescending(r => r.Timestamp).ToList();
        }

        public void ClearTransferHistory()
        {
            while (_transferHistory.TryTake(out _)) { }
        }

        public string GetDefaultDownloadPath()
        {
            return _downloadPath;
        }
    }
}