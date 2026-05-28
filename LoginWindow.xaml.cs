using System.Windows;
using System.Windows.Input;
using ErpWpf.Models;
using ErpWpf.Services;

namespace ErpWpf;

/// <summary>
/// 登录窗口 - 验证用户凭据并登录系统
/// </summary>
public partial class LoginWindow : Window
{
    /// <summary>登录成功后的当前用户</summary>
    public User? LoggedInUser { get; private set; }

    public LoginWindow()
    {
        InitializeComponent();
        DatabaseService.Initialize(); // 初始化数据库（首次运行时自动建表）
        Loaded += (s, e) => txtUser.Focus(); // 窗口加载完成后自动聚焦到用户名输入框
    }

    /// <summary>标题栏拖拽移动窗口（无边框窗口支持）</summary>
    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    /// <summary>关闭窗口按钮</summary>
    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    /// <summary>用户名输入框回车键：跳转到密码输入框</summary>
    private void TxtUser_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) txtPwd.Focus();
    }

    /// <summary>密码输入框回车键：直接触发登录</summary>
    private void TxtPwd_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) BtnLogin_Click(sender, e);
    }

    /// <summary>登录按钮点击事件 - 验证用户名密码</summary>
    private void BtnLogin_Click(object sender, RoutedEventArgs e)
    {
        var user = DatabaseService.Login(txtUser.Text, txtPwd.Password);
        if (user != null)
        {
            LoggedInUser = user;
            DatabaseService.AddLog(user.Id, user.Username, "登录"); // 记录登录日志
            DialogResult = true; // 设置对话框结果为 true 表示登录成功
            Close();
        }
        else
        {
            txtError.Text = "用户名或密码错误!"; // 显示错误提示
        }
    }
}
