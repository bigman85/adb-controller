using System;
using System.Windows;
using ADBController.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace ADBController
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _mainViewModel;
        private readonly DeviceViewModel _deviceViewModel;
        private readonly AppManagementViewModel _appManagementViewModel;
        private readonly FileTransferViewModel _fileTransferViewModel;
        private readonly ShellCommandViewModel _shellCommandViewModel;

        public MainWindow(
            MainViewModel mainViewModel,
            DeviceViewModel deviceViewModel,
            AppManagementViewModel appManagementViewModel,
            FileTransferViewModel fileTransferViewModel,
            ShellCommandViewModel shellCommandViewModel)
        {
            InitializeComponent();

            _mainViewModel = mainViewModel;
            _deviceViewModel = deviceViewModel;
            _appManagementViewModel = appManagementViewModel;
            _fileTransferViewModel = fileTransferViewModel;
            _shellCommandViewModel = shellCommandViewModel;

            // 设置数据上下文
            DataContext = _mainViewModel;
            DeviceInfoPage.DataContext = _deviceViewModel;
            AppManagementPage.DataContext = _appManagementViewModel;
            FileTransferPage.DataContext = _fileTransferViewModel;
            ShellCommandsPage.DataContext = _shellCommandViewModel;

            // 订阅设备选择变化事件
            _mainViewModel.DeviceSelectionChanged += OnDeviceSelectionChanged;

            // 初始化
            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await _mainViewModel.InitializeAsync();
        }

        private async void OnDeviceSelectionChanged(Models.AndroidDevice? device)
        {
            // 通知各个页面设备变化
            await _deviceViewModel.SetDeviceAsync(device);
            await _appManagementViewModel.SetDeviceAsync(device);
            await _fileTransferViewModel.SetDeviceAsync(device);
            await _shellCommandViewModel.SetDeviceAsync(device);
        }

        protected override void OnClosed(EventArgs e)
        {
            _mainViewModel.DeviceSelectionChanged -= OnDeviceSelectionChanged;
            _mainViewModel.Dispose();
            base.OnClosed(e);
        }
    }
}