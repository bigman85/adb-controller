# ADB Controller

一个基于 WPF 和 .NET 9.0 的 Android 设备控制程序，通过 ADB 命令实现对 Android 终端设备的全面控制和管理。

## 功能特性

### 🔍 设备管理
- **设备检测**: 自动发现连接的 Android 设备
- **设备信息**: 显示设备型号、Android 版本、API 级别等详细信息
- **存储信息**: 查看内部和外部存储空间使用情况
- **连接状态**: 实时监控设备连接状态

### 📦 应用管理
- **应用列表**: 查看已安装的应用程序
- **应用安装**: 通过 APK 文件安装新应用
- **应用卸载**: 卸载不需要的应用程序
- **系统应用过滤**: 区分系统应用和用户应用
- **搜索功能**: 快速查找特定应用

### 📁 文件传输
- **文件推送**: 将文件从电脑推送到设备
- **文件拉取**: 将文件从设备拉取到电脑
- **传输历史**: 记录所有文件传输操作
- **进度显示**: 实时显示传输状态

### 🖥️ Shell 命令
- **命令执行**: 执行自定义 ADB Shell 命令
- **常用命令**: 提供常用命令快捷按钮
- **命令历史**: 保存和重用历史命令
- **输出显示**: 实时显示命令执行结果

### 📸 屏幕截图
- **一键截图**: 快速截取设备屏幕
- **自动保存**: 截图自动保存到图片文件夹

## 系统要求

### 运行环境
- **操作系统**: Windows 10 或更高版本
- **运行时**: .NET 9.0 或更高版本
- **ADB 工具**: Android SDK Platform Tools

### 开发环境
- **Visual Studio 2022** 或更高版本
- **.NET 9.0 SDK**
- **WPF 开发工作负载**

## 安装说明

### 1. 安装 ADB 工具
首先需要安装 Android SDK Platform Tools：

#### 方法一：通过 Android Studio 安装
1. 下载并安装 [Android Studio](https://developer.android.com/studio)
2. 打开 Android Studio，进入 SDK Manager
3. 安装 "Android SDK Platform-Tools"
4. 将 ADB 路径添加到系统环境变量

#### 方法二：独立安装
1. 下载 [Platform Tools](https://developer.android.com/studio/releases/platform-tools)
2. 解压到本地目录，例如 `C:\Android\platform-tools`
3. 将路径添加到系统环境变量

### 2. 启用设备调试
在 Android 设备上：
1. 进入 **设置** → **关于手机**
2. 连续点击 **版本号** 7 次，开启开发者模式
3. 返回设置，进入 **开发者选项**
4. 开启 **USB 调试**

### 3. 连接设备
使用 USB 数据线连接设备，确保设备已授权调试。

### 4. 运行程序
```bash
# 编译项目
dotnet build

# 运行程序
dotnet run
```

## 使用说明

### 启动程序
1. 运行 `ADBController.exe`
2. 程序会自动检测 ADB 安装状态
3. 如果 ADB 未找到，请检查安装路径

### 设备连接
1. 使用 USB 线连接 Android 设备
2. 在设备上授权 USB 调试
3. 点击 "🔄 Refresh" 按钮刷新设备列表
4. 选择要控制的设备

### 功能使用

#### 📱 设备信息
- 查看设备基本信息
- 查看存储空间使用情况
- 点击 "📸 Take Screenshot" 截取屏幕

#### 📦 应用管理
- 点击 "🔄 Refresh" 加载已安装应用
- 使用搜索框查找特定应用
- 勾选/取消"Show System Apps"显示系统应用
- 选择应用后点击 "🗑️ Uninstall" 卸载
- 点击 "📁 Browse APK" 安装新应用

#### 📁 文件传输
- **推送文件到设备**:
  1. 点击 "📁 Browse..." 选择本地文件
  2. 输入或选择远程路径
  3. 点击 "⬆️ Push to Device"

- **从设备拉取文件**:
  1. 输入远程文件路径
  2. 点击 "⬇️ Pull from Device"
  3. 文件将保存到 "Documents\ADBController\Downloads"

#### 🖥️ Shell 命令
- 在命令输入框中输入 shell 命令
- 点击 "Quick Commands" 中的快捷按钮
- 点击 "▶️ Execute" 执行命令
- 查看命令输出结果
- 双击历史命令可重新执行

## 常用 ADB 命令

### 设备信息
```bash
# 获取设备属性
adb shell getprop

# 获取电池信息
adb shell dumpsys battery

# 获取 CPU 信息
adb shell cat /proc/cpuinfo
```

### 应用管理
```bash
# 列出所有包
adb shell pm list packages

# 列出第三方应用
adb shell pm list packages -3

# 获取应用信息
adb shell dumpsys package [package_name]
```

### 文件操作
```bash
# 推送文件
adb push local_file.txt /sdcard/

# 拉取文件
adb pull /sdcard/file.txt local_file.txt

# 截图
adb shell screencap -p /sdcard/screenshot.png
```

### 系统信息
```bash
# 查看存储
adb shell df -h

# 查看内存
adb shell cat /proc/meminfo

# 查看进程
adb shell ps
```

## 故障排除

### ADB 未找到
- 确保已安装 Android SDK Platform Tools
- 检查 ADB 是否在系统 PATH 中
- 尝试手动指定 ADB 路径

### 设备未显示
- 检查 USB 连接是否正常
- 确保设备已启用 USB 调试
- 在设备上授权 USB 调试
- 尝试重新插拔 USB 线

### 命令执行失败
- 检查设备是否已连接并授权
- 确保命令格式正确
- 查看错误信息以获取详细信息

### 文件传输失败
- 检查文件路径是否正确
- 确保有足够的存储空间
- 检查文件权限

## 项目结构

```
ADBController/
├── Services/                 # 服务层
│   ├── IADBService.cs       # ADB 服务接口
│   ├── ADBService.cs        # ADB 服务实现
│   ├── IDeviceService.cs    # 设备服务接口
│   ├── DeviceService.cs     # 设备服务实现
│   └── IFileService.cs      # 文件服务
├── ViewModels/              # 视图模型
│   ├── MainViewModel.cs     # 主窗口视图模型
│   ├── DeviceViewModel.cs   # 设备信息视图模型
│   ├── AppManagementViewModel.cs  # 应用管理视图模型
│   ├── FileTransferViewModel.cs   # 文件传输视图模型
│   └── ShellCommandViewModel.cs   # Shell 命令视图模型
├── Views/                   # 视图
│   ├── DeviceInfoPage.xaml  # 设备信息页面
│   ├── AppManagementPage.xaml  # 应用管理页面
│   ├── FileTransferPage.xaml   # 文件传输页面
│   └── ShellCommandsPage.xaml  # Shell 命令页面
├── Converters/              # 值转换器
│   └── Converters.cs        # 各种数据转换器
├── Styles/                  # 样式资源
│   └── Generic.xaml         # 通用样式
├── App.xaml                 # 应用程序资源
├── App.xaml.cs              # 应用程序代码
├── MainWindow.xaml          # 主窗口
├── MainWindow.xaml.cs       # 主窗口代码
├── ADBController.csproj     # 项目文件
└── README.md               # 本文档
```

## 技术栈

- **.NET 9.0** - 应用程序框架
- **WPF** - 用户界面框架
- **MVVM** - 架构模式
- **CommunityToolkit.Mvvm** - MVVM 工具包
- **Serilog** - 日志记录
- **Microsoft.Extensions.DependencyInjection** - 依赖注入

## 开发说明

### 添加新功能
1. 在 `Services` 层定义接口和实现
2. 在 `ViewModels` 层创建相应的视图模型
3. 在 `Views` 层创建用户界面
4. 更新依赖注入配置

### 修改界面
1. 编辑对应的 `.xaml` 文件
2. 使用 MVVM 模式，避免在代码中直接操作界面
3. 使用数据绑定和命令

### 添加新命令
1. 在 `DeviceService` 中添加新方法
2. 在对应的 ViewModel 中添加命令
3. 在界面中添加按钮或其他控件

## 安全说明

- 程序仅执行用户明确授权的 ADB 命令
- 不会收集或发送任何用户数据
- 所有操作都在本地执行
- 日志文件保存在本地，不会上传到外部服务器

## 许可证

本项目采用 MIT 许可证，详见 LICENSE 文件。

## 贡献

欢迎提交 Issue 和 Pull Request 来改进这个项目。

## 支持

如遇到问题，请：
1. 查看故障排除部分
2. 检查日志文件 (`logs/adb-controller-*.log`)
3. 提交 Issue 描述问题

---

**注意**: 使用本程序需要一定的 Android 和 ADB 知识。请谨慎操作，避免对设备造成不必要的影响。