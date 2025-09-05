using System;
using System.Collections.Generic;

namespace ADBController.Models
{
    /// <summary>
    /// Android 设备信息
    /// </summary>
    public class AndroidDevice
    {
        public string Id { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public string AndroidVersion { get; set; } = string.Empty;
        public string ApiLevel { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool IsOnline => Status == "device";
        
        public override string ToString()
        {
            return $"{Brand} {Model} ({Id})";
        }
    }

    /// <summary>
    /// 设备存储信息
    /// </summary>
    public class StorageInfo
    {
        public string Filesystem { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string Used { get; set; } = string.Empty;
        public string Available { get; set; } = string.Empty;
        public string UsagePercentage { get; set; } = string.Empty;
        public string MountPoint { get; set; } = string.Empty;
    }

    /// <summary>
    /// 应用程序信息
    /// </summary>
    public class AppInfo
    {
        public string PackageName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string VersionCode { get; set; } = string.Empty;
        public bool IsSystemApp { get; set; }
        public bool IsEnabled { get; set; } = true;
        public long InstallTime { get; set; }
        public long UpdateTime { get; set; }
    }

    /// <summary>
    /// 文件传输操作记录
    /// </summary>
    public class FileTransferRecord
    {
        public DateTime Timestamp { get; set; }
        public string Operation { get; set; } = string.Empty; // Push, Pull
        public string LocalPath { get; set; } = string.Empty;
        public string RemotePath { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
    }

    /// <summary>
    /// Shell 命令记录
    /// </summary>
    public class ShellCommandRecord
    {
        public DateTime Timestamp { get; set; }
        public string Command { get; set; } = string.Empty;
        public string Output { get; set; } = string.Empty;
        public bool Success { get; set; }
        public int ExitCode { get; set; }
    }

    /// <summary>
    /// ADB 命令执行结果
    /// </summary>
    public class AdbResult
    {
        public bool Success { get; set; }
        public string Output { get; set; } = string.Empty;
        public string Error { get; set; } = string.Empty;
        public int ExitCode { get; set; }
    }
}