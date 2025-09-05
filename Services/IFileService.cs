using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ADBController.Models;

namespace ADBController.Services
{
    /// <summary>
    /// 文件服务接口
    /// </summary>
    public interface IFileService
    {
        /// <summary>
        /// 推送文件到设备
        /// </summary>
        Task<AdbResult> PushFileAsync(string deviceId, string localPath, string remotePath, IProgress<int>? progress = null);

        /// <summary>
        /// 从设备拉取文件
        /// </summary>
        Task<AdbResult> PullFileAsync(string deviceId, string remotePath, string localPath, IProgress<int>? progress = null);

        /// <summary>
        /// 列出设备目录内容
        /// </summary>
        Task<List<string>> ListDirectoryAsync(string deviceId, string remotePath);

        /// <summary>
        /// 在设备上创建目录
        /// </summary>
        Task<AdbResult> CreateDirectoryAsync(string deviceId, string remotePath);

        /// <summary>
        /// 删除设备上的文件或目录
        /// </summary>
        Task<AdbResult> DeleteFileAsync(string deviceId, string remotePath);

        /// <summary>
        /// 检查设备上文件是否存在
        /// </summary>
        Task<bool> FileExistsAsync(string deviceId, string remotePath);

        /// <summary>
        /// 获取文件传输历史记录
        /// </summary>
        List<FileTransferRecord> GetTransferHistory();

        /// <summary>
        /// 清除传输历史记录
        /// </summary>
        void ClearTransferHistory();

        /// <summary>
        /// 获取默认下载目录
        /// </summary>
        string GetDefaultDownloadPath();

        /// <summary>
        /// 获取文件大小
        /// </summary>
        Task<long> GetFileSizeAsync(string deviceId, string remotePath);
    }
}