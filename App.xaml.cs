using System;
using System.IO;
using System.Windows;
using ADBController.Services;
using ADBController.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace ADBController
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private IHost? _host;

        public App()
        {
            // 添加全局异常处理
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                // 配置日志
                ConfigureLogging();
                Log.Information("Application starting...");

                // 配置服务
                _host = CreateHostBuilder().Build();
                Log.Information("Host built successfully");

                // 启动主窗口
                var mainWindow = _host.Services.GetRequiredService<MainWindow>();
                Log.Information("MainWindow created successfully");
                
                mainWindow.Show();
                Log.Information("MainWindow shown successfully");
            }
            catch (Exception ex)
            {
                // 记录异常
                Log.Fatal(ex, "Application failed to start");
                
                // 显示错误消息
                MessageBox.Show($"应用程序启动失败:\n{ex.Message}\n\n详细信息请查看日志文件。", 
                               "启动错误", 
                               MessageBoxButton.OK, 
                               MessageBoxImage.Error);
                
                // 退出应用程序
                Shutdown(1);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Log.Information("Application exiting...");
            _host?.Dispose();
            Log.CloseAndFlush();
            base.OnExit(e);
        }

        private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            Log.Error(e.Exception, "Unhandled dispatcher exception");
            MessageBox.Show($"应用程序遇到未处理的异常:\n{e.Exception.Message}", 
                           "错误", 
                           MessageBoxButton.OK, 
                           MessageBoxImage.Error);
            e.Handled = true;
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                Log.Fatal(ex, "Unhandled application exception");
                MessageBox.Show($"应用程序遇到严重错误:\n{ex.Message}", 
                               "严重错误", 
                               MessageBoxButton.OK, 
                               MessageBoxImage.Error);
            }
        }

        private void ConfigureLogging()
        {
            var logDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "ADBController",
                "Logs"
            );
            Directory.CreateDirectory(logDirectory);

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File(
                    Path.Combine(logDirectory, "adb-controller-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
                )
                .CreateLogger();
        }

        private IHostBuilder CreateHostBuilder()
        {
            return Host.CreateDefaultBuilder()
                .ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                    logging.AddSerilog();
                })
                .ConfigureServices((context, services) =>
                {
                    // 注册服务
                    services.AddSingleton<IADBService, ADBService>();
                    services.AddSingleton<IDeviceService, DeviceService>();
                    services.AddSingleton<IFileService, FileService>();

                    // 注册视图模型
                    services.AddSingleton<MainViewModel>();
                    services.AddSingleton<DeviceViewModel>();
                    services.AddSingleton<AppManagementViewModel>();
                    services.AddSingleton<FileTransferViewModel>();
                    services.AddSingleton<ShellCommandViewModel>();

                    // 注册窗口
                    services.AddSingleton<MainWindow>();
                });
        }
    }
}