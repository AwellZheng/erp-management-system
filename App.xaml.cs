using System.Windows;
using ErpWpf.Models;

namespace ErpWpf;

/// <summary>
/// WPF 应用程序入口
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// 应用程序启动时触发，先弹出登录窗口，登录成功后打开主窗口
    /// </summary>
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        // 打开登录窗口
        var loginWindow = new LoginWindow();
        // 如果登录成功且获取到用户信息，则打开主窗口
        if (loginWindow.ShowDialog() == true && loginWindow.LoggedInUser != null)
        {
            var mainWindow = new MainWindow(loginWindow.LoggedInUser);
            this.MainWindow = mainWindow;
            this.ShutdownMode = ShutdownMode.OnLastWindowClose;
            mainWindow.Show();
        }
        else
        {
            // 登录失败则退出应用程序
            Shutdown();
        }
    }
}

