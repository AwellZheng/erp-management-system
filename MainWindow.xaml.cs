using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Microsoft.Win32;
using ErpWpf.Models;
using ErpWpf.Services;

namespace ErpWpf;

public partial class MainWindow : Window
{
    private User? _currentUser;
    private string _currentPage = "dashboard";
    private string _currentCategory = "";
    private MallServer _mallServer = new();

    // 子导航配置: 分类 -> (标签名, 页面tag)[]
    private static readonly Dictionary<string, (string Label, string Tag)[]> _subNavMap = new()
    {
        ["products_cat"] = new[] { ("商品管理", "products"), ("商品分类", "categories"), ("品牌管理", "brands") },
        ["purchase_cat"] = new[] { ("采购订单", "purchase"), ("采购退货", "purchase_return"), ("供应商管理", "suppliers") },
        ["sales_cat"] = new[] { ("销售报价", "quotation"), ("销售订单", "sales"), ("销售退货", "sales_return") },
        ["customers_cat"] = new[] { ("客户管理", "customers") },
        ["inventory_cat"] = new[] { ("库存查询", "inventory"), ("库存盘点", "inventory_check"), ("库存调拨", "transfer"), ("组装拆卸", "assembly"), ("变动日志", "inv_logs"), ("报损单", "loss"), ("报溢单", "gain") },
        ["finance_cat"] = new[] { ("应收应付", "finance"), ("收款管理", "receipts"), ("付款管理", "payments"), ("结算账户", "accounts"), ("账户流水", "account_flow"), ("其他收支", "other_transaction"), ("客户对账", "cust_reconciliation"), ("供应商对账", "supp_reconciliation") },
        ["analysis_cat"] = new[] { ("经营报表", "reports"), ("采购统计", "purchase_stats"), ("库存统计", "inventory_stats"), ("利润统计", "profit_stats") },
        ["settings_cat"] = new[] { ("用户管理", "users"), ("部门管理", "departments"), ("员工管理", "employees"), ("仓库管理", "warehouses"), ("操作日志", "sys_logs") },
    };

    // 页面 -> 所属分类
    private static readonly Dictionary<string, string> _pageCategoryMap;
    static MainWindow()
    {
        _pageCategoryMap = new Dictionary<string, string>();
        foreach (var (cat, items) in _subNavMap)
            foreach (var (_, tag) in items)
                _pageCategoryMap[tag] = cat;
    }

    // ==================== 初始化 ====================
    public MainWindow(User user)
    {
        InitializeComponent();
        _currentUser = user;
        LoadUserInfo();
        Navigate("dashboard");
    }

    /// <summary>加载当前登录用户信息到界面</summary>
    private void LoadUserInfo()
    {
        if (_currentUser == null) return;
        txtUserInfo.Text = _currentUser.RealName;
    }

    // ==================== 导航 ====================
    /// <summary>侧边栏导航点击事件：切换分类或直接跳转页面</summary>
    private void NavClick(object sender, RoutedEventArgs e)
    {
        var btn = sender as Button;
        if (btn?.Tag == null) return;
        var tag = btn.Tag.ToString()!;

        // 如果是分类标签，展开子导航并跳转到第一个子页面
        if (_subNavMap.ContainsKey(tag))
        {
            _currentCategory = tag;
            SetupSubNav(tag);
            Navigate(_subNavMap[tag][0].Tag);
        }
        else
        {
            Navigate(tag);
        }
    }

    /// <summary>根据分类设置子导航按钮列表</summary>
    private void SetupSubNav(string category)
    {
        SubNavPanel.Children.Clear();
        if (!_subNavMap.ContainsKey(category))
        {
            SubNavBorder.Visibility = Visibility.Collapsed;
            return;
        }
        SubNavBorder.Visibility = Visibility.Visible;
        foreach (var (label, tag) in _subNavMap[category])
        {
            var btn = new Button
            {
                Content = label,
                Tag = tag,
                Style = (Style)FindResource("SubNavStyle"),
                Margin = new Thickness(0, 0, 4, 0)
            };
            btn.Click += (s, _) =>
            {
                if (s is Button b && b.Tag != null)
                    Navigate(b.Tag.ToString()!);
            };
            SubNavPanel.Children.Add(btn);
        }
    }

    /// <summary>高亮当前选中的子导航按钮</summary>
    private void HighlightSubNav(string page)
    {
        foreach (var child in SubNavPanel.Children)
        {
            if (child is Button btn)
            {
                if (btn.Tag?.ToString() == page)
                {
                    btn.Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF));
                    btn.BorderBrush = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF));
                }
                else
                {
                    btn.Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66));
                    btn.BorderBrush = Brushes.Transparent;
                }
            }
        }
    }

    /// <summary>高亮侧边栏当前分类背景色</summary>
    private void HighlightSidebarNav(string category)
    {
        foreach (var child in NavPanel.Children)
        {
            if (child is Button btn)
            {
                if (btn.Tag?.ToString() == category)
                    btn.Background = new SolidColorBrush(Color.FromRgb(0xE6, 0xF7, 0xFF));
                else
                    btn.Background = Brushes.Transparent;
            }
        }
    }

    /// <summary>页面路由：根据页面标识符加载对应页面内容</summary>
    private void Navigate(string page)
    {
        _currentPage = page;

        // 确定所属分类并高亮侧边栏
        string activeCat = page;
        if (_pageCategoryMap.TryGetValue(page, out var cat))
        {
            activeCat = cat;
            if (_currentCategory != cat)
            {
                _currentCategory = cat;
                SetupSubNav(cat);
            }
            HighlightSubNav(page);
        }
        else
        {
            // 直接页面（dashboard, reports），隐藏子导航
            SubNavBorder.Visibility = Visibility.Collapsed;
            _currentCategory = page;
        }
        HighlightSidebarNav(activeCat);

        switch (page)
        {
            case "dashboard": ShowDashboard(); txtBreadcrumb.Text = "首页"; break;
            case "products": ShowProducts(); txtBreadcrumb.Text = "商品管理"; break;
            case "categories": ShowCategories(); txtBreadcrumb.Text = "商品分类"; break;
            case "suppliers": ShowSuppliers(); txtBreadcrumb.Text = "供应商管理"; break;
            case "customers": ShowCustomers(); txtBreadcrumb.Text = "客户管理"; break;
            case "warehouses": ShowWarehouses(); txtBreadcrumb.Text = "仓库管理"; break;
            case "purchase": ShowPurchaseOrders(); txtBreadcrumb.Text = "采购订单"; break;
            case "purchase_return": ShowPurchaseReturns(); txtBreadcrumb.Text = "采购退货"; break;
            case "sales": ShowSalesOrders(); txtBreadcrumb.Text = "销售订单"; break;
            case "sales_return": ShowSalesReturns(); txtBreadcrumb.Text = "销售退货"; break;
            case "brands": ShowBrands(); txtBreadcrumb.Text = "品牌管理"; break;
            case "inventory": ShowInventory(); txtBreadcrumb.Text = "库存查询"; break;
            case "inventory_check": ShowInventoryChecks(); txtBreadcrumb.Text = "库存盘点"; break;
            case "transfer": ShowTransfers(); txtBreadcrumb.Text = "库存调拨"; break;
            case "assembly": ShowAssemblies(); txtBreadcrumb.Text = "组装拆卸"; break;
            case "inv_logs": ShowInventoryLogs(); txtBreadcrumb.Text = "变动日志"; break;
            case "quotation": ShowQuotations(); txtBreadcrumb.Text = "销售报价单"; break;
            case "finance": ShowFinance(); txtBreadcrumb.Text = "应收应付"; break;
            case "receipts": ShowReceipts(); txtBreadcrumb.Text = "收款管理"; break;
            case "payments": ShowPayments(); txtBreadcrumb.Text = "付款管理"; break;
            case "accounts": ShowAccounts(); txtBreadcrumb.Text = "结算账户"; break;
            case "other_transaction": ShowOtherTransactions(); txtBreadcrumb.Text = "其他收支"; break;
            case "account_flow": ShowAccountFlows(); txtBreadcrumb.Text = "账户流水"; break;
            case "reconciliation": ShowReconciliation(); txtBreadcrumb.Text = "往来对账"; break;
            case "cust_reconciliation": ShowCustomerReconciliation(); txtBreadcrumb.Text = "客户对账"; break;
            case "supp_reconciliation": ShowSupplierReconciliation(); txtBreadcrumb.Text = "供应商对账"; break;
            case "loss": ShowLossOrders(); txtBreadcrumb.Text = "报损单"; break;
            case "gain": ShowGainOrders(); txtBreadcrumb.Text = "报溢单"; break;
            case "departments": ShowDepartments(); txtBreadcrumb.Text = "部门管理"; break;
            case "employees": ShowEmployees(); txtBreadcrumb.Text = "员工管理"; break;
            case "reports": ShowReports(); txtBreadcrumb.Text = "经营报表"; break;
            case "purchase_stats": ShowPurchaseStats(); txtBreadcrumb.Text = "采购统计"; break;
            case "inventory_stats": ShowInventoryStats(); txtBreadcrumb.Text = "库存统计"; break;
            case "profit_stats": ShowProfitStats(); txtBreadcrumb.Text = "利润统计"; break;
            case "users": ShowUsers(); txtBreadcrumb.Text = "用户管理"; break;
            case "sys_logs": ShowSysLogs(); txtBreadcrumb.Text = "操作日志"; break;
        }
    }

    /// <summary>刷新按钮：重新加载当前页面</summary>
    private void BtnRefresh_Click(object sender, RoutedEventArgs e) => Navigate(_currentPage);
    /// <summary>退出登录：记录日志并返回登录窗口</summary>
    private void BtnLogout_Click(object sender, RoutedEventArgs e)
    {
        if (_currentUser != null) DatabaseService.AddLog(_currentUser.Id, _currentUser.Username, "登出");
        _mallServer.Stop();
        var loginWindow = new LoginWindow();
        if (loginWindow.ShowDialog() == true && loginWindow.LoggedInUser != null)
        {
            _currentUser = loginWindow.LoggedInUser;
            LoadUserInfo();
            Navigate("dashboard");
        }
        else
        {
            Close();
        }
    }
    /// <summary>云店开关按钮：启动或停止 HTTP 商城服务</summary>
    private void BtnMall_Click(object sender, RoutedEventArgs e)
    {
        if (!_mallServer.IsRunning)
        {
            _mallServer.Start(8080);
            MessageBox.Show($"云店已启动！访问地址: http://localhost:8080/\n其他设备可通过局域网IP访问。", "云店", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            _mallServer.Stop();
            MessageBox.Show("云店已停止。", "云店", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    // ==================== 通用工具方法 ====================
    /// <summary>创建页面容器（可垂直滚动的 ScrollViewer）</summary>
    private ScrollViewer CreatePageContainer() => new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    /// <summary>创建页面标题区域（含标题图标和描述）</summary>
    private StackPanel CreatePageHeader(string title, string icon, string desc = "")
    {
        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
        header.Children.Add(new TextBlock { Text = $"{icon} {title}", FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
        if (!string.IsNullOrEmpty(desc))
            header.Children.Add(new TextBlock { Text = desc, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), Margin = new Thickness(0, 4, 0, 0) });
        return header;
    }

    /// <summary>创建通用数据表格（配置列头、绑定和列宽）</summary>
    private DataGrid CreateDataGrid(string[] headers, string[] bindings, double[]? widths = null)
    {
        var dg = new DataGrid { Margin = new Thickness(0, 8, 0, 0), AutoGenerateColumns = false, IsReadOnly = true, MinHeight = 200 };
        for (int i = 0; i < headers.Length; i++)
        {
            double w = (widths != null && i < widths.Length) ? widths[i] : 120;
            dg.Columns.Add(new DataGridTextColumn { Header = headers[i], Binding = new System.Windows.Data.Binding(bindings[i]), Width = new DataGridLength(w) });
        }
        return dg;
    }

    /// <summary>创建统计卡片 UI 元素</summary>
    private UIElement CreateStatCardElement(decimal value, string label, SolidColorBrush color)
    {
        var border = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(8), Padding = new Thickness(16), Margin = new Thickness(4), MinWidth = 160 };
        border.BorderBrush = new SolidColorBrush(Color.FromRgb(0xf0, 0xf0, 0xf0)); border.BorderThickness = new Thickness(1);
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = $"{value:N0}", FontSize = 28, FontWeight = FontWeights.Bold, Foreground = color });
        sp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Colors.Gray), Margin = new Thickness(0, 4, 0, 0) });
        border.Child = sp;
        return border;
    }

    /// <summary>创建主题色按钮控件</summary>
    private Button CreatePrimaryButton(string text, RoutedEventHandler? click = null)
    {
        var btn = new Button { Content = text, Background = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF)), Foreground = Brushes.White, BorderThickness = new Thickness(0), Padding = new Thickness(20, 8, 20, 8), Cursor = System.Windows.Input.Cursors.Hand, FontSize = 14, Margin = new Thickness(0, 0, 8, 0) };
        if (click != null) btn.Click += click;
        return btn;
    }

    // ==================== 首页仪表盘 (金蝶智慧记风格) ====================
    /// <summary>显示首页仪表盘（关键数据、图表入口等）</summary>
    private void ShowDashboard()
    {
        var mainPanel = new StackPanel();
        var summary = DatabaseService.GetDashboardSummary();
        var profit = DatabaseService.GetProfitSummary();

        // ===== 1. 关键数据卡片 =====
        var dataCard = CreateCard();
        var dataSp = new StackPanel();
        dataSp.Children.Add(new TextBlock { Text = "关键数据", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 16) });

        var dataGrid = new Grid();
        dataGrid.ColumnDefinitions.Add(new ColumnDefinition());
        dataGrid.ColumnDefinitions.Add(new ColumnDefinition());
        dataGrid.ColumnDefinitions.Add(new ColumnDefinition());

        var col1 = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        col1.Children.Add(new TextBlock { Text = "销售额", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Margin = new Thickness(0, 0, 0, 4) });
        col1.Children.Add(new TextBlock { Text = $"¥{summary["today_sales"]:N2}", FontSize = 22, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
        col1.Children.Add(new TextBlock { Text = $"本月 ¥{profit.SalesRevenue:N2}", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Margin = new Thickness(0, 4, 0, 0) });
        Grid.SetColumn(col1, 0); dataGrid.Children.Add(col1);

        var col2 = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        col2.Children.Add(new TextBlock { Text = "采购额", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Margin = new Thickness(0, 0, 0, 4) });
        col2.Children.Add(new TextBlock { Text = $"¥{summary["today_purchase"]:N2}", FontSize = 22, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
        col2.Children.Add(new TextBlock { Text = $"成本 ¥{profit.SalesCost:N2}", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Margin = new Thickness(0, 4, 0, 0) });
        Grid.SetColumn(col2, 1); dataGrid.Children.Add(col2);

        var col3 = new StackPanel();
        col3.Children.Add(new TextBlock { Text = "毛利润", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Margin = new Thickness(0, 0, 0, 4) });
        col3.Children.Add(new TextBlock { Text = $"¥{profit.GrossProfit:N2}", FontSize = 22, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(profit.GrossProfit >= 0 ? Color.FromRgb(0x52, 0xC4, 0x1A) : Color.FromRgb(0xFF, 0x4D, 0x4F)) });
        col3.Children.Add(new TextBlock { Text = $"毛利率 {profit.ProfitRate:N1}%", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Margin = new Thickness(0, 4, 0, 0) });
        Grid.SetColumn(col3, 2); dataGrid.Children.Add(col3);

        dataSp.Children.Add(dataGrid);
        dataCard.Child = dataSp;
        mainPanel.Children.Add(dataCard);

        // ===== 2. 常用功能 + 重要提醒 (左右布局) =====
        var midRow = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        midRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        midRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        midRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // 左：常用功能
        var funcCard = CreateCard();
        var funcSp = new StackPanel();
        funcSp.Children.Add(new TextBlock { Text = "常用功能", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 12) });
        var funcWrap = new WrapPanel();
        funcWrap.Children.Add(CreateQuickActionBtn("销售开单", "sales"));
        funcWrap.Children.Add(CreateQuickActionBtn("商品列表", "products"));
        funcWrap.Children.Add(CreateQuickActionBtn("进货", "purchase"));
        funcWrap.Children.Add(CreateQuickActionBtn("客户", "customers"));
        funcWrap.Children.Add(CreateQuickActionBtn("收款", "receipts"));
        funcWrap.Children.Add(CreateQuickActionBtn("库存查询", "inventory"));
        funcWrap.Children.Add(CreateQuickActionBtn("付款", "payments"));
        funcWrap.Children.Add(CreateQuickActionBtn("经营报表", "reports"));
        funcSp.Children.Add(funcWrap);
        funcCard.Child = funcSp;
        Grid.SetColumn(funcCard, 0); midRow.Children.Add(funcCard);

        // 右：重要提醒
        var alertCard = CreateCard();
        var alertSp = new StackPanel();
        alertSp.Children.Add(new TextBlock { Text = "重要提醒", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 12) });

        var lowStockCount = DatabaseService.GetProducts().Where(p => p.IsActive && p.MinStock > 0).Count(p => {
            var inv = DatabaseService.GetInventory().FirstOrDefault(i => i.ProductId == p.Id);
            return inv != null && inv.Quantity <= p.MinStock;
        });
        var debtCustomers = DatabaseService.GetSalesOrders().Where(o => o.Status != "cancelled").GroupBy(o => o.CustomerId).Count(g => g.Sum(o => o.TotalAmount) > 0);
        var debtSuppliers = DatabaseService.GetPurchaseOrders().Where(o => o.Status != "cancelled").GroupBy(o => o.SupplierId).Count(g => g.Sum(o => o.TotalAmount) > 0);

        alertSp.Children.Add(CreateAlertRow("库存预警", $"{lowStockCount}", lowStockCount > 0 ? Color.FromRgb(0xFF, 0x4D, 0x4F) : Color.FromRgb(0x52, 0xC4, 0x1A)));
        alertSp.Children.Add(CreateAlertRow("欠款客户", $"{debtCustomers}", debtCustomers > 0 ? Color.FromRgb(0xFF, 0x95, 0x00) : Color.FromRgb(0x52, 0xC4, 0x1A)));
        alertSp.Children.Add(CreateAlertRow("欠款供应商", $"{debtSuppliers}", debtSuppliers > 0 ? Color.FromRgb(0xFF, 0x95, 0x00) : Color.FromRgb(0x52, 0xC4, 0x1A)));

        var dueSales = DatabaseService.GetSalesOrders().Count(o => o.DueDate.HasValue && o.DueDate.Value >= DateTime.Today && o.DueDate.Value <= DateTime.Today.AddDays(7));
        alertSp.Children.Add(CreateAlertRow("近7天到期应收", $"{dueSales}", dueSales > 0 ? Color.FromRgb(0xFF, 0x95, 0x00) : Color.FromRgb(0x52, 0xC4, 0x1A)));

        alertCard.Child = alertSp;
        Grid.SetColumn(alertCard, 2); midRow.Children.Add(alertCard);
        mainPanel.Children.Add(midRow);

        // ===== 3. 资金概况 =====
        var finCard = CreateCard(); finCard.Margin = new Thickness(0, 12, 0, 0);
        var finSp = new StackPanel();
        finSp.Children.Add(new TextBlock { Text = "资金概况", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 12) });

        var finGrid = new Grid();
        finGrid.ColumnDefinitions.Add(new ColumnDefinition());
        finGrid.ColumnDefinitions.Add(new ColumnDefinition());
        finGrid.ColumnDefinitions.Add(new ColumnDefinition());
        finGrid.ColumnDefinitions.Add(new ColumnDefinition());
        finGrid.ColumnDefinitions.Add(new ColumnDefinition());

        var finItems = new[] {
            ("已收款", $"¥{profit.ReceivedAmount:N2}"),
            ("已付款", $"¥{profit.PaidAmount:N2}"),
            ("应收余额", $"¥{profit.ArBalance:N2}"),
            ("应付余额", $"¥{profit.ApBalance:N2}"),
            ("净现金流", $"¥{profit.NetCashFlow:N2}")
        };
        for (int i = 0; i < finItems.Length; i++)
        {
            var fsp = new StackPanel();
            fsp.Children.Add(new TextBlock { Text = finItems[i].Item1, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Margin = new Thickness(0, 0, 0, 4) });
            fsp.Children.Add(new TextBlock { Text = finItems[i].Item2, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            Grid.SetColumn(fsp, i); finGrid.Children.Add(fsp);
        }
        finSp.Children.Add(finGrid);
        finCard.Child = finSp;
        mainPanel.Children.Add(finCard);

        ContentArea.Content = mainPanel;
    }

    // 白色卡片容器
    /// <summary>创建白色圆角卡片容器</summary>
    private Border CreateCard()
    {
        return new Border { Background = Brushes.White, CornerRadius = new CornerRadius(4), Padding = new Thickness(16), BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1) };
    }

    // 提醒行
    private Border CreateAlertRow(string label, string count, Color color)
    {
        var border = new Border { Padding = new Thickness(0, 8, 0, 8), BorderBrush = new SolidColorBrush(Color.FromRgb(0xF0, 0xF0, 0xF0)), BorderThickness = new Thickness(0, 0, 0, 1) };
        var grid = new Grid();
        grid.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), VerticalAlignment = VerticalAlignment.Center });
        grid.Children.Add(new TextBlock { Text = count, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(color), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center });
        border.Child = grid;
        return border;
    }

    // 快捷操作按钮
    private Button CreateQuickActionBtn(string text, string page)
    {
        var btn = new Button
        {
            Content = text,
            Tag = page,
            Background = Brushes.White,
            Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(16, 8, 16, 8),
            Cursor = System.Windows.Input.Cursors.Hand,
            FontSize = 13,
            Margin = new Thickness(0, 0, 8, 8),
            MinWidth = 100
        };
        btn.Click += (s, e) => Navigate(page);
        return btn;
    }

    // ==================== 商品管理 ====================
    /// <summary>显示商品管理页面（商品列表、搜索、新增/编辑/删除）</summary>
    private void ShowProducts()
    {
        var mainGrid = new Grid();
        mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // ===== 左侧：分类树 =====
        var leftCard = CreateCard();
        leftCard.Margin = new Thickness(0, 0, 12, 0);
        var leftSp = new StackPanel();
        leftSp.Children.Add(new TextBlock { Text = "商品分类", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 8) });

        var categoryList = new ListBox { BorderThickness = new Thickness(0), Padding = new Thickness(0) };
        var categories = DatabaseService.GetCategories();
        categoryList.Items.Add("全部");
        foreach (var cat in categories) categoryList.Items.Add(cat.Name);
        categoryList.SelectedIndex = 0;
        leftSp.Children.Add(categoryList);
        leftCard.Child = leftSp;
        Grid.SetColumn(leftCard, 0); mainGrid.Children.Add(leftCard);

        // ===== 右侧：筛选 + 表格 =====
        var rightSp = new StackPanel();

        // 筛选栏
        var filterCard = CreateCard(); filterCard.Margin = new Thickness(0, 0, 0, 12); filterCard.Padding = new Thickness(12);
        var filterRow = new Grid();
        var filterLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var chkHideInactive = new CheckBox { Content = "隐藏停用商品", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        filterLeft.Children.Add(chkHideInactive);
        var txtSearch = new TextBox { Width = 220, Height = 32, Padding = new Thickness(8, 0, 8, 0), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索商品名称/编码/条码" };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索商品名称/编码/条码") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索商品名称/编码/条码"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterLeft.Children.Add(txtSearch);
        filterRow.Children.Add(filterLeft);

        var filterRight = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        filterRight.Children.Add(CreatePrimaryButton("新增商品", null));
        filterRight.Children.Add(CreateWhiteButton("导出", null));
        filterRow.Children.Add(filterRight);
        filterCard.Child = filterRow;
        rightSp.Children.Add(filterCard);

        // 表格
        bool canSeeCost = _currentUser?.IsTopLevel == true;
        var dg = CreateDataGrid(
            canSeeCost
                ? new[] { "编码", "名称", "分类", "品牌", "单位", "规格", "成本价", "销售价", "库存", "状态" }
                : new[] { "编码", "名称", "分类", "品牌", "单位", "规格", "销售价", "库存", "状态" },
            canSeeCost
                ? new[] { "Code", "Name", "CategoryName", "BrandName", "Unit", "Spec", "CostPrice", "SalePrice", "StockQty", "StatusText" }
                : new[] { "Code", "Name", "CategoryName", "BrandName", "Unit", "Spec", "SalePrice", "StockQty", "StatusText" },
            canSeeCost
                ? new double[] { 90, 160, 90, 90, 60, 90, 80, 80, 70, 60 }
                : new double[] { 90, 160, 90, 90, 60, 90, 80, 70, 60 });

        var allProducts = DatabaseService.GetProducts();
        var inventory = DatabaseService.GetInventory();

        void RefreshList()
        {
            var list = allProducts.AsEnumerable();
            if (chkHideInactive.IsChecked == true) list = list.Where(p => p.IsActive);
            var selCat = categoryList.SelectedItem?.ToString();
            if (!string.IsNullOrEmpty(selCat) && selCat != "全部") list = list.Where(p => p.CategoryName == selCat);
            var kw = txtSearch.Text == "搜索商品名称/编码/条码" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(p => (p.Code?.ToLower().Contains(kw) ?? false) || (p.Name?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(p => new {
                p.Id, p.Code, p.Name, p.CategoryName, p.BrandName, p.Unit, p.Spec, p.CostPrice, p.SalePrice, p.MinStock, p.IsActive,
                StockQty = inventory.FirstOrDefault(i => i.ProductId == p.Id)?.Quantity ?? 0,
                StatusText = p.IsActive ? "启用" : "停用"
            }).ToList();
        }
        RefreshList();

        categoryList.SelectionChanged += (s, e) => RefreshList();
        chkHideInactive.Checked += (s, e) => RefreshList();
        chkHideInactive.Unchecked += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        // 绑定按钮事件
        foreach (var child in filterRight.Children)
        {
            if (child is Button btn)
            {
                if (btn.Content?.ToString() == "新增商品")
                    btn.Click += (s, e) => { ShowProductEditor(null); allProducts = DatabaseService.GetProducts(); RefreshList(); };
            }
        }

        // 双击编辑
        dg.MouseDoubleClick += (s, e) =>
        {
            if (dg.SelectedItem != null)
            {
                dynamic sel = dg.SelectedItem;
                var product = DatabaseService.GetProducts().FirstOrDefault(p => p.Id == (int)sel.Id);
                if (product != null) { ShowProductEditor(product); allProducts = DatabaseService.GetProducts(); RefreshList(); }
            }
        };

        rightSp.Children.Add(dg);
        Grid.SetColumn(rightSp, 1); mainGrid.Children.Add(rightSp);

        ContentArea.Content = mainGrid;
    }

    private void ShowProductEditor(Product? p)
    {
        bool canSeeCost = _currentUser?.IsTopLevel == true;
        var dialog = CreateStyledDialog(p == null ? "新增商品" : "编辑商品", 680, 620);
        var mainPanel = new DockPanel();

        // ===== 底部按钮区 =====
        var btnBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        btnPanel.Children.Add(CreateWhiteButton("取消", (s, e) => dialog.Close()));
        var btnSaveAndNew = CreateWhiteButton("保存并新增", null);
        btnPanel.Children.Add(btnSaveAndNew);
        var btnSave = CreatePrimaryButton("保  存", null);
        btnPanel.Children.Add(btnSave);
        btnBar.Child = btnPanel;
        DockPanel.SetDock(btnBar, Dock.Bottom);
        mainPanel.Children.Add(btnBar);

        // ===== Tab 控件 =====
        var tabCtrl = new TabControl { BorderThickness = new Thickness(0), Background = Brushes.White, Padding = new Thickness(0) };

        // -- Tab1: 基础信息 --
        var tab1 = new TabItem { Header = "基础信息", Padding = new Thickness(16, 8, 16, 8) };
        var scroll1 = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
        var form1 = new StackPanel();

        TextBox CreateFormField(StackPanel parent, string label, bool required, string placeholder, double height = 32)
        {
            var row = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var lblPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            if (required) lblPanel.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
            lblPanel.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            row.Children.Add(lblPanel);
            var tb = new TextBox { Height = height, Padding = new Thickness(8, 0, 8, 0), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = placeholder };
            tb.GotFocus += (s, e) => { if (tb.Text == placeholder) { tb.Text = ""; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
            tb.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(tb.Text)) { tb.Text = placeholder; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
            row.Children.Add(tb);
            parent.Children.Add(row);
            return tb;
        }

        ComboBox CreateFormCombo(StackPanel parent, string label, bool required)
        {
            var row = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var lblPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            if (required) lblPanel.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
            lblPanel.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            row.Children.Add(lblPanel);
            var cmb = new ComboBox { Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, IsEditable = true, Padding = new Thickness(8, 4, 8, 4) };
            row.Children.Add(cmb);
            parent.Children.Add(row);
            return cmb;
        }

        // 使用 2 列布局
        Grid CreateTwoColRow(UIElement left, UIElement right)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetColumn(left, 0); g.Children.Add(left);
            Grid.SetColumn(right, 2); g.Children.Add(right);
            return g;
        }

        // 第1行：商品名称 + 条码
        var spName = new StackPanel(); var spBarcode = new StackPanel();
        var txtName = CreateFormField(spName, "商品名称", true, "请输入");
        var txtBarcode = CreateFormField(spBarcode, "条形码", false, "请输入");
        form1.Children.Add(CreateTwoColRow(spName, spBarcode));

        // 第2行：编号 + 分类
        var spCode = new StackPanel(); var spCat = new StackPanel();
        var txtCode = CreateFormField(spCode, "编号/货号", false, "便于内部管理");
        var cmbCategory = CreateFormCombo(spCat, "商品类别", true);
        cmbCategory.ItemsSource = DatabaseService.GetCategories().Select(c => c.Name).ToList();
        form1.Children.Add(CreateTwoColRow(spCode, spCat));

        // 第3行：品牌 + 单位
        var spBrand = new StackPanel(); var spUnit = new StackPanel();
        var cmbBrand = CreateFormCombo(spBrand, "品牌", false);
        cmbBrand.ItemsSource = DatabaseService.GetBrands().Select(b => b.Name).ToList();
        var txtUnit = CreateFormField(spUnit, "主单位", false, "如: 个/件/套");
        form1.Children.Add(CreateTwoColRow(spBrand, spUnit));

        // 第4行：规格 + 产地
        var spSpec = new StackPanel(); var spOrigin = new StackPanel();
        var txtSpec = CreateFormField(spSpec, "规格", false, "如: 300ml");
        var txtOrigin = CreateFormField(spOrigin, "产地", false, "请输入");
        form1.Children.Add(CreateTwoColRow(spSpec, spOrigin));

        // 第5行：备注（全宽）
        var txtRemark = CreateFormField(form1, "备注", false, "请输入", 60);

        scroll1.Content = form1;
        tab1.Content = scroll1;
        tabCtrl.Items.Add(tab1);

        // -- Tab2: 商品价格 --
        var tab2 = new TabItem { Header = "商品价格", Padding = new Thickness(16, 8, 16, 8) };
        var scroll2 = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
        var form2 = new StackPanel();

        TextBox? txtCostPrice = null;
        TextBox? txtMargin = null;
        if (canSeeCost)
        {
            var spCost = new StackPanel(); var spMargin = new StackPanel();
            txtCostPrice = CreateFormField(spCost, "进货价(成本价)", false, "¥ 0.00");
            txtMargin = CreateFormField(spMargin, "利润率(%)", false, "0");
            form2.Children.Add(CreateTwoColRow(spCost, spMargin));
        }
        var spSale = new StackPanel(); var spWhole = new StackPanel();
        var txtSalePrice = CreateFormField(spSale, "零售价(销售价)", false, "¥ 0.00");
        var txtWeight = CreateFormField(spWhole, "重量(kg)", false, "0");
        form2.Children.Add(CreateTwoColRow(spSale, spWhole));

        // 利润率自动计算
        if (canSeeCost && txtCostPrice != null && txtMargin != null)
        {
            var salePriceRef = txtSalePrice;
            var costRef = txtCostPrice;
            var marginRef = txtMargin;
            void CalcSalePrice(object? sender, System.Windows.Controls.TextChangedEventArgs args)
            {
                var costText = costRef.Text == "¥ 0.00" ? "" : costRef.Text;
                var marginText = marginRef.Text == "0" ? "" : marginRef.Text;
                if (decimal.TryParse(costText, out var cost) && decimal.TryParse(marginText, out var margin))
                {
                    salePriceRef.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33));
                    salePriceRef.Text = Math.Round(cost * (1 + margin / 100), 2).ToString();
                }
            }
            costRef.TextChanged += CalcSalePrice;
            marginRef.TextChanged += CalcSalePrice;
        }

        scroll2.Content = form2;
        tab2.Content = scroll2;
        tabCtrl.Items.Add(tab2);

        // -- Tab3: 商品库存 --
        var tab3 = new TabItem { Header = "商品库存", Padding = new Thickness(16, 8, 16, 8) };
        var scroll3 = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
        var form3 = new StackPanel();

        var spMin = new StackPanel(); var spMax = new StackPanel();
        var txtMinStock = CreateFormField(spMin, "库存下限(预警)", false, "0");
        var txtMaxStock = CreateFormField(spMax, "库存上限", false, "0");
        form3.Children.Add(CreateTwoColRow(spMin, spMax));

        form3.Children.Add(new TextBlock { Text = "提示: 当库存低于下限时，首页将出现低库存预警提醒", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Margin = new Thickness(0, 8, 0, 0) });

        scroll3.Content = form3;
        tab3.Content = scroll3;
        tabCtrl.Items.Add(tab3);

        mainPanel.Children.Add(tabCtrl);

        // ===== 数据回填 =====
        void SetField(TextBox tb, string? val, string placeholder)
        {
            if (!string.IsNullOrEmpty(val) && val != "0" && val != "0.00")
            {
                tb.Text = val;
                tb.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33));
            }
        }

        if (p != null)
        {
            SetField(txtName, p.Name, "请输入"); SetField(txtBarcode, p.Barcode, "请输入");
            SetField(txtCode, p.Code, "便于内部管理"); cmbCategory.Text = p.CategoryName; cmbBrand.Text = p.BrandName;
            SetField(txtUnit, p.Unit, "如: 个/件/套"); SetField(txtSpec, p.Spec, "如: 300ml");
            SetField(txtOrigin, p.Origin, "请输入"); SetField(txtRemark, p.Remark, "请输入");
            if (txtCostPrice != null) SetField(txtCostPrice, p.CostPrice.ToString(), "¥ 0.00");
            SetField(txtSalePrice, p.SalePrice.ToString(), "¥ 0.00");
            if (txtMargin != null && p.CostPrice > 0) SetField(txtMargin, Math.Round((p.SalePrice / p.CostPrice - 1) * 100, 2).ToString(), "0");
            SetField(txtMinStock, p.MinStock.ToString(), "0"); SetField(txtMaxStock, p.MaxStock.ToString(), "0");
            SetField(txtWeight, p.Weight.ToString(), "0");
        }

        // ===== 保存逻辑 =====
        string ReadField(TextBox tb, string placeholder) => tb.Text == placeholder ? "" : tb.Text.Trim();

        void DoSave(bool addNext)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ReadField(txtName, "请输入"))) { MessageBox.Show("请输入商品名称", "提示"); return; }
                var product = p ?? new Product();
                product.Name = ReadField(txtName, "请输入"); product.Code = ReadField(txtCode, "便于内部管理");
                product.Barcode = ReadField(txtBarcode, "请输入"); product.Unit = ReadField(txtUnit, "如: 个/件/套");
                product.Spec = ReadField(txtSpec, "如: 300ml"); product.Origin = ReadField(txtOrigin, "请输入");
                product.Remark = ReadField(txtRemark, "请输入");
                product.CostPrice = (txtCostPrice != null && decimal.TryParse(ReadField(txtCostPrice, "¥ 0.00"), out var cp)) ? cp : (p?.CostPrice ?? 0);
                product.SalePrice = decimal.TryParse(ReadField(txtSalePrice, "¥ 0.00"), out var sp2) ? sp2 : 0;
                product.MinStock = int.TryParse(ReadField(txtMinStock, "0"), out var mn) ? mn : 0;
                product.MaxStock = int.TryParse(ReadField(txtMaxStock, "0"), out var mx) ? mx : 0;
                product.Weight = decimal.TryParse(ReadField(txtWeight, "0"), out var w) ? w : 0;
                product.IsActive = true;

                var cats = DatabaseService.GetCategories();
                var selCat = cats.FirstOrDefault(c => c.Name == cmbCategory.Text);
                if (selCat != null) { product.CategoryId = selCat.Id; product.CategoryName = selCat.Name; }
                var brands = DatabaseService.GetBrands();
                var selBrand = brands.FirstOrDefault(b => b.Name == cmbBrand.Text);
                if (selBrand != null) product.BrandId = selBrand.Id;

                DatabaseService.SaveProduct(product);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, p == null ? "新增商品" : "编辑商品", product.Name);

                if (addNext)
                {
                    p = null;
                    txtName.Text = "请输入"; txtName.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99));
                    txtCode.Text = "便于内部管理"; txtCode.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99));
                    txtBarcode.Text = "请输入"; txtBarcode.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99));
                    tabCtrl.SelectedIndex = 0;
                }
                else dialog.Close();
            }
            catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        btnSave.Click += (s, e) => DoSave(false);
        btnSaveAndNew.Click += (s, e) => DoSave(true);

        SetDialogContent(dialog, mainPanel);
        dialog.ShowDialog();
    }

    // ==================== 商品分类 ====================
    /// <summary>显示商品分类管理页面</summary>
    private void ShowCategories()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("商品分类", "🏷️"));

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal };
        var txtSearch = new TextBox { Width = 200, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Text = "搜索分类名称", Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索分类名称") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索分类名称"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)); } };
        var btnNew = CreatePrimaryButton("+ 新增分类", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        var btnDel = CreateDangerButton("删除", null);
        btnDel.Margin = new Thickness(8, 0, 0, 0);
        filterRow.Children.Add(txtSearch); filterRow.Children.Add(btnNew); filterRow.Children.Add(btnDel);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "ID", "分类名称", "上级分类", "排序" }, new[] { "Id", "Name", "ParentName", "SortOrder" }, new double[] { 60, 200, 160, 80 });
        var allCategories = DatabaseService.GetCategories();
        void RefreshList()
        {
            var list = allCategories.AsEnumerable();
            var kw = txtSearch.Text == "搜索分类名称" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(c => c.Name?.ToLower().Contains(kw) ?? false);
            dg.ItemsSource = list.Select(c => new { c.Id, c.Name, ParentName = c.ParentId > 0 ? (allCategories.FirstOrDefault(x => x.Id == c.ParentId)?.Name ?? "-") : "-", c.SortOrder }).ToList();
        }
        RefreshList();
        void Refresh() { allCategories = DatabaseService.GetCategories(); RefreshList(); }
        txtSearch.TextChanged += (s, e) => RefreshList();
        container.Children.Add(dg);

        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新增分类", 420, 280);
            var outerPanel = new DockPanel();
            var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
            var btnSave = CreatePrimaryButton("保存", null);
            bottomBtns.Children.Add(btnSave);
            bottomBar.Child = bottomBtns; DockPanel.SetDock(bottomBar, Dock.Bottom); outerPanel.Children.Add(bottomBar);

            var formGrid = new Grid { Margin = new Thickness(20, 16, 20, 16) };
            formGrid.ColumnDefinitions.Add(new ColumnDefinition()); formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); formGrid.ColumnDefinitions.Add(new ColumnDefinition());
            formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var txtName = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var txtSort = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Text = "0" };
            var cmbParent = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center }; cmbParent.Items.Add("无"); foreach (var c in allCategories) cmbParent.Items.Add(c.Name); cmbParent.SelectedIndex = 0;

            void AddField(string label, UIElement ctrl, int row, int col, bool req = false) { var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) }; var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) }; if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) }); lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) }); sp.Children.Add(lp); sp.Children.Add(ctrl); Grid.SetRow(sp, row); Grid.SetColumn(sp, col); formGrid.Children.Add(sp); }
            AddField("分类名称", txtName, 0, 0, true); AddField("上级分类", cmbParent, 0, 2);
            AddField("排序号", txtSort, 1, 0);
            outerPanel.Children.Add(formGrid);

            btnSave.Click += (s3, e3) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text)) { MessageBox.Show("请输入分类名称"); return; }
                var cat = new Category { Name = txtName.Text.Trim(), SortOrder = int.TryParse(txtSort.Text, out var so) ? so : 0 };
                if (cmbParent.SelectedIndex > 0) cat.ParentId = allCategories[cmbParent.SelectedIndex - 1].Id;
                DatabaseService.SaveCategory(cat);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "新增分类", txtName.Text);
                dialog.Close(); Refresh();
            };
            SetDialogContent(dialog, outerPanel); dialog.ShowDialog();
        };
        btnDel.Click += (s, e) => { if (dg.SelectedItem != null) { var id = (int)((dynamic)dg.SelectedItem).Id; DatabaseService.DeleteCategory(id); Refresh(); } };

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 供应商管理 ====================
    /// <summary>显示供应商管理页面</summary>
    private void ShowSuppliers()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var txtSearch = new TextBox { Width = 220, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索供应商名称/联系人/电话" };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索供应商名称/联系人/电话") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索供应商名称/联系人/电话"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow.Children.Add(txtSearch);
        var btnNew = CreatePrimaryButton("新增供应商", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(btnNew);
        filterRow.Children.Add(CreateWhiteButton("导出", null));
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "编码", "名称", "联系人", "电话", "地址", "备注" }, new[] { "Code", "Name", "Contact", "Phone", "Address", "Remark" }, new double[] { 100, 160, 100, 120, 200, 120 });
        var allSuppliers = DatabaseService.GetSuppliers();
        void RefreshList()
        {
            var kw = txtSearch.Text == "搜索供应商名称/联系人/电话" ? "" : txtSearch.Text.Trim().ToLower();
            var list = allSuppliers.AsEnumerable();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(s2 => (s2.Name?.ToLower().Contains(kw) ?? false) || (s2.Contact?.ToLower().Contains(kw) ?? false) || (s2.Phone?.Contains(kw) ?? false));
            dg.ItemsSource = list.ToList();
        }
        void Refresh() { allSuppliers = DatabaseService.GetSuppliers(); RefreshList(); }
        RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        btnNew.Click += (s, e) => { ShowSupplierEditor(null, Refresh); };
        dg.MouseDoubleClick += (s, e) => { if (dg.SelectedItem is Supplier sp) ShowSupplierEditor(sp, Refresh); };
        container.Children.Add(dg);
        scroll.Content = container; ContentArea.Content = scroll;
    }

    private void ShowSupplierEditor(Supplier? s, Action refresh)
    {
        var dialog = CreateStyledDialog(s == null ? "新增供应商" : "编辑供应商", 680, 620);
        var mainPanel = new DockPanel();

        var btnBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        btnPanel.Children.Add(CreateWhiteButton("取消", (s2, e2) => dialog.Close()));
        var btnSave = CreatePrimaryButton("保  存", null);
        btnPanel.Children.Add(btnSave);
        btnBar.Child = btnPanel;
        DockPanel.SetDock(btnBar, Dock.Bottom);
        mainPanel.Children.Add(btnBar);

        var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
        var form = new StackPanel();
        var g1 = new Grid(); g1.ColumnDefinitions.Add(new ColumnDefinition()); g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); g1.ColumnDefinitions.Add(new ColumnDefinition());

        TextBox MkF(string label, bool req, string ph, double h = 32)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var lbl = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            if (req) lbl.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
            lbl.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            sp.Children.Add(lbl);
            var tb = new TextBox { Height = h, Padding = new Thickness(8, 0, 8, 0), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = ph };
            tb.GotFocus += (s2, e2) => { if (tb.Text == ph) { tb.Text = ""; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
            tb.LostFocus += (s2, e2) => { if (string.IsNullOrWhiteSpace(tb.Text)) { tb.Text = ph; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
            sp.Children.Add(tb);
            return tb;
        }

        void AddRow(int row2, UIElement left, UIElement right) { g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Grid.SetRow(left, row2); Grid.SetColumn(left, 0); g1.Children.Add(left); Grid.SetRow(right, row2); Grid.SetColumn(right, 2); g1.Children.Add(right); }

        // 基本信息
        form.Children.Add(new TextBlock { Text = "基本信息", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 10) });

        var spName = new StackPanel(); var spCode = new StackPanel();
        var txtName = MkF("供应商名称", true, "请输入"); spName.Children.Add(txtName.Parent as UIElement ?? txtName);
        var txtCode = MkF("编码", false, "自动生成或手动输入"); spCode.Children.Add(txtCode.Parent as UIElement ?? txtCode);
        AddRow(0, spName, spCode);

        var spContact = new StackPanel(); var spPhone = new StackPanel();
        var txtContact = MkF("联系人", false, "请输入"); spContact.Children.Add(txtContact.Parent as UIElement ?? txtContact);
        var txtPhone = MkF("手机号码", false, "请输入"); spPhone.Children.Add(txtPhone.Parent as UIElement ?? txtPhone);
        AddRow(1, spContact, spPhone);

        var spEmail = new StackPanel(); var spWeChat = new StackPanel();
        var txtEmail = MkF("邮箱", false, "请输入邮箱"); spEmail.Children.Add(txtEmail.Parent as UIElement ?? txtEmail);
        var txtWeChat = MkF("微信号", false, "请输入微信号"); spWeChat.Children.Add(txtWeChat.Parent as UIElement ?? txtWeChat);
        AddRow(2, spEmail, spWeChat);

        var spTaxNo = new StackPanel(); var spBirthday = new StackPanel();
        var txtTaxNo = MkF("供应商税号", false, "请输入税号"); spTaxNo.Children.Add(txtTaxNo.Parent as UIElement ?? txtTaxNo);
        var spBdInner = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var lblBd = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        lblBd.Children.Add(new TextBlock { Text = "生日", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
        spBdInner.Children.Add(lblBd);
        var dpBirthday = new DatePicker { Height = 32, FontSize = 13 };
        spBdInner.Children.Add(dpBirthday);
        spBirthday.Children.Add(spBdInner);
        AddRow(3, spTaxNo, spBirthday);

        form.Children.Add(g1);

        // 银行信息
        form.Children.Add(new TextBlock { Text = "银行信息", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 8, 0, 10) });
        var g2 = new Grid(); g2.ColumnDefinitions.Add(new ColumnDefinition()); g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); g2.ColumnDefinitions.Add(new ColumnDefinition());
        var spBankName = new StackPanel(); var spBankAcct = new StackPanel();
        var txtBankName = MkF("开户银行", false, "请输入开户银行"); spBankName.Children.Add(txtBankName.Parent as UIElement ?? txtBankName);
        var txtBankAcct = MkF("银行账号", false, "请输入银行账号"); spBankAcct.Children.Add(txtBankAcct.Parent as UIElement ?? txtBankAcct);
        g2.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(spBankName, 0); Grid.SetColumn(spBankName, 0); g2.Children.Add(spBankName);
        Grid.SetRow(spBankAcct, 0); Grid.SetColumn(spBankAcct, 2); g2.Children.Add(spBankAcct);
        form.Children.Add(g2);

        // 地址信息
        form.Children.Add(new TextBlock { Text = "地址信息", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 8, 0, 10) });
        var txtAddress = MkF("联系地址", false, "请输入详细地址"); form.Children.Add(txtAddress.Parent as UIElement ?? txtAddress);
        var txtDeliveryAddr = MkF("收货地址", false, "请输入收货/发货地址"); form.Children.Add(txtDeliveryAddr.Parent as UIElement ?? txtDeliveryAddr);
        var txtRemark = MkF("备注", false, "请输入", 60); form.Children.Add(txtRemark.Parent as UIElement ?? txtRemark);

        // 数据回填
        void SetF(TextBox tb, string? val) { if (!string.IsNullOrEmpty(val)) { tb.Text = val; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } }
        if (s != null)
        {
            SetF(txtCode, s.Code); SetF(txtName, s.Name); SetF(txtContact, s.Contact); SetF(txtPhone, s.Phone);
            SetF(txtEmail, s.Email); SetF(txtWeChat, s.WeChat); SetF(txtTaxNo, s.TaxNo);
            SetF(txtBankName, s.BankName); SetF(txtBankAcct, s.BankAccount);
            SetF(txtAddress, s.Address); SetF(txtDeliveryAddr, s.DeliveryAddress); SetF(txtRemark, s.Remark);
            dpBirthday.SelectedDate = s.Birthday;
        }
        string RdF(TextBox tb, string ph) => tb.Text == ph ? "" : tb.Text.Trim();

        btnSave.Click += (s2, e2) =>
        {
            if (string.IsNullOrWhiteSpace(RdF(txtName, "请输入"))) { MessageBox.Show("请输入供应商名称", "提示"); return; }
            try
            {
                var sup = s ?? new Supplier();
                sup.Code = RdF(txtCode, "自动生成或手动输入"); sup.Name = RdF(txtName, "请输入");
                sup.Contact = RdF(txtContact, "请输入"); sup.Phone = RdF(txtPhone, "请输入");
                sup.Email = RdF(txtEmail, "请输入邮箱"); sup.WeChat = RdF(txtWeChat, "请输入微信号");
                sup.TaxNo = RdF(txtTaxNo, "请输入税号"); sup.Birthday = dpBirthday.SelectedDate;
                sup.BankName = RdF(txtBankName, "请输入开户银行"); sup.BankAccount = RdF(txtBankAcct, "请输入银行账号");
                sup.Address = RdF(txtAddress, "请输入详细地址"); sup.DeliveryAddress = RdF(txtDeliveryAddr, "请输入收货/发货地址");
                sup.Remark = RdF(txtRemark, "请输入");
                DatabaseService.SaveSupplier(sup);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, s == null ? "新增供应商" : "编辑供应商", sup.Name);
                dialog.Close(); refresh();
            }
            catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
        };
        scrollInner.Content = form;
        mainPanel.Children.Add(scrollInner);
        SetDialogContent(dialog, mainPanel);
        dialog.ShowDialog();
    }

    // ==================== 客户管理 ====================
    /// <summary>显示客户管理页面</summary>
    private void ShowCustomers()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var txtSearch = new TextBox { Width = 220, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索客户名称/联系人/电话" };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索客户名称/联系人/电话") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索客户名称/联系人/电话"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow.Children.Add(txtSearch);
        var btnNew = CreatePrimaryButton("新增客户", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(btnNew);
        filterRow.Children.Add(CreateWhiteButton("导出", null));
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "编码", "名称", "联系人", "电话", "地址", "备注" }, new[] { "Code", "Name", "Contact", "Phone", "Address", "Remark" }, new double[] { 100, 160, 100, 120, 200, 120 });
        var allCustomers = DatabaseService.GetCustomers();
        void RefreshList()
        {
            var kw = txtSearch.Text == "搜索客户名称/联系人/电话" ? "" : txtSearch.Text.Trim().ToLower();
            var list = allCustomers.AsEnumerable();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(c2 => (c2.Name?.ToLower().Contains(kw) ?? false) || (c2.Contact?.ToLower().Contains(kw) ?? false) || (c2.Phone?.Contains(kw) ?? false));
            dg.ItemsSource = list.ToList();
        }
        void Refresh() { allCustomers = DatabaseService.GetCustomers(); RefreshList(); }
        RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        btnNew.Click += (s, e) => { ShowCustomerEditor(null, Refresh); };
        dg.MouseDoubleClick += (s, e) => { if (dg.SelectedItem is Customer cu) ShowCustomerEditor(cu, Refresh); };
        container.Children.Add(dg);
        scroll.Content = container; ContentArea.Content = scroll;
    }

    private void ShowCustomerEditor(Customer? c, Action refresh)
    {
        var dialog = CreateStyledDialog(c == null ? "新增客户" : "编辑客户", 680, 620);
        var mainPanel = new DockPanel();

        var btnBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        btnPanel.Children.Add(CreateWhiteButton("取消", (s, e) => dialog.Close()));
        var btnSave = CreatePrimaryButton("保  存", null);
        btnPanel.Children.Add(btnSave);
        btnBar.Child = btnPanel;
        DockPanel.SetDock(btnBar, Dock.Bottom);
        mainPanel.Children.Add(btnBar);

        var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
        var form = new StackPanel();
        var g1 = new Grid(); g1.ColumnDefinitions.Add(new ColumnDefinition()); g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); g1.ColumnDefinitions.Add(new ColumnDefinition());

        TextBox MkF(string label, bool req, string ph, double h = 32)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
            lp.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            sp.Children.Add(lp);
            var tb = new TextBox { Height = h, Padding = new Thickness(8, 0, 8, 0), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = ph };
            tb.GotFocus += (s, e) => { if (tb.Text == ph) { tb.Text = ""; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
            tb.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(tb.Text)) { tb.Text = ph; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
            sp.Children.Add(tb);
            return tb;
        }

        void AddRow(int row, UIElement left, UIElement right) { g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Grid.SetRow(left, row); Grid.SetColumn(left, 0); g1.Children.Add(left); Grid.SetRow(right, row); Grid.SetColumn(right, 2); g1.Children.Add(right); }

        // 基本信息区标题
        form.Children.Add(new TextBlock { Text = "基本信息", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 10) });

        var spN = new StackPanel(); var spC = new StackPanel();
        var txtName = MkF("客户名称", true, "请输入"); spN.Children.Add(txtName.Parent as UIElement ?? txtName);
        var txtCode = MkF("编码", false, "自动生成或手动输入"); spC.Children.Add(txtCode.Parent as UIElement ?? txtCode);
        AddRow(0, spN, spC);

        var spCt = new StackPanel(); var spPh = new StackPanel();
        var txtContact = MkF("联系人", false, "请输入"); spCt.Children.Add(txtContact.Parent as UIElement ?? txtContact);
        var txtPhone = MkF("手机号码", false, "请输入"); spPh.Children.Add(txtPhone.Parent as UIElement ?? txtPhone);
        AddRow(1, spCt, spPh);

        var spEmail = new StackPanel(); var spWeChat = new StackPanel();
        var txtEmail = MkF("邮箱", false, "请输入邮箱"); spEmail.Children.Add(txtEmail.Parent as UIElement ?? txtEmail);
        var txtWeChat = MkF("微信号", false, "请输入微信号"); spWeChat.Children.Add(txtWeChat.Parent as UIElement ?? txtWeChat);
        AddRow(2, spEmail, spWeChat);

        var spTaxNo = new StackPanel(); var spBirthday = new StackPanel();
        var txtTaxNo = MkF("客户税号", false, "请输入税号"); spTaxNo.Children.Add(txtTaxNo.Parent as UIElement ?? txtTaxNo);
        // 生日用DatePicker
        var spBdInner = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var lblBd = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        lblBd.Children.Add(new TextBlock { Text = "生日", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
        spBdInner.Children.Add(lblBd);
        var dpBirthday = new DatePicker { Height = 32, FontSize = 13 };
        spBdInner.Children.Add(dpBirthday);
        spBirthday.Children.Add(spBdInner);
        AddRow(3, spTaxNo, spBirthday);

        form.Children.Add(g1);

        // 银行信息区标题
        form.Children.Add(new TextBlock { Text = "银行信息", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 8, 0, 10) });
        var g2 = new Grid(); g2.ColumnDefinitions.Add(new ColumnDefinition()); g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); g2.ColumnDefinitions.Add(new ColumnDefinition());
        var spBankName = new StackPanel(); var spBankAcct = new StackPanel();
        var txtBankName = MkF("开户银行", false, "请输入开户银行"); spBankName.Children.Add(txtBankName.Parent as UIElement ?? txtBankName);
        var txtBankAcct = MkF("银行账号", false, "请输入银行账号"); spBankAcct.Children.Add(txtBankAcct.Parent as UIElement ?? txtBankAcct);
        g2.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(spBankName, 0); Grid.SetColumn(spBankName, 0); g2.Children.Add(spBankName);
        Grid.SetRow(spBankAcct, 0); Grid.SetColumn(spBankAcct, 2); g2.Children.Add(spBankAcct);
        form.Children.Add(g2);

        // 地址信息
        form.Children.Add(new TextBlock { Text = "地址信息", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 8, 0, 10) });
        var txtAddress = MkF("联系地址", false, "请输入详细地址"); form.Children.Add(txtAddress.Parent as UIElement ?? txtAddress);
        var txtDeliveryAddr = MkF("收货地址", false, "请输入收货/发货地址"); form.Children.Add(txtDeliveryAddr.Parent as UIElement ?? txtDeliveryAddr);
        var txtRemark = MkF("备注", false, "请输入", 60); form.Children.Add(txtRemark.Parent as UIElement ?? txtRemark);

        // 数据回填
        void SetF(TextBox tb, string? val) { if (!string.IsNullOrEmpty(val)) { tb.Text = val; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } }
        if (c != null)
        {
            SetF(txtCode, c.Code); SetF(txtName, c.Name); SetF(txtContact, c.Contact); SetF(txtPhone, c.Phone);
            SetF(txtEmail, c.Email); SetF(txtWeChat, c.WeChat); SetF(txtTaxNo, c.TaxNo);
            SetF(txtBankName, c.BankName); SetF(txtBankAcct, c.BankAccount);
            SetF(txtAddress, c.Address); SetF(txtDeliveryAddr, c.DeliveryAddress); SetF(txtRemark, c.Remark);
            dpBirthday.SelectedDate = c.Birthday;
        }
        string RdF(TextBox tb, string ph) => tb.Text == ph ? "" : tb.Text.Trim();

        btnSave.Click += (s, e) =>
        {
            if (string.IsNullOrWhiteSpace(RdF(txtName, "请输入"))) { MessageBox.Show("请输入客户名称", "提示"); return; }
            try
            {
                var cu = c ?? new Customer();
                cu.Code = RdF(txtCode, "自动生成或手动输入"); cu.Name = RdF(txtName, "请输入");
                cu.Contact = RdF(txtContact, "请输入"); cu.Phone = RdF(txtPhone, "请输入");
                cu.Email = RdF(txtEmail, "请输入邮箱"); cu.WeChat = RdF(txtWeChat, "请输入微信号");
                cu.TaxNo = RdF(txtTaxNo, "请输入税号"); cu.Birthday = dpBirthday.SelectedDate;
                cu.BankName = RdF(txtBankName, "请输入开户银行"); cu.BankAccount = RdF(txtBankAcct, "请输入银行账号");
                cu.Address = RdF(txtAddress, "请输入详细地址"); cu.DeliveryAddress = RdF(txtDeliveryAddr, "请输入收货/发货地址");
                cu.Remark = RdF(txtRemark, "请输入");
                DatabaseService.SaveCustomer(cu);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, c == null ? "新增客户" : "编辑客户", cu.Name);
                dialog.Close(); refresh();
            }
            catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
        };
        scrollInner.Content = form;
        mainPanel.Children.Add(scrollInner);
        SetDialogContent(dialog, mainPanel);
        dialog.ShowDialog();
    }

    // ==================== 仓库管理 ====================
    /// <summary>显示仓库管理页面</summary>
    private void ShowWarehouses()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("仓库管理", "🏗️"));

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal };
        var txtSearch = new TextBox { Width = 200, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Text = "搜索仓库名称/地址", Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索仓库名称/地址") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索仓库名称/地址"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)); } };
        var btnNew = CreatePrimaryButton("+ 新增仓库", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(txtSearch); filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "ID", "名称", "地址" }, new[] { "Id", "Name", "Address" }, new double[] { 60, 200, 360 });
        var allWarehouses = DatabaseService.GetWarehouses();
        void RefreshList()
        {
            var list = allWarehouses.AsEnumerable();
            var kw = txtSearch.Text == "搜索仓库名称/地址" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(w => (w.Name?.ToLower().Contains(kw) ?? false) || (w.Address?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.ToList();
        }
        RefreshList();
        void Refresh() { allWarehouses = DatabaseService.GetWarehouses(); RefreshList(); }
        txtSearch.TextChanged += (s, e) => RefreshList();
        container.Children.Add(dg);

        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新增仓库", 420, 250);
            var outerPanel = new DockPanel();
            var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
            var btnSave = CreatePrimaryButton("保存", null);
            bottomBtns.Children.Add(btnSave);
            bottomBar.Child = bottomBtns; DockPanel.SetDock(bottomBar, Dock.Bottom); outerPanel.Children.Add(bottomBar);

            var formGrid = new Grid { Margin = new Thickness(20, 16, 20, 16) };
            formGrid.ColumnDefinitions.Add(new ColumnDefinition()); formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); formGrid.ColumnDefinitions.Add(new ColumnDefinition());
            formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var txtName = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var txtAddr = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };

            void AddField(string label, UIElement ctrl, int row, int col, bool req = false) { var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) }; var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) }; if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) }); lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) }); sp.Children.Add(lp); sp.Children.Add(ctrl); Grid.SetRow(sp, row); Grid.SetColumn(sp, col); formGrid.Children.Add(sp); }
            AddField("仓库名称", txtName, 0, 0, true); AddField("地址", txtAddr, 0, 2);
            outerPanel.Children.Add(formGrid);

            btnSave.Click += (s3, e3) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text)) { MessageBox.Show("请输入仓库名称"); return; }
                DatabaseService.SaveWarehouse(new Warehouse { Name = txtName.Text.Trim(), Address = txtAddr.Text.Trim() });
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "新增仓库", txtName.Text);
                dialog.Close(); Refresh();
            };
            SetDialogContent(dialog, outerPanel); dialog.ShowDialog();
        };

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 采购订单 ====================
    /// <summary>显示采购订单列表页面</summary>
    private void ShowPurchaseOrders()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterGrid = new Grid();
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // 第一行：日期 + 状态 + 搜索
        var filterRow1 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        filterRow1.Children.Add(new TextBlock { Text = "日期:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var dpStart = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now.AddMonths(-1) };
        filterRow1.Children.Add(dpStart);
        filterRow1.Children.Add(new TextBlock { Text = "~", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) });
        var dpEnd = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now };
        filterRow1.Children.Add(dpEnd);
        filterRow1.Children.Add(new TextBlock { Text = "状态:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 6, 0) });
        var cmbStatus = new ComboBox { Width = 100, FontSize = 12, SelectedIndex = 0 };
        cmbStatus.Items.Add("全部"); cmbStatus.Items.Add("草稿"); cmbStatus.Items.Add("已确认"); cmbStatus.Items.Add("已取消");
        filterRow1.Children.Add(cmbStatus);
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索单号/供应商", Margin = new Thickness(20, 0, 0, 0) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索单号/供应商") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索单号/供应商"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow1.Children.Add(txtSearch);
        Grid.SetRow(filterRow1, 0);
        filterGrid.Children.Add(filterRow1);

        // 第二行：操作按钮
        var filterRow2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var btnNew = CreatePrimaryButton("新建采购单", null);
        var btnExport = CreateWhiteButton("导出", null);
        filterRow2.Children.Add(btnNew);
        filterRow2.Children.Add(btnExport);
        Grid.SetRow(filterRow2, 1);
        filterGrid.Children.Add(filterRow2);
        filterCard.Child = filterGrid;
        container.Children.Add(filterCard);

        // 数据表格
        var dg = CreateDataGrid(new[] { "单号", "供应商", "仓库", "日期", "付款日期", "金额", "折扣(%)", "状态" }, new[] { "OrderNo", "SupplierName", "WarehouseName", "OrderDateStr", "DueDateStr", "AmountStr", "DiscountRate", "StatusText" }, new double[] { 140, 120, 100, 100, 100, 100, 70, 80 });

        var allOrders = DatabaseService.GetPurchaseOrders();
        void RefreshList()
        {
            var list = allOrders.AsEnumerable();
            if (dpStart.SelectedDate.HasValue) list = list.Where(o => o.OrderDate >= dpStart.SelectedDate.Value);
            if (dpEnd.SelectedDate.HasValue) list = list.Where(o => o.OrderDate <= dpEnd.SelectedDate.Value.AddDays(1));
            var statusIdx = cmbStatus.SelectedIndex;
            if (statusIdx == 1) list = list.Where(o => o.Status == "draft");
            else if (statusIdx == 2) list = list.Where(o => o.Status == "confirmed");
            else if (statusIdx == 3) list = list.Where(o => o.Status == "cancelled");
            var kw = txtSearch.Text == "搜索单号/供应商" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(o => (o.OrderNo?.ToLower().Contains(kw) ?? false) || (o.SupplierName?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(o => new {
                o.Id, o.OrderNo, o.SupplierName, o.WarehouseName, o.DiscountRate,
                OrderDateStr = o.OrderDate.ToString("yyyy-MM-dd"),
                DueDateStr = o.DueDate?.ToString("yyyy-MM-dd") ?? "-",
                AmountStr = $"¥{o.TotalAmount:N2}",
                StatusText = o.Status == "confirmed" ? "已确认" : o.Status == "cancelled" ? "已取消" : "草稿"
            }).ToList();
        }
        RefreshList();
        void Refresh() { allOrders = DatabaseService.GetPurchaseOrders(); RefreshList(); }

        dpStart.SelectedDateChanged += (s, e) => RefreshList();
        dpEnd.SelectedDateChanged += (s, e) => RefreshList();
        cmbStatus.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        container.Children.Add(dg);

        // 导出按钮 - 导出选中采购单CSV
        btnExport.Click += (s, e) =>
        {
            if (dg.SelectedItem == null) { MessageBox.Show("请先选择一条采购单"); return; }
            dynamic sel = dg.SelectedItem;
            int orderId = (int)sel.Id;
            var order = allOrders.FirstOrDefault(o => o.Id == orderId);
            if (order == null) { MessageBox.Show("未找到该订单"); return; }
            ExportPurchaseOrderCsv(order);
        };

        // 新建按钮事件
        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新建采购单", 900, 680);
            var outerPanel = new DockPanel();

            // 底部按钮栏
            var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            // 附件上传
            string? poAttachmentPath = null;
            var txtPoAttachLabel = new TextBlock { Text = "", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), MaxWidth = 160 };
            bottomBtns.Children.Add(txtPoAttachLabel);
            bottomBtns.Children.Add(CreateWhiteButton("上传附件", (s4, e4) =>
            {
                var ofd = new OpenFileDialog { Filter = "所有文件|*.*|PDF文件|*.pdf|图片文件|*.jpg;*.png;*.bmp", Title = "选择附件" };
                if (ofd.ShowDialog() == true) { poAttachmentPath = ofd.FileName; txtPoAttachLabel.Text = System.IO.Path.GetFileName(ofd.FileName); }
            }));
            bottomBtns.Children.Add(CreateWhiteButton("清空", null));
            bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
            var btnSaveBill = CreatePrimaryButton("保存(Alt+S)", null);
            bottomBtns.Children.Add(btnSaveBill);
            bottomBar.Child = bottomBtns;
            DockPanel.SetDock(bottomBar, Dock.Bottom);
            outerPanel.Children.Add(bottomBar);

            var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainContent = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };

            // 头部信息区
            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            void AddHF(string label, UIElement ctrl, int r2, int c2, bool req = false)
            {
                var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
                var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
                if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) });
                lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
                sp.Children.Add(lp); sp.Children.Add(ctrl);
                Grid.SetRow(sp, r2); Grid.SetColumn(sp, c2); headerGrid.Children.Add(sp);
            }

            var cmbSup = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbSup.ItemsSource = DatabaseService.GetSuppliers().Select(x => x.Name).ToList();
            var cmbWh = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbWh.ItemsSource = DatabaseService.GetWarehouses().Select(x => x.Name).ToList();
            var dp = new DatePicker { SelectedDate = DateTime.Now, FontSize = 12, Height = 32 };
            var dpDue = new DatePicker { SelectedDate = DateTime.Now.AddDays(30), FontSize = 12, Height = 32 };
            var txtRemark = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };

            AddHF("供应商", cmbSup, 0, 0, true); AddHF("仓库", cmbWh, 0, 2); AddHF("单据日期", dp, 0, 4);
            AddHF("付款日期", dpDue, 1, 0); AddHF("备注", txtRemark, 1, 2);
            mainContent.Children.Add(headerGrid);

            // 商品明细区
            mainContent.Children.Add(new TextBlock { Text = "商品明细", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 4, 0, 8) });

            var products = DatabaseService.GetProducts().Where(p2 => p2.IsActive).ToList();
            var detailItems = new System.Collections.ObjectModel.ObservableCollection<dynamic>();
            var detailDg = new DataGrid { AutoGenerateColumns = false, MinHeight = 180, MaxHeight = 280, CanUserAddRows = false, FontSize = 13, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1) };
            detailDg.Columns.Add(new DataGridTextColumn { Header = "序号", Binding = new Binding("Seq"), Width = 60, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "商品名称", Binding = new Binding("ProductName"), Width = 160, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "规格", Binding = new Binding("Spec"), Width = 70, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "编号", Binding = new Binding("ProductCode"), Width = 90, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "单位", Binding = new Binding("Unit"), Width = 60, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "数量", Binding = new Binding("Quantity"), Width = 60 });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "单价", Binding = new Binding("Price"), Width = 80 });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "金额", Binding = new Binding("AmountStr"), Width = 90, IsReadOnly = true });
            detailDg.ItemsSource = detailItems;

            var addBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            var cmbAddProd = new ComboBox { IsEditable = true, Width = 240, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
            cmbAddProd.ItemsSource = products.Select(x => $"{x.Code} {x.Name}").ToList();
            var txtAddQty = new TextBox { Width = 60, Height = 32, Text = "1", FontSize = 13, Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(8, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            addBar.Children.Add(cmbAddProd); addBar.Children.Add(txtAddQty);

            var txtSubTotal = new TextBlock { Text = "¥0.00", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF)) };
            void RecalcTotal() { decimal total = 0; foreach (dynamic item in detailItems) total += (decimal)item.Amount; txtSubTotal.Text = $"¥{total:N2}"; }

            addBar.Children.Add(CreatePrimaryButton("添加", (s3, e3) =>
            {
                if (cmbAddProd.SelectedIndex < 0) { MessageBox.Show("请选择商品"); return; }
                var selProd = products[cmbAddProd.SelectedIndex];
                int qty = int.TryParse(txtAddQty.Text, out var q2) ? q2 : 1;
                detailItems.Add(new { Seq = detailItems.Count + 1, selProd.Id, ProductCode = selProd.Code, ProductName = selProd.Name, Spec = selProd.Spec ?? "--", selProd.Unit, Quantity = qty, Price = selProd.CostPrice, Amount = qty * selProd.CostPrice, AmountStr = $"¥{qty * selProd.CostPrice:N2}" });
                RecalcTotal();
            }));
            addBar.Children.Add(CreateDangerButton("删除行", (s3, e3) => { if (detailDg.SelectedIndex >= 0) { detailItems.RemoveAt(detailDg.SelectedIndex); RecalcTotal(); } }));
            mainContent.Children.Add(addBar);
            mainContent.Children.Add(detailDg);

            // 汇总区
            var summaryBorder = new Border { Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xFA)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 12, 0, 0) };
            var summaryGrid = new Grid(); summaryGrid.ColumnDefinitions.Add(new ColumnDefinition()); summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            var summaryLeft = new StackPanel();
            var discRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            discRow.Children.Add(new TextBlock { Text = "折扣(%): ", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center });
            var txtDisc = new TextBox { Width = 60, Height = 28, Text = "100", FontSize = 12, Padding = new Thickness(6, 0, 6, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            discRow.Children.Add(txtDisc);
            var payRow = new StackPanel { Orientation = Orientation.Horizontal };
            payRow.Children.Add(new TextBlock { Text = "支付方式: ", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center });
            var cmbPay = new ComboBox { Width = 100, Height = 28, FontSize = 12, SelectedIndex = 0 };
            cmbPay.Items.Add("现金"); cmbPay.Items.Add("银行转账"); cmbPay.Items.Add("赊账");
            payRow.Children.Add(cmbPay);
            summaryLeft.Children.Add(discRow); summaryLeft.Children.Add(payRow);
            Grid.SetColumn(summaryLeft, 0); summaryGrid.Children.Add(summaryLeft);
            var summaryRight = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            summaryRight.Children.Add(new TextBlock { Text = "本单应付", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), HorizontalAlignment = HorizontalAlignment.Right });
            summaryRight.Children.Add(txtSubTotal);
            Grid.SetColumn(summaryRight, 1); summaryGrid.Children.Add(summaryRight);
            summaryBorder.Child = summaryGrid;
            mainContent.Children.Add(summaryBorder);

            // 保存逻辑
            btnSaveBill.Click += (s3, e3) =>
            {
                try
                {
                    if (string.IsNullOrEmpty(cmbSup.Text)) { MessageBox.Show("请选择供应商"); return; }
                    if (detailItems.Count == 0) { MessageBox.Show("请至少添加一个商品"); return; }
                    var order = new PurchaseOrder
                    {
                        OrderNo = "PO" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                        SupplierName = cmbSup.Text, WarehouseName = cmbWh.Text,
                        OrderDate = dp.SelectedDate ?? DateTime.Now, DueDate = dpDue.SelectedDate,
                        DiscountRate = decimal.TryParse(txtDisc.Text, out var dr) ? dr : 100,
                        Status = "confirmed", Remark = txtRemark.Text,
                        CreatedBy = _currentUser!.Id, CreatedByName = _currentUser.RealName,
                        AttachmentPath = poAttachmentPath
                    };
                    int whId = DatabaseService.GetWarehouses().FirstOrDefault(w => w.Name == cmbWh.Text)?.Id ?? 1;
                    foreach (dynamic item in detailItems)
                    {
                        order.Details.Add(new PurchaseDetail { ProductId = item.Id, ProductName = item.ProductName, ProductCode = item.ProductCode, Unit = item.Unit, Quantity = item.Quantity, Price = item.Price, Amount = item.Amount });
                        DatabaseService.UpdateInventory(item.Id, whId, item.Quantity, item.Price);
                    }
                    order.TotalAmount = order.Details.Sum(d => d.Amount) * (order.DiscountRate / 100);
                    order.Id = DatabaseService.SavePurchaseOrder(order);
                    DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "创建采购单", order.OrderNo);
                    dialog.Close(); Refresh();
                }
                catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
            };
            scrollInner.Content = mainContent;
            outerPanel.Children.Add(scrollInner);
            SetDialogContent(dialog, outerPanel);
            dialog.ShowDialog();
        };

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 采购退货 ====================
    /// <summary>显示采购退货单列表页面</summary>
    private void ShowPurchaseReturns()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("采购退货", "↩️"));

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal };
        var dpStart = new DatePicker { Width = 130, FontSize = 12, Height = 30 };
        var dpEnd = new DatePicker { Width = 130, FontSize = 12, Height = 30, Margin = new Thickness(8, 0, 0, 0) };
        var cmbStatus = new ComboBox { Width = 100, Height = 30, FontSize = 12, Margin = new Thickness(12, 0, 0, 0), SelectedIndex = 0, VerticalContentAlignment = VerticalAlignment.Center };
        cmbStatus.Items.Add("全部状态"); cmbStatus.Items.Add("已确认"); cmbStatus.Items.Add("已取消");
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), Text = "搜索单号/供应商", Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索单号/供应商") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索单号/供应商"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)); } };
        var btnNew = CreatePrimaryButton("+ 新建退货单", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(new TextBlock { Text = "日期:", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
        filterRow.Children.Add(dpStart); filterRow.Children.Add(dpEnd);
        filterRow.Children.Add(cmbStatus); filterRow.Children.Add(txtSearch); filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        // 数据表格
        var dg = CreateDataGrid(new[] { "单号", "供应商", "仓库", "日期", "金额", "状态" }, new[] { "OrderNo", "SupplierName", "WarehouseName", "OrderDateStr", "AmountStr", "StatusText" }, new double[] { 150, 140, 120, 120, 110, 80 });

        var allOrders = DatabaseService.GetPurchaseReturnOrders();
        void RefreshList()
        {
            var list = allOrders.AsEnumerable();
            if (dpStart.SelectedDate.HasValue) list = list.Where(o => o.OrderDate >= dpStart.SelectedDate.Value);
            if (dpEnd.SelectedDate.HasValue) list = list.Where(o => o.OrderDate <= dpEnd.SelectedDate.Value.AddDays(1));
            if (cmbStatus.SelectedIndex == 1) list = list.Where(o => o.Status == "confirmed");
            else if (cmbStatus.SelectedIndex == 2) list = list.Where(o => o.Status == "cancelled");
            var kw = txtSearch.Text == "搜索单号/供应商" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(o => (o.OrderNo?.ToLower().Contains(kw) ?? false) || (o.SupplierName?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(o => new { o.Id, o.OrderNo, o.SupplierName, o.WarehouseName, OrderDateStr = o.OrderDate.ToString("yyyy-MM-dd"), AmountStr = $"¥{o.TotalAmount:N2}", StatusText = o.Status == "confirmed" ? "已确认" : "已取消" }).ToList();
        }
        RefreshList();
        void Refresh() { allOrders = DatabaseService.GetPurchaseReturnOrders(); RefreshList(); }

        dpStart.SelectedDateChanged += (s, e) => RefreshList();
        dpEnd.SelectedDateChanged += (s, e) => RefreshList();
        cmbStatus.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        container.Children.Add(dg);

        // 新建退货单对话框
        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新建采购退货单", 900, 680);
            var outerPanel = new DockPanel();

            // 底部按钮栏
            var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
            var btnSaveBill = CreatePrimaryButton("保存(Alt+S)", null);
            bottomBtns.Children.Add(btnSaveBill);
            bottomBar.Child = bottomBtns;
            DockPanel.SetDock(bottomBar, Dock.Bottom);
            outerPanel.Children.Add(bottomBar);

            var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainContent = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };

            // 头部信息区 - 3列布局
            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            void AddHF(string label, UIElement ctrl, int r2, int c2, bool req = false)
            {
                var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
                var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
                if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) });
                lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
                sp.Children.Add(lp); sp.Children.Add(ctrl);
                Grid.SetRow(sp, r2); Grid.SetColumn(sp, c2); headerGrid.Children.Add(sp);
            }

            var purchaseOrders = DatabaseService.GetPurchaseOrders();
            var cmbOrder = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbOrder.ItemsSource = purchaseOrders.Select(x => $"{x.OrderNo} ({x.SupplierName})").ToList();
            var cmbSup = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbSup.ItemsSource = DatabaseService.GetSuppliers().Select(x => x.Name).ToList();
            var cmbWh = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbWh.ItemsSource = DatabaseService.GetWarehouses().Select(x => x.Name).ToList();
            var dpBill = new DatePicker { SelectedDate = DateTime.Now, FontSize = 12, Height = 32 };
            var txtRemarkBill = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };

            cmbOrder.SelectionChanged += (s2, e2) => { if (cmbOrder.SelectedIndex >= 0 && cmbOrder.SelectedIndex < purchaseOrders.Count) { var po = purchaseOrders[cmbOrder.SelectedIndex]; cmbSup.Text = po.SupplierName; cmbWh.Text = po.WarehouseName; } };

            AddHF("关联采购单", cmbOrder, 0, 0); AddHF("供应商", cmbSup, 0, 2, true); AddHF("仓库", cmbWh, 0, 4);
            AddHF("退货日期", dpBill, 1, 0); AddHF("备注", txtRemarkBill, 1, 2);
            mainContent.Children.Add(headerGrid);

            // 商品明细区
            mainContent.Children.Add(new TextBlock { Text = "退货明细", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 4, 0, 8) });

            var products = DatabaseService.GetProducts().Where(p => p.IsActive).ToList();
            var detailItems = new System.Collections.ObjectModel.ObservableCollection<dynamic>();
            var detailDg = new DataGrid { AutoGenerateColumns = false, MinHeight = 180, MaxHeight = 280, CanUserAddRows = false, FontSize = 13, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1) };
            detailDg.Columns.Add(new DataGridTextColumn { Header = "序号", Binding = new Binding("Seq"), Width = 60, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "商品名称", Binding = new Binding("ProductName"), Width = 160, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "编号", Binding = new Binding("ProductCode"), Width = 90, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "单位", Binding = new Binding("Unit"), Width = 60, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "数量", Binding = new Binding("Quantity"), Width = 60 });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "单价", Binding = new Binding("Price"), Width = 80 });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "金额", Binding = new Binding("AmountStr"), Width = 90, IsReadOnly = true });
            detailDg.ItemsSource = detailItems;

            var txtSubTotal = new TextBlock { Text = "¥0.00", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF)) };
            void RecalcTotal() { decimal total = 0; foreach (dynamic item in detailItems) total += (decimal)item.Amount; txtSubTotal.Text = $"¥{total:N2}"; }

            var addBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            var cmbAddProd = new ComboBox { IsEditable = true, Width = 240, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
            cmbAddProd.ItemsSource = products.Select(x => $"{x.Code} {x.Name}").ToList();
            var txtAddQty = new TextBox { Width = 60, Height = 32, Text = "1", FontSize = 13, Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(8, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            addBar.Children.Add(cmbAddProd); addBar.Children.Add(txtAddQty);
            addBar.Children.Add(CreatePrimaryButton("添加", (s3, e3) =>
            {
                if (cmbAddProd.SelectedIndex < 0) { MessageBox.Show("请选择商品"); return; }
                var selProd = products[cmbAddProd.SelectedIndex];
                int qty = int.TryParse(txtAddQty.Text, out var q2) ? q2 : 1;
                detailItems.Add(new { Seq = detailItems.Count + 1, selProd.Id, ProductCode = selProd.Code, ProductName = selProd.Name, selProd.Unit, Quantity = qty, Price = selProd.CostPrice, Amount = qty * selProd.CostPrice, AmountStr = $"¥{qty * selProd.CostPrice:N2}" });
                RecalcTotal();
            }));
            addBar.Children.Add(CreateDangerButton("删除行", (s3, e3) => { if (detailDg.SelectedIndex >= 0) { detailItems.RemoveAt(detailDg.SelectedIndex); RecalcTotal(); } }));
            mainContent.Children.Add(addBar);
            mainContent.Children.Add(detailDg);

            // 汇总区
            var summaryBorder = new Border { Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xFA)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 12, 0, 0) };
            var summaryGrid = new Grid(); summaryGrid.ColumnDefinitions.Add(new ColumnDefinition()); summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            var summaryLeft = new StackPanel();
            summaryLeft.Children.Add(new TextBlock { Text = "退货原因: 质量问题/数量不符/其他", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)) });
            Grid.SetColumn(summaryLeft, 0); summaryGrid.Children.Add(summaryLeft);
            var summaryRight = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            summaryRight.Children.Add(new TextBlock { Text = "退货总额", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), HorizontalAlignment = HorizontalAlignment.Right });
            summaryRight.Children.Add(txtSubTotal);
            Grid.SetColumn(summaryRight, 1); summaryGrid.Children.Add(summaryRight);
            summaryBorder.Child = summaryGrid;
            mainContent.Children.Add(summaryBorder);

            // 保存逻辑
            btnSaveBill.Click += (s3, e3) =>
            {
                try
                {
                    if (string.IsNullOrEmpty(cmbSup.Text)) { MessageBox.Show("请选择供应商"); return; }
                    if (detailItems.Count == 0) { MessageBox.Show("请至少添加一个退货商品"); return; }
                    var selIdx = cmbOrder.SelectedIndex >= 0 ? cmbOrder.SelectedIndex : -1;
                    var ret = new PurchaseReturnOrder { OrderNo = "PR" + DateTime.Now.ToString("yyyyMMddHHmmss"), PurchaseOrderId = selIdx >= 0 ? purchaseOrders[selIdx].Id : 0, PurchaseOrderNo = selIdx >= 0 ? purchaseOrders[selIdx].OrderNo : "", SupplierName = cmbSup.Text, WarehouseName = cmbWh.Text, OrderDate = dpBill.SelectedDate ?? DateTime.Now, Status = "confirmed", Remark = txtRemarkBill.Text, CreatedBy = _currentUser!.Id, CreatedByName = _currentUser.RealName };
                    int whId = DatabaseService.GetWarehouses().FirstOrDefault(w => w.Name == cmbWh.Text)?.Id ?? 1;
                    foreach (dynamic item in detailItems)
                    {
                        ret.Details.Add(new PurchaseReturnDetail { ProductId = item.Id, ProductName = item.ProductName, ProductCode = item.ProductCode, Unit = item.Unit, Quantity = item.Quantity, Price = item.Price, Amount = item.Amount });
                        DatabaseService.UpdateInventory(item.Id, whId, -item.Quantity, item.Price);
                    }
                    ret.TotalAmount = ret.Details.Sum(d => d.Amount);
                    DatabaseService.SavePurchaseReturnOrder(ret);
                    DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "创建采购退货单", ret.OrderNo);
                    dialog.Close(); Refresh();
                }
                catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
            };
            scrollInner.Content = mainContent;
            outerPanel.Children.Add(scrollInner);
            SetDialogContent(dialog, outerPanel);
            dialog.ShowDialog();
        };

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 销售订单 ====================
    /// <summary>显示销售订单列表页面</summary>
    private void ShowSalesOrders()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterGrid = new Grid();
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // 第一行：日期 + 状态 + 搜索
        var filterRow1 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        filterRow1.Children.Add(new TextBlock { Text = "日期:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var dpStart = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now.AddMonths(-1) };
        filterRow1.Children.Add(dpStart);
        filterRow1.Children.Add(new TextBlock { Text = "~", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) });
        var dpEnd = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now };
        filterRow1.Children.Add(dpEnd);
        filterRow1.Children.Add(new TextBlock { Text = "状态:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 6, 0) });
        var cmbStatus = new ComboBox { Width = 100, FontSize = 12, SelectedIndex = 0 };
        cmbStatus.Items.Add("全部"); cmbStatus.Items.Add("草稿"); cmbStatus.Items.Add("已确认"); cmbStatus.Items.Add("已取消");
        filterRow1.Children.Add(cmbStatus);
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索单号/客户", Margin = new Thickness(20, 0, 0, 0) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索单号/客户") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索单号/客户"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow1.Children.Add(txtSearch);
        Grid.SetRow(filterRow1, 0);
        filterGrid.Children.Add(filterRow1);

        // 第二行：操作按钮
        var filterRow2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var btnNew = CreatePrimaryButton("新建销售单", null);
        var btnExport = CreateWhiteButton("导出", null);
        filterRow2.Children.Add(btnNew);
        filterRow2.Children.Add(btnExport);
        Grid.SetRow(filterRow2, 1);
        filterGrid.Children.Add(filterRow2);
        filterCard.Child = filterGrid;
        container.Children.Add(filterCard);

        // 数据表格
        var dg = CreateDataGrid(new[] { "单号", "客户", "仓库", "日期", "收款日期", "金额", "折扣(%)", "状态" }, new[] { "OrderNo", "CustomerName", "WarehouseName", "OrderDateStr", "DueDateStr", "AmountStr", "DiscountRate", "StatusText" }, new double[] { 140, 120, 100, 100, 100, 100, 70, 80 });

        var allOrders = DatabaseService.GetSalesOrders();
        void RefreshList()
        {
            var list = allOrders.AsEnumerable();
            if (dpStart.SelectedDate.HasValue) list = list.Where(o => o.OrderDate >= dpStart.SelectedDate.Value);
            if (dpEnd.SelectedDate.HasValue) list = list.Where(o => o.OrderDate <= dpEnd.SelectedDate.Value.AddDays(1));
            var statusIdx = cmbStatus.SelectedIndex;
            if (statusIdx == 1) list = list.Where(o => o.Status == "draft");
            else if (statusIdx == 2) list = list.Where(o => o.Status == "confirmed");
            else if (statusIdx == 3) list = list.Where(o => o.Status == "cancelled");
            var kw = txtSearch.Text == "搜索单号/客户" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(o => (o.OrderNo?.ToLower().Contains(kw) ?? false) || (o.CustomerName?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(o => new {
                o.Id, o.OrderNo, o.CustomerName, o.WarehouseName, o.DiscountRate,
                OrderDateStr = o.OrderDate.ToString("yyyy-MM-dd"),
                DueDateStr = o.DueDate?.ToString("yyyy-MM-dd") ?? "-",
                AmountStr = $"¥{o.TotalAmount:N2}",
                StatusText = o.Status == "confirmed" ? "已确认" : o.Status == "cancelled" ? "已取消" : "草稿"
            }).ToList();
        }
        RefreshList();
        void Refresh() { allOrders = DatabaseService.GetSalesOrders(); RefreshList(); }

        dpStart.SelectedDateChanged += (s, e) => RefreshList();
        dpEnd.SelectedDateChanged += (s, e) => RefreshList();
        cmbStatus.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        container.Children.Add(dg);

        // 导出按钮 - 一键导出选中销售单为购销合同CSV
        btnExport.Click += (s, e) =>
        {
            if (dg.SelectedItem == null) { MessageBox.Show("请先选择一条销售单"); return; }
            dynamic sel = dg.SelectedItem;
            int orderId = (int)sel.Id;
            var order = allOrders.FirstOrDefault(o => o.Id == orderId);
            if (order == null) { MessageBox.Show("未找到该订单"); return; }
            ExportSalesContractCsv(order);
        };

        // 新建按钮事件
        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新建销售单", 900, 680);
            var outerPanel = new DockPanel();

            // ===== 底部按钮栏 =====
            var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            // 附件上传
            string? attachmentPath = null;
            var txtAttachLabel = new TextBlock { Text = "", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), MaxWidth = 160 };
            bottomBtns.Children.Add(txtAttachLabel);
            bottomBtns.Children.Add(CreateWhiteButton("上传附件", (s4, e4) =>
            {
                var ofd = new OpenFileDialog { Filter = "所有文件|*.*|PDF文件|*.pdf|图片文件|*.jpg;*.png;*.bmp", Title = "选择附件" };
                if (ofd.ShowDialog() == true) { attachmentPath = ofd.FileName; txtAttachLabel.Text = System.IO.Path.GetFileName(ofd.FileName); }
            }));
            bottomBtns.Children.Add(CreateWhiteButton("清空", null));
            bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
            var btnSaveBill = CreatePrimaryButton("保存(Alt+S)", null);
            bottomBtns.Children.Add(btnSaveBill);
            bottomBar.Child = bottomBtns;
            DockPanel.SetDock(bottomBar, Dock.Bottom);
            outerPanel.Children.Add(bottomBar);

            var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainContent = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };

            // ===== 头部信息区 =====
            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            void AddHF(string label, UIElement ctrl, int r2, int c2, bool req = false)
            {
                var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
                var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
                if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) });
                lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
                sp.Children.Add(lp); sp.Children.Add(ctrl);
                Grid.SetRow(sp, r2); Grid.SetColumn(sp, c2); headerGrid.Children.Add(sp);
            }

            var cmbCust = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbCust.ItemsSource = DatabaseService.GetCustomers().Select(x => x.Name).ToList();
            var cmbWh = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbWh.ItemsSource = DatabaseService.GetWarehouses().Select(x => x.Name).ToList();
            var dp = new DatePicker { SelectedDate = DateTime.Now, FontSize = 12, Height = 32 };
            var dpDue = new DatePicker { SelectedDate = DateTime.Now.AddDays(30), FontSize = 12, Height = 32 };
            var txtRemark = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };

            AddHF("客户", cmbCust, 0, 0, true); AddHF("仓库", cmbWh, 0, 2); AddHF("单据日期", dp, 0, 4);
            AddHF("收款日期", dpDue, 1, 0); AddHF("备注", txtRemark, 1, 2);
            mainContent.Children.Add(headerGrid);

            // ===== 商品明细区 =====
            mainContent.Children.Add(new TextBlock { Text = "商品明细", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 4, 0, 8) });

            var products = DatabaseService.GetProducts().Where(p2 => p2.IsActive).ToList();
            var detailItems = new System.Collections.ObjectModel.ObservableCollection<dynamic>();
            var detailDg = new DataGrid { AutoGenerateColumns = false, MinHeight = 180, MaxHeight = 280, CanUserAddRows = false, FontSize = 13, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1) };
            detailDg.Columns.Add(new DataGridTextColumn { Header = "序号", Binding = new Binding("Seq"), Width = 60, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "商品名称", Binding = new Binding("ProductName"), Width = 160, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "规格", Binding = new Binding("Spec"), Width = 70, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "编号", Binding = new Binding("ProductCode"), Width = 90, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "单位", Binding = new Binding("Unit"), Width = 60, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "数量", Binding = new Binding("Quantity"), Width = 60 });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "单价", Binding = new Binding("Price"), Width = 80 });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "金额", Binding = new Binding("AmountStr"), Width = 90, IsReadOnly = true });
            detailDg.ItemsSource = detailItems;

            // 添加商品栏
            var addBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            var cmbAddProd = new ComboBox { IsEditable = true, Width = 240, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
            cmbAddProd.ItemsSource = products.Select(x => $"{x.Code} {x.Name}").ToList();
            var txtAddQty = new TextBox { Width = 60, Height = 32, Text = "1", FontSize = 13, Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(8, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            addBar.Children.Add(cmbAddProd); addBar.Children.Add(txtAddQty);

            // 汇总文本
            var txtSubTotal = new TextBlock { Text = "¥0.00", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF)) };

            void RecalcTotal()
            {
                decimal total = 0; foreach (dynamic item in detailItems) total += (decimal)item.Amount;
                txtSubTotal.Text = $"¥{total:N2}";
            }

            var btnAddItem = CreatePrimaryButton("添加", (s3, e3) =>
            {
                if (cmbAddProd.SelectedIndex < 0) { MessageBox.Show("请选择商品"); return; }
                var selProd = products[cmbAddProd.SelectedIndex];
                int qty = int.TryParse(txtAddQty.Text, out var q2) ? q2 : 1;
                detailItems.Add(new { Seq = detailItems.Count + 1, selProd.Id, ProductCode = selProd.Code, ProductName = selProd.Name, Spec = selProd.Spec ?? "--", selProd.Unit, Quantity = qty, Price = selProd.SalePrice, Amount = qty * selProd.SalePrice, AmountStr = $"¥{qty * selProd.SalePrice:N2}", CostPrice = selProd.CostPrice });
                RecalcTotal();
            });
            addBar.Children.Add(btnAddItem);
            var btnDelItem = CreateDangerButton("删除行", (s3, e3) =>
            {
                if (detailDg.SelectedIndex >= 0) { detailItems.RemoveAt(detailDg.SelectedIndex); RecalcTotal(); }
            });
            addBar.Children.Add(btnDelItem);
            mainContent.Children.Add(addBar);
            mainContent.Children.Add(detailDg);

            // ===== 汇总区 =====
            var summaryBorder = new Border { Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xFA)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 12, 0, 0) };
            var summaryGrid = new Grid();
            summaryGrid.ColumnDefinitions.Add(new ColumnDefinition());
            summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });

            var summaryLeft = new StackPanel();
            var discRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            discRow.Children.Add(new TextBlock { Text = "折扣(%): ", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center });
            var txtDisc = new TextBox { Width = 60, Height = 28, Text = "100", FontSize = 12, Padding = new Thickness(6, 0, 6, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            discRow.Children.Add(txtDisc);
            var payRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            payRow.Children.Add(new TextBlock { Text = "支付方式: ", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center });
            var cmbPay = new ComboBox { Width = 100, Height = 28, FontSize = 12, SelectedIndex = 0 };
            cmbPay.Items.Add("现金"); cmbPay.Items.Add("微信"); cmbPay.Items.Add("支付宝"); cmbPay.Items.Add("银行转账"); cmbPay.Items.Add("赊账");
            payRow.Children.Add(cmbPay);
            summaryLeft.Children.Add(discRow); summaryLeft.Children.Add(payRow);
            Grid.SetColumn(summaryLeft, 0); summaryGrid.Children.Add(summaryLeft);

            var summaryRight = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            summaryRight.Children.Add(new TextBlock { Text = "本单应收", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), HorizontalAlignment = HorizontalAlignment.Right });
            summaryRight.Children.Add(txtSubTotal);
            Grid.SetColumn(summaryRight, 1); summaryGrid.Children.Add(summaryRight);
            summaryBorder.Child = summaryGrid;
            mainContent.Children.Add(summaryBorder);

            // ===== 保存逻辑 =====
            btnSaveBill.Click += (s3, e3) =>
            {
                try
                {
                    if (string.IsNullOrEmpty(cmbCust.Text)) { MessageBox.Show("请选择客户"); return; }
                    if (detailItems.Count == 0) { MessageBox.Show("请至少添加一个商品"); return; }
                    var order = new SalesOrder
                    {
                        OrderNo = "SO" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                        CustomerName = cmbCust.Text, WarehouseName = cmbWh.Text,
                        OrderDate = dp.SelectedDate ?? DateTime.Now, DueDate = dpDue.SelectedDate,
                        DiscountRate = decimal.TryParse(txtDisc.Text, out var dr) ? dr : 100,
                        Status = "confirmed", Remark = txtRemark.Text,
                        CreatedBy = _currentUser!.Id, CreatedByName = _currentUser.RealName,
                        AttachmentPath = attachmentPath
                    };
                    int whId = DatabaseService.GetWarehouses().FirstOrDefault(w => w.Name == cmbWh.Text)?.Id ?? 1;
                    foreach (dynamic item in detailItems)
                    {
                        order.Details.Add(new SalesDetail { ProductId = item.Id, ProductName = item.ProductName, ProductCode = item.ProductCode, Unit = item.Unit, Quantity = item.Quantity, Price = item.Price, Amount = item.Amount, CostPrice = item.CostPrice });
                        DatabaseService.UpdateInventory(item.Id, whId, -item.Quantity, item.CostPrice);
                    }
                    order.TotalAmount = order.Details.Sum(d => d.Amount) * (order.DiscountRate / 100);
                    order.Id = DatabaseService.SaveSalesOrder(order);
                    DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "创建销售单", order.OrderNo);
                    dialog.Close(); Refresh();
                    // 保存后询问是否导出合同
                    if (MessageBox.Show("销售单已保存，是否导出购销合同CSV？", "导出合同", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                        ExportSalesContractCsv(order);
                }
                catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
            };
            scrollInner.Content = mainContent;
            outerPanel.Children.Add(scrollInner);
            SetDialogContent(dialog, outerPanel);
            dialog.ShowDialog();
        };

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 销售退货 ====================
    /// <summary>显示销售退货单列表页面</summary>
    private void ShowSalesReturns()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("销售退货", "↩️"));

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal };
        var dpStart = new DatePicker { Width = 130, FontSize = 12, Height = 30 };
        var dpEnd = new DatePicker { Width = 130, FontSize = 12, Height = 30, Margin = new Thickness(8, 0, 0, 0) };
        var cmbStatus = new ComboBox { Width = 100, Height = 30, FontSize = 12, Margin = new Thickness(12, 0, 0, 0), SelectedIndex = 0, VerticalContentAlignment = VerticalAlignment.Center };
        cmbStatus.Items.Add("全部状态"); cmbStatus.Items.Add("已确认"); cmbStatus.Items.Add("已取消");
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), Text = "搜索单号/客户", Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索单号/客户") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索单号/客户"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)); } };
        var btnNew = CreatePrimaryButton("+ 新建退货单", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(new TextBlock { Text = "日期:", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
        filterRow.Children.Add(dpStart); filterRow.Children.Add(dpEnd);
        filterRow.Children.Add(cmbStatus); filterRow.Children.Add(txtSearch); filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        // 数据表格
        var dg = CreateDataGrid(new[] { "单号", "客户", "仓库", "日期", "金额", "状态" }, new[] { "OrderNo", "CustomerName", "WarehouseName", "OrderDateStr", "AmountStr", "StatusText" }, new double[] { 150, 140, 120, 120, 110, 80 });

        var allOrders = DatabaseService.GetSalesReturnOrders();
        void RefreshList()
        {
            var list = allOrders.AsEnumerable();
            if (dpStart.SelectedDate.HasValue) list = list.Where(o => o.OrderDate >= dpStart.SelectedDate.Value);
            if (dpEnd.SelectedDate.HasValue) list = list.Where(o => o.OrderDate <= dpEnd.SelectedDate.Value.AddDays(1));
            if (cmbStatus.SelectedIndex == 1) list = list.Where(o => o.Status == "confirmed");
            else if (cmbStatus.SelectedIndex == 2) list = list.Where(o => o.Status == "cancelled");
            var kw = txtSearch.Text == "搜索单号/客户" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(o => (o.OrderNo?.ToLower().Contains(kw) ?? false) || (o.CustomerName?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(o => new { o.Id, o.OrderNo, o.CustomerName, o.WarehouseName, OrderDateStr = o.OrderDate.ToString("yyyy-MM-dd"), AmountStr = $"¥{o.TotalAmount:N2}", StatusText = o.Status == "confirmed" ? "已确认" : "已取消" }).ToList();
        }
        RefreshList();
        void Refresh() { allOrders = DatabaseService.GetSalesReturnOrders(); RefreshList(); }

        dpStart.SelectedDateChanged += (s, e) => RefreshList();
        dpEnd.SelectedDateChanged += (s, e) => RefreshList();
        cmbStatus.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        container.Children.Add(dg);

        // 新建退货单对话框
        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新建销售退货单", 900, 680);
            var outerPanel = new DockPanel();

            // 底部按钮栏
            var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
            var btnSaveBill = CreatePrimaryButton("保存(Alt+S)", null);
            bottomBtns.Children.Add(btnSaveBill);
            bottomBar.Child = bottomBtns;
            DockPanel.SetDock(bottomBar, Dock.Bottom);
            outerPanel.Children.Add(bottomBar);

            var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainContent = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };

            // 头部信息区 - 3列布局
            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            void AddHF(string label, UIElement ctrl, int r2, int c2, bool req = false)
            {
                var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
                var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
                if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) });
                lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
                sp.Children.Add(lp); sp.Children.Add(ctrl);
                Grid.SetRow(sp, r2); Grid.SetColumn(sp, c2); headerGrid.Children.Add(sp);
            }

            var salesOrders = DatabaseService.GetSalesOrders();
            var cmbOrder = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbOrder.ItemsSource = salesOrders.Select(x => $"{x.OrderNo} ({x.CustomerName})").ToList();
            var cmbCust = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbCust.ItemsSource = DatabaseService.GetCustomers().Select(x => x.Name).ToList();
            var cmbWh = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbWh.ItemsSource = DatabaseService.GetWarehouses().Select(x => x.Name).ToList();
            var dpBill = new DatePicker { SelectedDate = DateTime.Now, FontSize = 12, Height = 32 };
            var txtRemarkBill = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };

            cmbOrder.SelectionChanged += (s2, e2) => { if (cmbOrder.SelectedIndex >= 0 && cmbOrder.SelectedIndex < salesOrders.Count) { var so = salesOrders[cmbOrder.SelectedIndex]; cmbCust.Text = so.CustomerName; cmbWh.Text = so.WarehouseName; } };

            AddHF("关联销售单", cmbOrder, 0, 0); AddHF("客户", cmbCust, 0, 2, true); AddHF("仓库", cmbWh, 0, 4);
            AddHF("退货日期", dpBill, 1, 0); AddHF("备注", txtRemarkBill, 1, 2);
            mainContent.Children.Add(headerGrid);

            // 商品明细区
            mainContent.Children.Add(new TextBlock { Text = "退货明细", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 4, 0, 8) });

            var products = DatabaseService.GetProducts().Where(p => p.IsActive).ToList();
            var detailItems = new System.Collections.ObjectModel.ObservableCollection<dynamic>();
            var detailDg = new DataGrid { AutoGenerateColumns = false, MinHeight = 180, MaxHeight = 280, CanUserAddRows = false, FontSize = 13, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1) };
            detailDg.Columns.Add(new DataGridTextColumn { Header = "序号", Binding = new Binding("Seq"), Width = 60, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "商品名称", Binding = new Binding("ProductName"), Width = 160, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "编号", Binding = new Binding("ProductCode"), Width = 90, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "单位", Binding = new Binding("Unit"), Width = 60, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "数量", Binding = new Binding("Quantity"), Width = 60 });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "单价", Binding = new Binding("Price"), Width = 80 });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "金额", Binding = new Binding("AmountStr"), Width = 90, IsReadOnly = true });
            detailDg.ItemsSource = detailItems;

            var txtSubTotal = new TextBlock { Text = "¥0.00", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF)) };
            void RecalcTotal() { decimal total = 0; foreach (dynamic item in detailItems) total += (decimal)item.Amount; txtSubTotal.Text = $"¥{total:N2}"; }

            var addBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            var cmbAddProd = new ComboBox { IsEditable = true, Width = 240, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
            cmbAddProd.ItemsSource = products.Select(x => $"{x.Code} {x.Name}").ToList();
            var txtAddQty = new TextBox { Width = 60, Height = 32, Text = "1", FontSize = 13, Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(8, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            addBar.Children.Add(cmbAddProd); addBar.Children.Add(txtAddQty);
            addBar.Children.Add(CreatePrimaryButton("添加", (s3, e3) =>
            {
                if (cmbAddProd.SelectedIndex < 0) { MessageBox.Show("请选择商品"); return; }
                var selProd = products[cmbAddProd.SelectedIndex];
                int qty = int.TryParse(txtAddQty.Text, out var q2) ? q2 : 1;
                detailItems.Add(new { Seq = detailItems.Count + 1, selProd.Id, ProductCode = selProd.Code, ProductName = selProd.Name, selProd.Unit, Quantity = qty, Price = selProd.SalePrice, Amount = qty * selProd.SalePrice, AmountStr = $"¥{qty * selProd.SalePrice:N2}" });
                RecalcTotal();
            }));
            addBar.Children.Add(CreateDangerButton("删除行", (s3, e3) => { if (detailDg.SelectedIndex >= 0) { detailItems.RemoveAt(detailDg.SelectedIndex); RecalcTotal(); } }));
            mainContent.Children.Add(addBar);
            mainContent.Children.Add(detailDg);

            // 汇总区
            var summaryBorder = new Border { Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xFA)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 12, 0, 0) };
            var summaryGrid = new Grid(); summaryGrid.ColumnDefinitions.Add(new ColumnDefinition()); summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            var summaryLeft = new StackPanel();
            summaryLeft.Children.Add(new TextBlock { Text = "退货原因: 质量问题/客户退换/其他", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)) });
            Grid.SetColumn(summaryLeft, 0); summaryGrid.Children.Add(summaryLeft);
            var summaryRight = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            summaryRight.Children.Add(new TextBlock { Text = "退货总额", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), HorizontalAlignment = HorizontalAlignment.Right });
            summaryRight.Children.Add(txtSubTotal);
            Grid.SetColumn(summaryRight, 1); summaryGrid.Children.Add(summaryRight);
            summaryBorder.Child = summaryGrid;
            mainContent.Children.Add(summaryBorder);

            // 保存逻辑
            btnSaveBill.Click += (s3, e3) =>
            {
                try
                {
                    if (string.IsNullOrEmpty(cmbCust.Text)) { MessageBox.Show("请选择客户"); return; }
                    if (detailItems.Count == 0) { MessageBox.Show("请至少添加一个退货商品"); return; }
                    var selIdx = cmbOrder.SelectedIndex >= 0 ? cmbOrder.SelectedIndex : -1;
                    var ret = new SalesReturnOrder { OrderNo = "SR" + DateTime.Now.ToString("yyyyMMddHHmmss"), SalesOrderId = selIdx >= 0 ? salesOrders[selIdx].Id : 0, SalesOrderNo = selIdx >= 0 ? salesOrders[selIdx].OrderNo : "", CustomerName = cmbCust.Text, WarehouseName = cmbWh.Text, OrderDate = dpBill.SelectedDate ?? DateTime.Now, Status = "confirmed", Remark = txtRemarkBill.Text, CreatedBy = _currentUser!.Id, CreatedByName = _currentUser.RealName };
                    int whId = DatabaseService.GetWarehouses().FirstOrDefault(w => w.Name == cmbWh.Text)?.Id ?? 1;
                    foreach (dynamic item in detailItems)
                    {
                        ret.Details.Add(new SalesReturnDetail { ProductId = item.Id, ProductName = item.ProductName, ProductCode = item.ProductCode, Unit = item.Unit, Quantity = item.Quantity, Price = item.Price, Amount = item.Amount });
                        DatabaseService.UpdateInventory(item.Id, whId, item.Quantity, item.Price);
                    }
                    ret.TotalAmount = ret.Details.Sum(d => d.Amount);
                    DatabaseService.SaveSalesReturnOrder(ret);
                    DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "创建销售退货单", ret.OrderNo);
                    dialog.Close(); Refresh();
                }
                catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
            };
            scrollInner.Content = mainContent;
            outerPanel.Children.Add(scrollInner);
            SetDialogContent(dialog, outerPanel);
            dialog.ShowDialog();
        };

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 库存查询 ====================
    /// <summary>显示库存查询页面</summary>
    private void ShowInventory()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        var allInventory = DatabaseService.GetInventory();
        var products = DatabaseService.GetProducts();

        // 数据概览卡片区
        var overviewPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        var totalSku = allInventory.Select(i => i.ProductId).Distinct().Count();
        var totalQty = allInventory.Sum(i => i.Quantity);
        var totalValue = allInventory.Sum(i => i.TotalValue);
        var lowStockCount = allInventory.Count(i => { var p = products.FirstOrDefault(pp => pp.Id == i.ProductId); return p != null && i.Quantity <= p.MinStock; });

        void AddOverviewCard(string title, string value, string color)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 12, 0), MinWidth = 160 };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(new TextBlock { Text = value, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!, Margin = new Thickness(0, 4, 0, 0) });
            card.Child = sp;
            overviewPanel.Children.Add(card);
        }
        AddOverviewCard("SKU总数", totalSku.ToString(), "#333333");
        AddOverviewCard("库存总量", totalQty.ToString("N0"), "#00BFBF");
        AddOverviewCard("库存总值", $"¥{totalValue:N2}", "#333333");
        AddOverviewCard("低库存预警", lowStockCount.ToString(), lowStockCount > 0 ? "#E74C3C" : "#52C41A");
        container.Children.Add(overviewPanel);

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        filterRow.Children.Add(new TextBlock { Text = "仓库:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var cmbWarehouse = new ComboBox { Width = 110, FontSize = 12, SelectedIndex = 0 };
        cmbWarehouse.Items.Add("全部");
        foreach (var wh in DatabaseService.GetWarehouses()) cmbWarehouse.Items.Add(wh.Name);
        filterRow.Children.Add(cmbWarehouse);

        filterRow.Children.Add(new TextBlock { Text = "分类:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 6, 0) });
        var cmbCategory = new ComboBox { Width = 110, FontSize = 12, SelectedIndex = 0 };
        cmbCategory.Items.Add("全部");
        foreach (var cat in products.Select(p => p.CategoryName).Where(c => !string.IsNullOrEmpty(c)).Distinct()) cmbCategory.Items.Add(cat);
        filterRow.Children.Add(cmbCategory);

        var chkLowStock = new CheckBox { Content = "仅显示低库存", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
        filterRow.Children.Add(chkLowStock);

        var txtSearch = new TextBox { Width = 160, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索商品名称/编码", Margin = new Thickness(16, 0, 0, 0) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索商品名称/编码") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索商品名称/编码"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow.Children.Add(txtSearch);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        // 数据表格
        var dg = CreateDataGrid(new[] { "商品名称", "编码", "仓库", "单位", "数量", "均价", "总值", "状态" }, new[] { "ProductName", "ProductCode", "WarehouseName", "Unit", "Quantity", "AvgCostStr", "TotalValueStr", "StockStatus" }, new double[] { 150, 110, 100, 60, 80, 90, 100, 80 });

        void RefreshList()
        {
            var list = allInventory.AsEnumerable();
            var selWh = cmbWarehouse.SelectedItem?.ToString();
            if (!string.IsNullOrEmpty(selWh) && selWh != "全部") list = list.Where(i => i.WarehouseName == selWh);
            var selCat = cmbCategory.SelectedItem?.ToString();
            if (!string.IsNullOrEmpty(selCat) && selCat != "全部") list = list.Where(i => { var p = products.FirstOrDefault(pp => pp.Id == i.ProductId); return p != null && p.CategoryName == selCat; });
            if (chkLowStock.IsChecked == true) list = list.Where(i => { var p = products.FirstOrDefault(pp => pp.Id == i.ProductId); return p != null && i.Quantity <= p.MinStock; });
            var kw = txtSearch.Text == "搜索商品名称/编码" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(i => (i.ProductName?.ToLower().Contains(kw) ?? false) || (i.ProductCode?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(i =>
            {
                var p = products.FirstOrDefault(pp => pp.Id == i.ProductId);
                var isLow = p != null && i.Quantity <= p.MinStock;
                return new { i.ProductName, i.ProductCode, i.WarehouseName, i.Unit, i.Quantity, AvgCostStr = $"¥{i.AvgCost:N2}", TotalValueStr = $"¥{i.TotalValue:N2}", StockStatus = isLow ? "低库存" : "正常" };
            }).ToList();
        }
        RefreshList();

        cmbWarehouse.SelectionChanged += (s, e) => RefreshList();
        cmbCategory.SelectionChanged += (s, e) => RefreshList();
        chkLowStock.Checked += (s, e) => RefreshList();
        chkLowStock.Unchecked += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        container.Children.Add(dg);
        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 库存盘点 ====================
    /// <summary>显示库存盘点单列表页面</summary>
    private void ShowInventoryChecks()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("库存盘点", "🔍"));

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal };
        var dpStart = new DatePicker { Width = 130, FontSize = 12, Height = 30 };
        var dpEnd = new DatePicker { Width = 130, FontSize = 12, Height = 30, Margin = new Thickness(8, 0, 0, 0) };
        var cmbWh = new ComboBox { Width = 120, Height = 30, FontSize = 12, Margin = new Thickness(12, 0, 0, 0), SelectedIndex = 0, VerticalContentAlignment = VerticalAlignment.Center };
        cmbWh.Items.Add("全部仓库");
        foreach (var w in DatabaseService.GetWarehouses()) cmbWh.Items.Add(w.Name);
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), Text = "搜索单号", Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索单号") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索单号"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)); } };
        var btnNew = CreatePrimaryButton("+ 新建盘点", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(new TextBlock { Text = "日期:", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
        filterRow.Children.Add(dpStart); filterRow.Children.Add(dpEnd);
        filterRow.Children.Add(cmbWh); filterRow.Children.Add(txtSearch); filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        // 数据表格
        var dg = CreateDataGrid(new[] { "单号", "仓库", "盘点日期", "状态", "盘点数量", "差异数量" }, new[] { "OrderNo", "WarehouseName", "CheckDateStr", "StatusText", "TotalQty", "DiffQty" }, new double[] { 160, 120, 120, 80, 90, 90 });

        var allChecks = DatabaseService.GetInventoryChecks();
        void RefreshList()
        {
            var list = allChecks.AsEnumerable();
            if (dpStart.SelectedDate.HasValue) list = list.Where(c => c.CheckDate >= dpStart.SelectedDate.Value);
            if (dpEnd.SelectedDate.HasValue) list = list.Where(c => c.CheckDate <= dpEnd.SelectedDate.Value.AddDays(1));
            if (cmbWh.SelectedIndex > 0) list = list.Where(c => c.WarehouseName == cmbWh.SelectedItem.ToString());
            var kw = txtSearch.Text == "搜索单号" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(c => c.OrderNo?.ToLower().Contains(kw) ?? false);
            dg.ItemsSource = list.Select(c => new { c.Id, c.OrderNo, c.WarehouseName, CheckDateStr = c.CheckDate.ToString("yyyy-MM-dd"), StatusText = c.Status == "completed" ? "已完成" : "进行中", TotalQty = c.Details.Sum(d => d.ActualQuantity), DiffQty = c.Details.Sum(d => d.ActualQuantity - d.SysQuantity) }).ToList();
        }
        RefreshList();
        void Refresh() { allChecks = DatabaseService.GetInventoryChecks(); RefreshList(); }

        dpStart.SelectedDateChanged += (s, e) => RefreshList();
        dpEnd.SelectedDateChanged += (s, e) => RefreshList();
        cmbWh.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        container.Children.Add(dg);

        // 新建盘点对话框
        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新建库存盘点", 800, 620);
            var outerPanel = new DockPanel();

            // 底部按钮栏
            var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
            var btnSave = CreatePrimaryButton("保存盘点", null);
            bottomBtns.Children.Add(btnSave);
            bottomBar.Child = bottomBtns;
            DockPanel.SetDock(bottomBar, Dock.Bottom);
            outerPanel.Children.Add(bottomBar);

            var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainContent = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };

            // 头部区
            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var cmbWhBill = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; cmbWhBill.ItemsSource = DatabaseService.GetWarehouses().Select(x => x.Name).ToList();
            var dpCheck = new DatePicker { SelectedDate = DateTime.Now, FontSize = 12, Height = 32 };

            var sp1 = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            var lp1 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            lp1.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) });
            lp1.Children.Add(new TextBlock { Text = "盘点仓库", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp1.Children.Add(lp1); sp1.Children.Add(cmbWhBill);
            Grid.SetRow(sp1, 0); Grid.SetColumn(sp1, 0); headerGrid.Children.Add(sp1);

            var sp2 = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            sp2.Children.Add(new TextBlock { Text = "盘点日期", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), Margin = new Thickness(0, 0, 0, 4) });
            sp2.Children.Add(dpCheck);
            Grid.SetRow(sp2, 0); Grid.SetColumn(sp2, 2); headerGrid.Children.Add(sp2);
            mainContent.Children.Add(headerGrid);

            // 盘点明细
            mainContent.Children.Add(new TextBlock { Text = "盘点明细", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 4, 0, 8) });

            var products = DatabaseService.GetProducts().Where(p => p.IsActive).ToList();
            var checkItems = new System.Collections.ObjectModel.ObservableCollection<dynamic>();
            var detailDg = new DataGrid { AutoGenerateColumns = false, MinHeight = 200, MaxHeight = 320, CanUserAddRows = false, FontSize = 13, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1) };
            detailDg.Columns.Add(new DataGridTextColumn { Header = "序号", Binding = new Binding("Seq"), Width = 60, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "商品名称", Binding = new Binding("ProductName"), Width = 150, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "编号", Binding = new Binding("ProductCode"), Width = 90, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "单位", Binding = new Binding("Unit"), Width = 60, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "系统数量", Binding = new Binding("SystemQty"), Width = 80, IsReadOnly = true });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "实盘数量", Binding = new Binding("ActualQty"), Width = 80 });
            detailDg.Columns.Add(new DataGridTextColumn { Header = "差异", Binding = new Binding("DiffQty"), Width = 70, IsReadOnly = true });
            detailDg.ItemsSource = checkItems;

            var addBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            var cmbAddProd = new ComboBox { IsEditable = true, Width = 240, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
            cmbAddProd.ItemsSource = products.Select(x => $"{x.Code} {x.Name}").ToList();
            var txtActQty = new TextBox { Width = 70, Height = 32, Text = "0", FontSize = 13, Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(8, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            addBar.Children.Add(cmbAddProd); addBar.Children.Add(txtActQty);
            addBar.Children.Add(CreatePrimaryButton("添加", (s3, e3) =>
            {
                if (cmbAddProd.SelectedIndex < 0) { MessageBox.Show("请选择商品"); return; }
                var selProd = products[cmbAddProd.SelectedIndex];
                int actQty = int.TryParse(txtActQty.Text, out var aq) ? aq : 0;
                int sysQty = DatabaseService.GetInventory().Where(inv => inv.ProductId == selProd.Id).Sum(inv => inv.Quantity);
                checkItems.Add(new { Seq = checkItems.Count + 1, selProd.Id, ProductCode = selProd.Code, ProductName = selProd.Name, selProd.Unit, SystemQty = sysQty, ActualQty = actQty, DiffQty = actQty - sysQty });
            }));
            addBar.Children.Add(CreateDangerButton("删除行", (s3, e3) => { if (detailDg.SelectedIndex >= 0) checkItems.RemoveAt(detailDg.SelectedIndex); }));
            mainContent.Children.Add(addBar);
            mainContent.Children.Add(detailDg);

            // 保存逻辑
            btnSave.Click += (s3, e3) =>
            {
                try
                {
                    if (string.IsNullOrEmpty(cmbWhBill.Text)) { MessageBox.Show("请选择仓库"); return; }
                    if (checkItems.Count == 0) { MessageBox.Show("请至少添加一个盘点商品"); return; }
                    var check = new InventoryCheck { OrderNo = "IC" + DateTime.Now.ToString("yyyyMMddHHmmss"), WarehouseName = cmbWhBill.Text, CheckDate = dpCheck.SelectedDate ?? DateTime.Now, Status = "completed", CreatedBy = _currentUser!.Id, CreatedByName = _currentUser.RealName };
                    foreach (dynamic item in checkItems)
                    {
                        int sysQ = (int)item.SystemQty;
                        int actQ = (int)item.ActualQty;
                        check.Details.Add(new InventoryCheckDetail { ProductId = item.Id, ProductName = item.ProductName, ProductCode = item.ProductCode, Unit = item.Unit, SysQuantity = sysQ, ActualQuantity = actQ });
                    }
                    DatabaseService.SaveInventoryCheck(check);
                    DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "创建盘点单", check.OrderNo);
                    dialog.Close(); Refresh();
                }
                catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
            };
            scrollInner.Content = mainContent;
            outerPanel.Children.Add(scrollInner);
            SetDialogContent(dialog, outerPanel);
            dialog.ShowDialog();
        };

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 库存变动日志 ====================
    /// <summary>显示库存变动日志页面</summary>
    private void ShowInventoryLogs()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("库存变动日志", "📝"));
        var dg = CreateDataGrid(new[] { "商品", "仓库", "类型", "变动量", "变动前", "变动后", "关联单号", "时间" }, new[] { "ProductName", "WarehouseName", "Type", "ChangeQuantity", "BeforeQuantity", "AfterQuantity", "RefOrderNo", "CreatedAt" }, new double[] { 120, 100, 80, 70, 70, 70, 120, 140 });
        var logs = DatabaseService.ExecuteQuery("SELECT * FROM inventory_logs ORDER BY id DESC LIMIT 200");
        dg.ItemsSource = logs.Select(r => new
        {
            ProductName = r["product_name"]?.ToString() ?? "",
            WarehouseName = r["warehouse_name"]?.ToString() ?? "",
            Type = r["type"]?.ToString() ?? "",
            ChangeQuantity = Convert.ToInt32(r["change_quantity"]),
            BeforeQuantity = Convert.ToInt32(r["before_quantity"]),
            AfterQuantity = Convert.ToInt32(r["after_quantity"]),
            RefOrderNo = r["ref_order_no"]?.ToString() ?? "",
            CreatedAt = r["created_at"]?.ToString() ?? ""
        }).ToList();
        container.Children.Add(dg);
        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 应收应付 ====================
    /// <summary>显示应收应付管理页面</summary>
    private void ShowFinance()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        var summary = DatabaseService.GetArApSummary();
        decimal totalReceivable = summary.Where(s2 => s2.PartnerType == "customer").Sum(s2 => s2.Balance);
        decimal totalPayable = summary.Where(s2 => s2.PartnerType == "supplier").Sum(s2 => s2.Balance);

        // 概览卡片
        var overviewPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        void AddOvCard(string title, string val, string color)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 12, 0), MinWidth = 160 };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!, Margin = new Thickness(0, 4, 0, 0) });
            card.Child = sp; overviewPanel.Children.Add(card);
        }
        AddOvCard("应收总额", $"¥{totalReceivable:N2}", "#00BFBF");
        AddOvCard("应付总额", $"¥{totalPayable:N2}", "#FF4D4F");
        AddOvCard("往来单位数", summary.Count.ToString(), "#333333");
        container.Children.Add(overviewPanel);

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        filterRow.Children.Add(new TextBlock { Text = "类型:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var cmbPartnerType = new ComboBox { Width = 100, FontSize = 12, SelectedIndex = 0 };
        cmbPartnerType.Items.Add("全部"); cmbPartnerType.Items.Add("客户"); cmbPartnerType.Items.Add("供应商");
        filterRow.Children.Add(cmbPartnerType);
        var txtSearch = new TextBox { Width = 200, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索往来单位", Margin = new Thickness(16, 0, 0, 0) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索往来单位") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索往来单位"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow.Children.Add(txtSearch);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "往来单位", "类型", "业务金额", "已收/付", "余额" }, new[] { "PartnerName", "TypeText", "AmountStr", "PaidStr", "BalanceStr" }, new double[] { 160, 80, 120, 120, 120 });
        void RefreshList()
        {
            var list = summary.AsEnumerable();
            if (cmbPartnerType.SelectedIndex == 1) list = list.Where(x => x.PartnerType == "customer");
            else if (cmbPartnerType.SelectedIndex == 2) list = list.Where(x => x.PartnerType == "supplier");
            var kw = txtSearch.Text == "搜索往来单位" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(x => x.PartnerName?.ToLower().Contains(kw) ?? false);
            dg.ItemsSource = list.Select(x => new { x.PartnerName, TypeText = x.PartnerType == "customer" ? "客户" : "供应商", AmountStr = $"¥{x.TotalOrderAmount:N2}", PaidStr = $"¥{x.TotalPaidAmount:N2}", BalanceStr = $"¥{x.Balance:N2}" }).ToList();
        }
        RefreshList();
        cmbPartnerType.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();
        container.Children.Add(dg);

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 经营报表 ====================
    /// <summary>显示经营报表页面</summary>
    private void ShowReports()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        if (_currentUser?.IsTopLevel != true)
        {
            var noPermCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(24, 20, 24, 20), Margin = new Thickness(0, 0, 0, 12) };
            noPermCard.Child = new TextBlock { Text = "您没有权限查看公司财务分析报表，请联系管理员。", FontSize = 14, Foreground = new SolidColorBrush(Color.FromRgb(0xff, 0x4d, 0x4f)) };
            container.Children.Add(noPermCard);
            scroll.Content = container; ContentArea.Content = scroll;
            return;
        }

        var profit = DatabaseService.GetProfitSummary();

        // 概览卡片
        var overviewPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        void AddOvCard(string title, string val, string color)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 12, 0), MinWidth = 150 };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!, Margin = new Thickness(0, 4, 0, 0) });
            card.Child = sp; overviewPanel.Children.Add(card);
        }
        AddOvCard("销售收入", $"¥{profit.SalesRevenue:N2}", "#00BFBF");
        AddOvCard("销售成本", $"¥{profit.SalesCost:N2}", "#FF4D4F");
        AddOvCard("毛利润", $"¥{profit.GrossProfit:N2}", "#52C41A");
        AddOvCard("毛利率", $"{profit.ProfitRate:N1}%", "#722ED1");
        AddOvCard("采购总额", $"¥{profit.PurchaseAmount:N2}", "#FAAD14");
        AddOvCard("净现金流", $"¥{profit.NetCashFlow:N2}", "#00BFBF");
        container.Children.Add(overviewPanel);

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var txtSearch = new TextBox { Width = 200, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索商品名称/编码" };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索商品名称/编码") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索商品名称/编码"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow.Children.Add(txtSearch);
        filterRow.Children.Add(new TextBlock { Text = "商品销售排行", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 0, 0) });
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var allReport = DatabaseService.GetSalesReport();
        var dg = CreateDataGrid(new[] { "编码", "名称", "单位", "均价", "销量", "销售额", "成本", "毛利", "利润率" }, new[] { "ProductCode", "ProductName", "Unit", "AvgPriceStr", "TotalSold", "RevenueStr", "CostStr", "ProfitStr", "RateStr" }, new double[] { 80, 140, 50, 80, 60, 100, 90, 90, 70 });
        void RefreshList()
        {
            var kw = txtSearch.Text == "搜索商品名称/编码" ? "" : txtSearch.Text.Trim().ToLower();
            var list = allReport.AsEnumerable();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(r2 => (r2.ProductName?.ToLower().Contains(kw) ?? false) || (r2.ProductCode?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(r2 => new { r2.ProductCode, r2.ProductName, r2.Unit, AvgPriceStr = $"¥{r2.AvgSalePrice:N2}", r2.TotalSold, RevenueStr = $"¥{r2.TotalRevenue:N2}", CostStr = $"¥{r2.TotalCost:N2}", ProfitStr = $"¥{r2.GrossProfit:N2}", RateStr = $"{r2.ProfitRate:N1}%" }).ToList();
        }
        RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();
        container.Children.Add(dg);

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 用户管理 ====================
    /// <summary>显示用户管理页面</summary>
    private void ShowUsers()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("用户管理", "👤"));

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal };
        var txtSearch = new TextBox { Width = 200, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Text = "搜索用户名/姓名", Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索用户名/姓名") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索用户名/姓名"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)); } };
        var btnNew = CreatePrimaryButton("+ 新增用户", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(txtSearch); filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "用户名", "姓名", "等级", "角色", "状态", "创建时间" }, new[] { "Username", "RealName", "LevelText", "RoleText", "StatusText", "DateStr" }, new double[] { 120, 120, 100, 100, 80, 140 });
        var allUsers = DatabaseService.GetUsers();
        void RefreshList()
        {
            var list = allUsers.AsEnumerable();
            var kw = txtSearch.Text == "搜索用户名/姓名" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(u => (u.Username?.ToLower().Contains(kw) ?? false) || (u.RealName?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(u => new { u.Id, u.Username, u.RealName, LevelText = u.Level <= 1 ? "超级管理员" : u.Level == 2 ? "经理" : "操作员", RoleText = u.Role == "admin" ? "管理员" : "操作员", StatusText = u.IsActive ? "正常" : "禁用", DateStr = u.CreatedAt.ToString("yyyy-MM-dd") }).ToList();
        }
        RefreshList();
        void Refresh() { allUsers = DatabaseService.GetUsers(); RefreshList(); }
        txtSearch.TextChanged += (s, e) => RefreshList();
        container.Children.Add(dg);

        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新增用户", 480, 360);
            var outerPanel = new DockPanel();
            var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
            var btnSave = CreatePrimaryButton("保存", null);
            bottomBtns.Children.Add(btnSave);
            bottomBar.Child = bottomBtns; DockPanel.SetDock(bottomBar, Dock.Bottom); outerPanel.Children.Add(bottomBar);

            var formGrid = new Grid { Margin = new Thickness(20, 16, 20, 16) };
            formGrid.ColumnDefinitions.Add(new ColumnDefinition()); formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); formGrid.ColumnDefinitions.Add(new ColumnDefinition());
            formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var txtUser = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var txtPwd = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var txtRealName = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var cmbRole = new ComboBox { Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, SelectedIndex = 1 }; cmbRole.Items.Add("admin"); cmbRole.Items.Add("operator");
            var cmbLevel = new ComboBox { Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, SelectedIndex = 1 }; cmbLevel.Items.Add("经理"); cmbLevel.Items.Add("操作员");

            void AddField(string label, UIElement ctrl, int row, int col, bool req = false) { var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) }; var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) }; if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) }); lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) }); sp.Children.Add(lp); sp.Children.Add(ctrl); Grid.SetRow(sp, row); Grid.SetColumn(sp, col); formGrid.Children.Add(sp); }
            AddField("用户名", txtUser, 0, 0, true); AddField("密码", txtPwd, 0, 2, true);
            AddField("姓名", txtRealName, 1, 0, true); AddField("角色", cmbRole, 1, 2);
            AddField("等级", cmbLevel, 2, 0);
            outerPanel.Children.Add(formGrid);

            btnSave.Click += (s3, e3) =>
            {
                if (string.IsNullOrWhiteSpace(txtUser.Text) || string.IsNullOrWhiteSpace(txtPwd.Text)) { MessageBox.Show("请输入用户名和密码"); return; }
                int level = cmbLevel.SelectedIndex == 0 ? 2 : 3;
                DatabaseService.SaveUser(new User { Username = txtUser.Text.Trim(), PasswordHash = txtPwd.Text, RealName = txtRealName.Text.Trim(), Role = cmbRole.Text, Level = level, IsActive = true });
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "新增用户", txtUser.Text);
                dialog.Close(); Refresh();
            };
            SetDialogContent(dialog, outerPanel); dialog.ShowDialog();
        };

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 操作日志 ====================
    /// <summary>显示系统操作日志页面</summary>
    private void ShowSysLogs()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("操作日志", "🕒"));
        var dg = CreateDataGrid(new[] { "用户", "操作", "详情", "时间" }, new[] { "Username", "Action", "Detail", "CreatedAt" }, new double[] { 120, 160, 240, 160 });
        dg.ItemsSource = DatabaseService.GetLogs(500);
        container.Children.Add(dg);
        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 品牌管理 ====================
    /// <summary>显示品牌管理页面</summary>
    private void ShowBrands()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("品牌管理", "🏅"));

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal };
        var txtSearch = new TextBox { Width = 200, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Text = "搜索品牌名称", Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索品牌名称") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索品牌名称"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)); } };
        var btnNew = CreatePrimaryButton("+ 新增品牌", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(txtSearch); filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "品牌名称", "备注" }, new[] { "Name", "Remark" }, new double[] { 300, 400 });
        var allBrands = DatabaseService.GetBrands();
        void RefreshList()
        {
            var list = allBrands.AsEnumerable();
            var kw = txtSearch.Text == "搜索品牌名称" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(b => b.Name?.ToLower().Contains(kw) ?? false);
            dg.ItemsSource = list.ToList();
        }
        RefreshList();
        void Refresh() { allBrands = DatabaseService.GetBrands(); RefreshList(); }
        txtSearch.TextChanged += (s, e) => RefreshList();
        container.Children.Add(dg);

        btnNew.Click += (s, e) => { var b = new Brand(); EditBrandDialog(b, () => { DatabaseService.SaveBrand(b); Refresh(); }); };

        scroll.Content = container; ContentArea.Content = scroll;
    }
    private void EditBrandDialog(Brand b, Action onSave)
    {
        var dialog = CreateStyledDialog(b.Id == 0 ? "新增品牌" : "编辑品牌", 420, 260);
        var outerPanel = new DockPanel();
        var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
        var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
        var btnSave = CreatePrimaryButton("保存", null);
        bottomBtns.Children.Add(btnSave);
        bottomBar.Child = bottomBtns; DockPanel.SetDock(bottomBar, Dock.Bottom); outerPanel.Children.Add(bottomBar);

        var formGrid = new Grid { Margin = new Thickness(20, 16, 20, 16) };
        formGrid.ColumnDefinitions.Add(new ColumnDefinition()); formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); formGrid.ColumnDefinitions.Add(new ColumnDefinition());
        formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var txtName = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Text = b.Name ?? "" };
        var txtRemark = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Text = b.Remark ?? "" };

        void AddField(string label, UIElement ctrl, int row, int col, bool req = false) { var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) }; var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) }; if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) }); lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) }); sp.Children.Add(lp); sp.Children.Add(ctrl); Grid.SetRow(sp, row); Grid.SetColumn(sp, col); formGrid.Children.Add(sp); }
        AddField("品牌名称", txtName, 0, 0, true); AddField("备注", txtRemark, 0, 2);
        outerPanel.Children.Add(formGrid);

        btnSave.Click += (s3, e3) =>
        {
            b.Name = txtName.Text.Trim(); b.Remark = txtRemark.Text.Trim();
            if (string.IsNullOrWhiteSpace(b.Name)) { MessageBox.Show("请输入品牌名称"); return; }
            onSave(); dialog.Close();
        };
        SetDialogContent(dialog, outerPanel); dialog.ShowDialog();
    }

    // ==================== 库存调拨 ====================
    /// <summary>显示库存调拨单列表页面</summary>
    private void ShowTransfers()
    {
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("库存调拨", "🔄"));
        var dg = CreateDataGrid(new[] { "调拨单号", "调出仓库", "调入仓库", "日期", "状态" }, new[] { "OrderNo", "FromWarehouseName", "ToWarehouseName", "OrderDate", "Status" }, new double[] { 180, 140, 140, 120, 80 });
        dg.ItemsSource = DatabaseService.GetTransferOrders();
        container.Children.Add(dg);
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        var btnAdd = new Button { Content = "+ 新增调拨单", Style = (Style)FindResource("BtnPrimary"), FontSize = 13, Padding = new Thickness(12, 6, 12, 6) };
        btnAdd.Click += (_, _) => { EditTransferDialog(null); };
        btnPanel.Children.Add(btnAdd);
        container.Children.Add(btnPanel);
        scroll.Content = container; ContentArea.Content = scroll;
    }
    private void EditTransferDialog(TransferOrder? exist)
    {
        var order = exist ?? new TransferOrder { OrderNo = "TRF" + DateTime.Now.ToString("yyyyMMddHHmmss") };
        var dialog = new Window { Title = "调拨单", Width = 600, Height = 500, WindowStartupLocation = WindowStartupLocation.CenterOwner, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent };
        var border = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(8), Margin = new Thickness(1) };
        var sp = new StackPanel { Margin = new Thickness(20) };
        sp.Children.Add(new TextBlock { Text = exist == null ? "新增调拨单" : "编辑调拨单", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF)), Margin = new Thickness(0, 0, 0, 16) });
        var warehouses = DatabaseService.GetWarehouses();
        var fromCmb = new ComboBox { Margin = new Thickness(0, 4, 0, 8), Padding = new Thickness(8, 4, 8, 4), FontSize = 13, IsEditable = true, Tag = "调出仓库" };
        var toCmb = new ComboBox { Margin = new Thickness(0, 4, 0, 8), Padding = new Thickness(8, 4, 8, 4), FontSize = 13, IsEditable = true, Tag = "调入仓库" };
        foreach (var w in warehouses) { fromCmb.Items.Add(w.Name); toCmb.Items.Add(w.Name); }
        fromCmb.Text = order.FromWarehouseName; toCmb.Text = order.ToWarehouseName;
        sp.Children.Add(new TextBlock { Text = "调出仓库", FontSize = 13 }); sp.Children.Add(fromCmb);
        sp.Children.Add(new TextBlock { Text = "调入仓库", FontSize = 13 }); sp.Children.Add(toCmb);
        var dg = CreateDataGrid(new[] { "商品", "数量" }, new[] { "ProductName", "Quantity" }, new double[] { 300, 100 });
        dg.Height = 180;
        var obs = new System.Collections.ObjectModel.ObservableCollection<TransferDetail>(order.Details);
        dg.ItemsSource = obs;
        sp.Children.Add(dg);
        var rowBtn = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        var products = DatabaseService.GetProducts();
        var prodCmb = new ComboBox { Width = 200, FontSize = 12, IsEditable = true };
        foreach (var p in products) prodCmb.Items.Add(p.Name);
        rowBtn.Children.Add(prodCmb);
        var txtQty = new TextBox { Width = 80, Text = "1", FontSize = 12, Margin = new Thickness(8, 0, 8, 0), Padding = new Thickness(4, 4, 4, 4) };
        rowBtn.Children.Add(txtQty);
        var btnAddRow = new Button { Content = "添加明细", FontSize = 12, Padding = new Thickness(8, 4, 8, 4) };
        btnAddRow.Click += (_, _) => { if (prodCmb.SelectedItem == null) return; var idx = prodCmb.SelectedIndex; obs.Add(new TransferDetail { ProductId = products[idx].Id, ProductName = products[idx].Name, ProductCode = products[idx].Code, Unit = products[idx].Unit, Quantity = int.TryParse(txtQty.Text, out var q) ? q : 1 }); };
        rowBtn.Children.Add(btnAddRow);
        sp.Children.Add(rowBtn);
        var remarkTxt = new TextBox { Text = order.Remark ?? "", Padding = new Thickness(8, 6, 8, 6), FontSize = 13, Margin = new Thickness(0, 8, 0, 0) };
        sp.Children.Add(new TextBlock { Text = "备注", FontSize = 13, Margin = new Thickness(0, 4, 0, 0) }); sp.Children.Add(remarkTxt);
        var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var btnCancel = new Button { Content = "取消", Style = (Style)FindResource("BtnWhite"), FontSize = 13, Padding = new Thickness(16, 6, 16, 6), Margin = new Thickness(0, 0, 8, 0) };
        btnCancel.Click += (_, _) => dialog.Close(); btns.Children.Add(btnCancel);
        var btnSave = new Button { Content = "保存", Style = (Style)FindResource("BtnPrimary"), FontSize = 13, Padding = new Thickness(16, 6, 16, 6) };
        btnSave.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(fromCmb.Text) || string.IsNullOrWhiteSpace(toCmb.Text) || fromCmb.Text == toCmb.Text) { _ = MessageBox.Show("请选择不同的调出/调入仓库"); return; }
            order.FromWarehouseName = fromCmb.Text; order.ToWarehouseName = toCmb.Text; order.Remark = remarkTxt.Text; order.Details = obs.ToList();
            order.FromWarehouseId = warehouses.FirstOrDefault(w => w.Name == fromCmb.Text)?.Id ?? 0;
            order.ToWarehouseId = warehouses.FirstOrDefault(w => w.Name == toCmb.Text)?.Id ?? 0;
            order.CreatedBy = _currentUser?.Id ?? 1; order.CreatedByName = _currentUser?.RealName ?? "admin";
            DatabaseService.SaveTransferOrder(order); dialog.Close(); ShowTransfers();
        };
        btns.Children.Add(btnSave); sp.Children.Add(btns);
        border.Child = sp; dialog.Content = border; dialog.Owner = this;
        dialog.ShowDialog();
    }

    // ==================== 组装拆卸 ====================
    /// <summary>显示组装拆卸单列表页面</summary>
    private void ShowAssemblies()
    {
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("组装拆卸", "🔧"));
        var dg = CreateDataGrid(new[] { "单据号", "类型", "成品", "数量", "仓库", "日期", "状态" }, new[] { "OrderNo", "OrderType", "ProductName", "Quantity", "WarehouseName", "OrderDate", "Status" }, new double[] { 160, 80, 140, 80, 100, 100, 60 });
        dg.ItemsSource = DatabaseService.GetAssemblyOrders();
        container.Children.Add(dg);
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        var btnAdd = new Button { Content = "+ 新增组装拆卸单", Style = (Style)FindResource("BtnPrimary"), FontSize = 13, Padding = new Thickness(12, 6, 12, 6) };
        btnAdd.Click += (_, _) => { EditAssemblyDialog(null); };
        btnPanel.Children.Add(btnAdd);
        container.Children.Add(btnPanel);
        scroll.Content = container; ContentArea.Content = scroll;
    }
    private void EditAssemblyDialog(AssemblyOrder? exist)
    {
        var order = exist ?? new AssemblyOrder { OrderNo = "ASM" + DateTime.Now.ToString("yyyyMMddHHmmss") };
        var dialog = new Window { Title = "组装拆卸单", Width = 620, Height = 520, WindowStartupLocation = WindowStartupLocation.CenterOwner, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent };
        var border = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(8), Margin = new Thickness(1) };
        var sp = new StackPanel { Margin = new Thickness(20) };
        sp.Children.Add(new TextBlock { Text = exist == null ? "新增组装拆卸单" : "编辑组装拆卸单", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF)), Margin = new Thickness(0, 0, 0, 16) });
        var typeCmb = new ComboBox { Margin = new Thickness(0, 4, 0, 8), Padding = new Thickness(8, 4, 8, 4), FontSize = 13 };
        typeCmb.Items.Add("assembly"); typeCmb.Items.Add("disassembly");
        typeCmb.SelectedIndex = order.OrderType == "disassembly" ? 1 : 0;
        sp.Children.Add(new TextBlock { Text = "单据类型", FontSize = 13 }); sp.Children.Add(typeCmb);
        var warehouses = DatabaseService.GetWarehouses();
        var whCmb = new ComboBox { Margin = new Thickness(0, 4, 0, 8), Padding = new Thickness(8, 4, 8, 4), FontSize = 13, IsEditable = true };
        foreach (var w in warehouses) whCmb.Items.Add(w.Name);
        whCmb.Text = order.WarehouseName;
        sp.Children.Add(new TextBlock { Text = "仓库", FontSize = 13 }); sp.Children.Add(whCmb);
        var products = DatabaseService.GetProducts();
        var prodCmb = new ComboBox { Margin = new Thickness(0, 4, 0, 8), Padding = new Thickness(8, 4, 8, 4), FontSize = 13, IsEditable = true };
        foreach (var p in products) prodCmb.Items.Add(p.Name);
        prodCmb.Text = order.ProductName;
        sp.Children.Add(new TextBlock { Text = "成品商品", FontSize = 13 }); sp.Children.Add(prodCmb);
        var txtQty = new TextBox { Text = order.Quantity > 0 ? order.Quantity.ToString() : "1", Padding = new Thickness(8, 6, 8, 6), FontSize = 13, Margin = new Thickness(0, 4, 0, 8) };
        sp.Children.Add(new TextBlock { Text = "数量", FontSize = 13 }); sp.Children.Add(txtQty);
        sp.Children.Add(new TextBlock { Text = "原材料明细", FontSize = 13, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 4, 0, 4) });
        var dg = CreateDataGrid(new[] { "原材料", "数量" }, new[] { "ProductName", "Quantity" }, new double[] { 300, 100 });
        dg.Height = 150;
        var obs = new System.Collections.ObjectModel.ObservableCollection<AssemblyDetail>(order.Details);
        dg.ItemsSource = obs;
        sp.Children.Add(dg);
        var rowBtn = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        var matCmb = new ComboBox { Width = 200, FontSize = 12, IsEditable = true };
        foreach (var p in products) matCmb.Items.Add(p.Name);
        rowBtn.Children.Add(matCmb);
        var txtMQty = new TextBox { Width = 80, Text = "1", FontSize = 12, Margin = new Thickness(8, 0, 8, 0), Padding = new Thickness(4, 4, 4, 4) };
        rowBtn.Children.Add(txtMQty);
        var btnAddRow = new Button { Content = "添加原材料", FontSize = 12, Padding = new Thickness(8, 4, 8, 4) };
        btnAddRow.Click += (_, _) => { if (matCmb.SelectedItem == null) return; var idx = matCmb.SelectedIndex; obs.Add(new AssemblyDetail { ProductId = products[idx].Id, ProductName = products[idx].Name, ProductCode = products[idx].Code, Unit = products[idx].Unit, Quantity = int.TryParse(txtMQty.Text, out var q) ? q : 1 }); };
        rowBtn.Children.Add(btnAddRow);
        sp.Children.Add(rowBtn);
        var remarkTxt = new TextBox { Text = order.Remark ?? "", Padding = new Thickness(8, 6, 8, 6), FontSize = 13, Margin = new Thickness(0, 8, 0, 0) };
        sp.Children.Add(new TextBlock { Text = "备注", FontSize = 13, Margin = new Thickness(0, 4, 0, 0) }); sp.Children.Add(remarkTxt);
        var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var btnCancel = new Button { Content = "取消", Style = (Style)FindResource("BtnWhite"), FontSize = 13, Padding = new Thickness(16, 6, 16, 6), Margin = new Thickness(0, 0, 8, 0) };
        btnCancel.Click += (_, _) => dialog.Close(); btns.Children.Add(btnCancel);
        var btnSave = new Button { Content = "保存", Style = (Style)FindResource("BtnPrimary"), FontSize = 13, Padding = new Thickness(16, 6, 16, 6) };
        btnSave.Click += (_, _) =>
        {
            if (prodCmb.SelectedIndex < 0 || string.IsNullOrWhiteSpace(whCmb.Text)) { _ = MessageBox.Show("请选择成品商品和仓库"); return; }
            order.OrderType = typeCmb.Text; order.WarehouseName = whCmb.Text;
            order.WarehouseId = warehouses.FirstOrDefault(w => w.Name == whCmb.Text)?.Id ?? 0;
            order.ProductId = products[prodCmb.SelectedIndex].Id; order.ProductName = prodCmb.Text;
            order.Quantity = int.TryParse(txtQty.Text, out var q) ? q : 1;
            order.Remark = remarkTxt.Text; order.Details = obs.ToList();
            order.CreatedBy = _currentUser?.Id ?? 1; order.CreatedByName = _currentUser?.RealName ?? "admin";
            DatabaseService.SaveAssemblyOrder(order); dialog.Close(); ShowAssemblies();
        };
        btns.Children.Add(btnSave); sp.Children.Add(btns);
        border.Child = sp; dialog.Content = border; dialog.Owner = this;
        dialog.ShowDialog();
    }

    // ==================== 报价单 ====================
    /// <summary>显示销售报价单列表页面</summary>
    private void ShowQuotations()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("销售报价单", "📋"));

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal };
        var cmbStatus = new ComboBox { Width = 100, Height = 30, FontSize = 12, SelectedIndex = 0, VerticalContentAlignment = VerticalAlignment.Center };
        cmbStatus.Items.Add("全部状态"); cmbStatus.Items.Add("进行中"); cmbStatus.Items.Add("已完成");
        var txtSearch = new TextBox { Width = 200, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), Text = "搜索单号/客户", Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索单号/客户") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索单号/客户"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)); } };
        var btnNew = CreatePrimaryButton("+ 新建报价单", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        var btnComplete = CreateWhiteButton("标记完成", null);
        btnComplete.Margin = new Thickness(8, 0, 0, 0);
        var btnDel = CreateDangerButton("删除", null);
        btnDel.Margin = new Thickness(8, 0, 0, 0);
        filterRow.Children.Add(cmbStatus); filterRow.Children.Add(txtSearch);
        filterRow.Children.Add(btnNew); filterRow.Children.Add(btnComplete); filterRow.Children.Add(btnDel);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        // 数据表格
        var dg = CreateDataGrid(new[] { "报价单号", "客户", "日期", "有效期至", "金额", "状态" }, new[] { "QuotationNo", "CustomerName", "DateStr", "ValidStr", "AmountStr", "StatusText" }, new double[] { 160, 140, 110, 110, 110, 80 });

        var allQuotations = DatabaseService.GetQuotations();
        void RefreshList()
        {
            var list = allQuotations.AsEnumerable();
            if (cmbStatus.SelectedIndex == 1) list = list.Where(q => q.Status != "completed");
            else if (cmbStatus.SelectedIndex == 2) list = list.Where(q => q.Status == "completed");
            var kw = txtSearch.Text == "搜索单号/客户" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(q => (q.QuotationNo?.ToLower().Contains(kw) ?? false) || (q.CustomerName?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(q => new { q.Id, q.QuotationNo, q.CustomerName, DateStr = q.QuotationDate.ToString("yyyy-MM-dd"), ValidStr = q.ValidUntil?.ToString("yyyy-MM-dd") ?? "-", AmountStr = $"¥{q.TotalAmount:N2}", StatusText = q.Status == "completed" ? "已完成" : "进行中" }).ToList();
        }
        RefreshList();
        void Refresh() { allQuotations = DatabaseService.GetQuotations(); RefreshList(); }

        cmbStatus.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        dg.MouseDoubleClick += (s, e) =>
        {
            if (dg.SelectedItem == null) return;
            var id = (int)((dynamic)dg.SelectedItem).Id;
            var q = allQuotations.FirstOrDefault(x => x.Id == id);
            if (q != null && q.Status != "completed") { EditQuotationDialog(q); Refresh(); }
        };

        container.Children.Add(dg);

        // 按钮事件
        btnNew.Click += (s, e) => { EditQuotationDialog(null); Refresh(); };
        btnComplete.Click += (s, e) =>
        {
            if (dg.SelectedItem == null) { MessageBox.Show("请先选择一个报价单"); return; }
            var id = (int)((dynamic)dg.SelectedItem).Id;
            var q = allQuotations.FirstOrDefault(x => x.Id == id);
            if (q == null) return;
            if (q.Status == "completed") { MessageBox.Show("该报价单已完成"); return; }
            if (MessageBox.Show($"确定将报价单「{q.QuotationNo}」标记为完成？", "确认", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                q.Status = "completed"; DatabaseService.SaveQuotation(q);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "完成报价单", q.QuotationNo);
                Refresh();
            }
        };
        btnDel.Click += (s, e) =>
        {
            if (dg.SelectedItem == null) { MessageBox.Show("请先选择一个报价单"); return; }
            var id = (int)((dynamic)dg.SelectedItem).Id;
            var q = allQuotations.FirstOrDefault(x => x.Id == id);
            if (q == null) return;
            if (MessageBox.Show($"确定删除报价单「{q.QuotationNo}」?", "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                DatabaseService.DeleteQuotation(q.Id);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "删除报价单", q.QuotationNo);
                Refresh();
            }
        };

        scroll.Content = container; ContentArea.Content = scroll;
    }
    private void EditQuotationDialog(Quotation? exist)
    {
        var quotation = exist ?? new Quotation { QuotationNo = "QTN" + DateTime.Now.ToString("yyyyMMddHHmmss") };
        var dialog = CreateStyledDialog(exist == null ? "新建报价单" : "编辑报价单", 800, 620);
        var outerPanel = new DockPanel();

        // 底部按钮栏
        var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
        var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
        var btnSave = CreatePrimaryButton("保存报价单", null);
        bottomBtns.Children.Add(btnSave);
        bottomBar.Child = bottomBtns;
        DockPanel.SetDock(bottomBar, Dock.Bottom);
        outerPanel.Children.Add(bottomBar);

        var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var mainContent = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };

        // 头部信息区
        var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
        headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        headerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        void AddHF(string label, UIElement ctrl, int r2, int c2, bool req = false)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) });
            lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(lp); sp.Children.Add(ctrl);
            Grid.SetRow(sp, r2); Grid.SetColumn(sp, c2); headerGrid.Children.Add(sp);
        }

        var customers = DatabaseService.GetCustomers();
        var custCmb = new ComboBox { IsEditable = true, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center }; custCmb.ItemsSource = customers.Select(x => x.Name).ToList(); custCmb.Text = quotation.CustomerName;
        var dpValid = new DatePicker { SelectedDate = quotation.ValidUntil ?? DateTime.Now.AddDays(30), FontSize = 12, Height = 32 };
        var txtRemark = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Text = quotation.Remark ?? "" };

        AddHF("客户", custCmb, 0, 0, true); AddHF("有效期至", dpValid, 0, 2); AddHF("备注", txtRemark, 0, 4);
        mainContent.Children.Add(headerGrid);

        // 商品明细
        mainContent.Children.Add(new TextBlock { Text = "报价明细", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 4, 0, 8) });

        var products = DatabaseService.GetProducts().Where(p => p.IsActive).ToList();
        var obs = new System.Collections.ObjectModel.ObservableCollection<QuotationDetail>(quotation.Details);
        var detailDg = new DataGrid { AutoGenerateColumns = false, MinHeight = 180, MaxHeight = 280, CanUserAddRows = false, FontSize = 13, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1) };
        detailDg.Columns.Add(new DataGridTextColumn { Header = "商品名称", Binding = new Binding("ProductName"), Width = 160, IsReadOnly = true });
        detailDg.Columns.Add(new DataGridTextColumn { Header = "编号", Binding = new Binding("ProductCode"), Width = 90, IsReadOnly = true });
        detailDg.Columns.Add(new DataGridTextColumn { Header = "单位", Binding = new Binding("Unit"), Width = 60, IsReadOnly = true });
        detailDg.Columns.Add(new DataGridTextColumn { Header = "数量", Binding = new Binding("Quantity"), Width = 70 });
        detailDg.Columns.Add(new DataGridTextColumn { Header = "单价", Binding = new Binding("Price"), Width = 90 });
        detailDg.Columns.Add(new DataGridTextColumn { Header = "金额", Binding = new Binding("Amount"), Width = 100, IsReadOnly = true });
        detailDg.ItemsSource = obs;

        var txtSubTotal = new TextBlock { Text = $"¥{obs.Sum(d => d.Amount):N2}", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF)) };
        void RecalcTotal() { txtSubTotal.Text = $"¥{obs.Sum(d => d.Amount):N2}"; }

        var addBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        var cmbAddProd = new ComboBox { IsEditable = true, Width = 240, Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
        cmbAddProd.ItemsSource = products.Select(x => $"{x.Code} {x.Name}").ToList();
        var txtAddQty = new TextBox { Width = 60, Height = 32, Text = "1", FontSize = 13, Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(8, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        addBar.Children.Add(cmbAddProd); addBar.Children.Add(txtAddQty);
        addBar.Children.Add(CreatePrimaryButton("添加", (s3, e3) =>
        {
            if (cmbAddProd.SelectedIndex < 0) { MessageBox.Show("请选择商品"); return; }
            var selProd = products[cmbAddProd.SelectedIndex];
            int qty = int.TryParse(txtAddQty.Text, out var q2) ? q2 : 1;
            obs.Add(new QuotationDetail { ProductId = selProd.Id, ProductName = selProd.Name, ProductCode = selProd.Code, Unit = selProd.Unit, Quantity = qty, Price = selProd.SalePrice, Amount = qty * selProd.SalePrice });
            RecalcTotal();
        }));
        addBar.Children.Add(CreateDangerButton("删除行", (s3, e3) => { if (detailDg.SelectedIndex >= 0) { obs.RemoveAt(detailDg.SelectedIndex); RecalcTotal(); } }));
        mainContent.Children.Add(addBar);
        mainContent.Children.Add(detailDg);

        // 汇总区
        var summaryBorder = new Border { Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xFA)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 12, 0, 0) };
        var summaryRight = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        summaryRight.Children.Add(new TextBlock { Text = "报价总额", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), HorizontalAlignment = HorizontalAlignment.Right });
        summaryRight.Children.Add(txtSubTotal);
        summaryBorder.Child = summaryRight;
        mainContent.Children.Add(summaryBorder);

        // 保存逻辑
        btnSave.Click += (s3, e3) =>
        {
            if (custCmb.SelectedIndex < 0 && string.IsNullOrWhiteSpace(custCmb.Text)) { MessageBox.Show("请选择客户"); return; }
            quotation.CustomerName = custCmb.Text;
            if (custCmb.SelectedIndex >= 0) quotation.CustomerId = customers[custCmb.SelectedIndex].Id;
            quotation.ValidUntil = dpValid.SelectedDate; quotation.Remark = txtRemark.Text; quotation.Details = obs.ToList();
            quotation.TotalAmount = obs.Sum(d => d.Amount);
            quotation.CreatedBy = _currentUser?.Id ?? 1; quotation.CreatedByName = _currentUser?.RealName ?? "admin";
            DatabaseService.SaveQuotation(quotation); dialog.Close();
        };
        scrollInner.Content = mainContent;
        outerPanel.Children.Add(scrollInner);
        SetDialogContent(dialog, outerPanel);
        dialog.ShowDialog();
    }

    // ==================== 部门管理 ====================
    /// <summary>显示部门管理页面</summary>
    private void ShowDepartments()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("部门管理", "🏢"));

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal };
        var txtSearch = new TextBox { Width = 200, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Text = "搜索部门名称/负责人", Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索部门名称/负责人") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索部门名称/负责人"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)); } };
        var btnNew = CreatePrimaryButton("+ 新增部门", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(txtSearch); filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "部门名称", "负责人", "上级部门", "电话", "备注" }, new[] { "Name", "Manager", "ParentName", "Phone", "Remark" }, new double[] { 150, 120, 150, 130, 200 });
        var allDepts = DatabaseService.GetDepartments();
        void RefreshList()
        {
            var list = allDepts.AsEnumerable();
            var kw = txtSearch.Text == "搜索部门名称/负责人" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(d => (d.Name?.ToLower().Contains(kw) ?? false) || (d.Manager?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.ToList();
        }
        RefreshList();
        void Refresh() { allDepts = DatabaseService.GetDepartments(); RefreshList(); }
        txtSearch.TextChanged += (s, e) => RefreshList();
        container.Children.Add(dg);

        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新增部门", 480, 360);
            var outerPanel = new DockPanel();
            var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
            var btnSave = CreatePrimaryButton("保存", null);
            bottomBtns.Children.Add(btnSave);
            bottomBar.Child = bottomBtns; DockPanel.SetDock(bottomBar, Dock.Bottom); outerPanel.Children.Add(bottomBar);

            var formGrid = new Grid { Margin = new Thickness(20, 16, 20, 16) };
            formGrid.ColumnDefinitions.Add(new ColumnDefinition()); formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); formGrid.ColumnDefinitions.Add(new ColumnDefinition());
            formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var txtName = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var txtManager = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var cmbParent = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center }; cmbParent.Items.Add("无"); foreach (var d in allDepts) cmbParent.Items.Add(d.Name); cmbParent.SelectedIndex = 0;
            var txtPhone = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var txtRemark = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };

            void AddField(string label, UIElement ctrl, int row, int col, bool req = false) { var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) }; var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) }; if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) }); lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) }); sp.Children.Add(lp); sp.Children.Add(ctrl); Grid.SetRow(sp, row); Grid.SetColumn(sp, col); formGrid.Children.Add(sp); }
            AddField("部门名称", txtName, 0, 0, true); AddField("负责人", txtManager, 0, 2);
            AddField("上级部门", cmbParent, 1, 0); AddField("电话", txtPhone, 1, 2);
            AddField("备注", txtRemark, 2, 0);
            outerPanel.Children.Add(formGrid);

            btnSave.Click += (s3, e3) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text)) { MessageBox.Show("请输入部门名称"); return; }
                var dep = new Department { Name = txtName.Text.Trim(), Manager = txtManager.Text.Trim(), Phone = txtPhone.Text.Trim(), Remark = txtRemark.Text.Trim() };
                if (cmbParent.SelectedIndex > 0) { dep.ParentId = allDepts[cmbParent.SelectedIndex - 1].Id; dep.ParentName = allDepts[cmbParent.SelectedIndex - 1].Name; }
                DatabaseService.SaveDepartment(dep);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "新增部门", dep.Name);
                dialog.Close(); Refresh();
            };
            SetDialogContent(dialog, outerPanel); dialog.ShowDialog();
        };

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 员工管理 ====================
    /// <summary>显示员工管理页面</summary>
    private void ShowEmployees()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("员工管理", "👨‍💼"));

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal };
        var txtSearch = new TextBox { Width = 200, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Text = "搜索姓名/工号/电话", Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索姓名/工号/电话") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索姓名/工号/电话"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xBF, 0xBF)); } };
        var btnNew = CreatePrimaryButton("+ 新增员工", null);
        btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(txtSearch); filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "工号", "姓名", "部门", "职位", "电话", "入职日期", "状态" }, new[] { "Code", "Name", "DepartmentName", "Position", "Phone", "HireDateStr", "StatusText" }, new double[] { 100, 110, 120, 110, 130, 110, 60 });
        var allEmployees = DatabaseService.GetEmployees();
        void RefreshList()
        {
            var list = allEmployees.AsEnumerable();
            var kw = txtSearch.Text == "搜索姓名/工号/电话" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(emp => (emp.Name?.ToLower().Contains(kw) ?? false) || (emp.Code?.ToLower().Contains(kw) ?? false) || (emp.Phone?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(emp => new { emp.Id, emp.Code, emp.Name, emp.DepartmentName, emp.Position, emp.Phone, HireDateStr = emp.HireDate?.ToString("yyyy-MM-dd") ?? "-", StatusText = emp.IsActive ? "在职" : "离职" }).ToList();
        }
        RefreshList();
        void Refresh() { allEmployees = DatabaseService.GetEmployees(); RefreshList(); }
        txtSearch.TextChanged += (s, e) => RefreshList();
        container.Children.Add(dg);

        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新增员工", 520, 400);
            var outerPanel = new DockPanel();
            var bottomBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            bottomBtns.Children.Add(CreateWhiteButton("取消", (s3, e3) => dialog.Close()));
            var btnSave = CreatePrimaryButton("保存", null);
            bottomBtns.Children.Add(btnSave);
            bottomBar.Child = bottomBtns; DockPanel.SetDock(bottomBar, Dock.Bottom); outerPanel.Children.Add(bottomBar);

            var formGrid = new Grid { Margin = new Thickness(20, 16, 20, 16) };
            formGrid.ColumnDefinitions.Add(new ColumnDefinition()); formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); formGrid.ColumnDefinitions.Add(new ColumnDefinition());
            formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var txtCode = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var txtName = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var cmbDept = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center }; foreach (var d in DatabaseService.GetDepartments()) cmbDept.Items.Add(d.Name);
            var txtPosition = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var txtPhone = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };
            var dpHire = new DatePicker { SelectedDate = DateTime.Now, FontSize = 12, Height = 32 };
            var txtEmail = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1) };

            void AddField(string label, UIElement ctrl, int row, int col, bool req = false) { var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) }; var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) }; if (req) lp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), FontSize = 12, Margin = new Thickness(0, 0, 2, 0) }); lp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) }); sp.Children.Add(lp); sp.Children.Add(ctrl); Grid.SetRow(sp, row); Grid.SetColumn(sp, col); formGrid.Children.Add(sp); }
            AddField("工号", txtCode, 0, 0); AddField("姓名", txtName, 0, 2, true);
            AddField("部门", cmbDept, 1, 0); AddField("职位", txtPosition, 1, 2);
            AddField("电话", txtPhone, 2, 0); AddField("邮箱", txtEmail, 2, 2);
            AddField("入职日期", dpHire, 3, 0);
            outerPanel.Children.Add(formGrid);

            btnSave.Click += (s3, e3) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text)) { MessageBox.Show("请输入员工姓名"); return; }
                var deps = DatabaseService.GetDepartments();
                var emp = new Employee { Code = txtCode.Text.Trim(), Name = txtName.Text.Trim(), Position = txtPosition.Text.Trim(), Phone = txtPhone.Text.Trim(), Email = txtEmail.Text.Trim(), HireDate = dpHire.SelectedDate, IsActive = true };
                if (cmbDept.SelectedIndex >= 0) { emp.DepartmentId = deps[cmbDept.SelectedIndex].Id; emp.DepartmentName = deps[cmbDept.SelectedIndex].Name; }
                DatabaseService.SaveEmployee(emp);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "新增员工", emp.Name);
                dialog.Close(); Refresh();
            };
            SetDialogContent(dialog, outerPanel); dialog.ShowDialog();
        };

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 其他收支 ====================
    /// <summary>显示其他收支管理页面</summary>
    private void ShowOtherTransactions()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        filterRow.Children.Add(new TextBlock { Text = "类型:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var cmbType = new ComboBox { Width = 80, FontSize = 12, SelectedIndex = 0 };
        cmbType.Items.Add("全部"); cmbType.Items.Add("收入"); cmbType.Items.Add("支出");
        filterRow.Children.Add(cmbType);
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索单号/类别", Margin = new Thickness(16, 0, 0, 0) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索单号/类别") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索单号/类别"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow.Children.Add(txtSearch);
        var btnNew = CreatePrimaryButton("新增收支", null); btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "单号", "类型", "类别", "金额", "日期", "备注" }, new[] { "OrderNo", "TransactionType", "Category", "AmountStr", "DateStr", "Remark" }, new double[] { 160, 80, 120, 100, 140, 200 });
        var allData = DatabaseService.GetOtherTransactions();
        void RefreshList()
        {
            var list = allData.AsEnumerable();
            if (cmbType.SelectedIndex == 1) list = list.Where(x => x.TransactionType == "收入");
            else if (cmbType.SelectedIndex == 2) list = list.Where(x => x.TransactionType == "支出");
            var kw = txtSearch.Text == "搜索单号/类别" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(x => (x.OrderNo?.ToLower().Contains(kw) ?? false) || (x.Category?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(x => new { x.OrderNo, x.TransactionType, x.Category, AmountStr = $"¥{x.Amount:N2}", DateStr = x.TransactionDate.ToString("yyyy-MM-dd"), x.Remark }).ToList();
        }
        void Refresh() { allData = DatabaseService.GetOtherTransactions(); RefreshList(); }
        RefreshList();
        cmbType.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新增其他收支", 520, 440);
            var mainPanel = new DockPanel();
            var btnBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var btnBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            btnBtns.Children.Add(CreateWhiteButton("取消", (s2, e2) => dialog.Close()));
            var btnSave = CreatePrimaryButton("保  存", null);
            btnBtns.Children.Add(btnSave);
            btnBar.Child = btnBtns;
            DockPanel.SetDock(btnBar, Dock.Bottom); mainPanel.Children.Add(btnBar);

            var formScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
            var form = new StackPanel();
            var g1 = new Grid(); g1.ColumnDefinitions.Add(new ColumnDefinition()); g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); g1.ColumnDefinitions.Add(new ColumnDefinition());

            var spTypeIn = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            spTypeIn.Children.Add(new TextBlock { Text = "类型", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
            var cmbTypeIn = new ComboBox { Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
            cmbTypeIn.Items.Add("收入"); cmbTypeIn.Items.Add("支出"); cmbTypeIn.SelectedIndex = 0;
            spTypeIn.Children.Add(cmbTypeIn);

            var spCat = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            spCat.Children.Add(new TextBlock { Text = "类别", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
            var cmbCat = new ComboBox { Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, IsEditable = true };
            cmbCat.Items.Add("水电费"); cmbCat.Items.Add("租金"); cmbCat.Items.Add("工资"); cmbCat.Items.Add("办公费"); cmbCat.Items.Add("维修费"); cmbCat.Items.Add("其他");
            spCat.Children.Add(cmbCat);

            g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(spTypeIn, 0); Grid.SetColumn(spTypeIn, 0); g1.Children.Add(spTypeIn);
            Grid.SetRow(spCat, 0); Grid.SetColumn(spCat, 2); g1.Children.Add(spCat);

            var spAmt = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var lblAmt = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            lblAmt.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
            lblAmt.Children.Add(new TextBlock { Text = "金额", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            spAmt.Children.Add(lblAmt);
            var txtAmt = new TextBox { Height = 32, Padding = new Thickness(8, 0, 8, 0), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "请输入金额" };
            txtAmt.GotFocus += (s3, e3) => { if (txtAmt.Text == "请输入金额") { txtAmt.Text = ""; txtAmt.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
            txtAmt.LostFocus += (s3, e3) => { if (string.IsNullOrWhiteSpace(txtAmt.Text)) { txtAmt.Text = "请输入金额"; txtAmt.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
            spAmt.Children.Add(txtAmt);

            var spDate = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            spDate.Children.Add(new TextBlock { Text = "日期", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
            var dp = new DatePicker { Height = 32, FontSize = 12, SelectedDate = DateTime.Now };
            spDate.Children.Add(dp);

            g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(spAmt, 1); Grid.SetColumn(spAmt, 0); g1.Children.Add(spAmt);
            Grid.SetRow(spDate, 1); Grid.SetColumn(spDate, 2); g1.Children.Add(spDate);
            form.Children.Add(g1);

            var spRemark = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            spRemark.Children.Add(new TextBlock { Text = "备注", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
            var txtRemark = new TextBox { Height = 60, Padding = new Thickness(8, 6, 8, 6), FontSize = 13, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "请输入" };
            txtRemark.GotFocus += (s3, e3) => { if (txtRemark.Text == "请输入") { txtRemark.Text = ""; txtRemark.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
            txtRemark.LostFocus += (s3, e3) => { if (string.IsNullOrWhiteSpace(txtRemark.Text)) { txtRemark.Text = "请输入"; txtRemark.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
            spRemark.Children.Add(txtRemark);
            form.Children.Add(spRemark);

            btnSave.Click += (s2, e2) =>
            {
                var amtText = txtAmt.Text == "请输入金额" ? "" : txtAmt.Text.Trim();
                if (!decimal.TryParse(amtText, out var amt) || amt <= 0) { MessageBox.Show("请输入正确的金额"); return; }
                var ot = new OtherTransaction { OrderNo = "OT" + DateTime.Now.ToString("yyyyMMddHHmmss"), TransactionType = cmbTypeIn.Text, Category = cmbCat.Text, Amount = amt, TransactionDate = dp.SelectedDate ?? DateTime.Now, Remark = txtRemark.Text == "请输入" ? "" : txtRemark.Text, Status = "confirmed", CreatedBy = _currentUser!.Id, CreatedByName = _currentUser.RealName };
                DatabaseService.SaveOtherTransaction(ot);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "新增其他收支", ot.OrderNo);
                dialog.Close(); Refresh();
            };
            formScroll.Content = form;
            mainPanel.Children.Add(formScroll);
            SetDialogContent(dialog, mainPanel);
            dialog.ShowDialog();
        };
        container.Children.Add(dg);
        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 账户流水 ====================
    /// <summary>显示账户流水页面</summary>
    private void ShowAccountFlows()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        var allFlows = DatabaseService.GetAccountFlows();

        // 概览卡片
        decimal totalIn = allFlows.Where(f => f.Direction == "收入").Sum(f => f.Amount);
        decimal totalOut = allFlows.Where(f => f.Direction == "支出").Sum(f => f.Amount);
        var overviewPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        void AddOvCard(string title, string val, string color)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 12, 0), MinWidth = 160 };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!, Margin = new Thickness(0, 4, 0, 0) });
            card.Child = sp; overviewPanel.Children.Add(card);
        }
        AddOvCard("流水笔数", allFlows.Count.ToString(), "#333333");
        AddOvCard("收入合计", $"¥{totalIn:N2}", "#52C41A");
        AddOvCard("支出合计", $"¥{totalOut:N2}", "#FF4D4F");
        AddOvCard("净流入", $"¥{totalIn - totalOut:N2}", totalIn >= totalOut ? "#00BFBF" : "#FF4D4F");
        container.Children.Add(overviewPanel);

        // 饼图 - 收支占比
        var chartCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12) };
        var chartPanel = new StackPanel();
        chartPanel.Children.Add(new TextBlock { Text = "收支结构分析", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 12) });

        var chartGrid = new Grid();
        chartGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        chartGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // 左侧饼图 - 收入分类
        var inGroups = allFlows.Where(f => f.Direction == "收入").GroupBy(f => f.FlowType).Select(g => new { Name = g.Key, Amount = g.Sum(f => f.Amount) }).OrderByDescending(x => x.Amount).ToList();
        var leftPanel = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        leftPanel.Children.Add(new TextBlock { Text = "收入构成", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x52, 0xC4, 0x1A)), Margin = new Thickness(0, 0, 0, 8), HorizontalAlignment = HorizontalAlignment.Center });
        DrawPieChart(leftPanel, inGroups.Select(g => (g.Name, g.Amount)).ToList(), totalIn, new[] { "#52C41A", "#73D13D", "#95DE64", "#B7EB8F", "#D9F7BE" });
        Grid.SetColumn(leftPanel, 0); chartGrid.Children.Add(leftPanel);

        // 右侧饼图 - 支出分类
        var outGroups = allFlows.Where(f => f.Direction == "支出").GroupBy(f => f.FlowType).Select(g => new { Name = g.Key, Amount = g.Sum(f => f.Amount) }).OrderByDescending(x => x.Amount).ToList();
        var rightPanel = new StackPanel { Margin = new Thickness(16, 0, 0, 0) };
        rightPanel.Children.Add(new TextBlock { Text = "支出构成", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 0, 8), HorizontalAlignment = HorizontalAlignment.Center });
        DrawPieChart(rightPanel, outGroups.Select(g => (g.Name, g.Amount)).ToList(), totalOut, new[] { "#FF4D4F", "#FF7875", "#FFA39E", "#FFCCC7", "#FFE7E6" });
        Grid.SetColumn(rightPanel, 1); chartGrid.Children.Add(rightPanel);

        chartPanel.Children.Add(chartGrid);
        chartCard.Child = chartPanel;
        container.Children.Add(chartCard);

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterGrid = new Grid();
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var filterRow1 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        filterRow1.Children.Add(new TextBlock { Text = "日期:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var dpStart = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now.AddMonths(-3) }; filterRow1.Children.Add(dpStart);
        filterRow1.Children.Add(new TextBlock { Text = "~", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) });
        var dpEnd = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now }; filterRow1.Children.Add(dpEnd);
        filterRow1.Children.Add(new TextBlock { Text = "账户:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 6, 0) });
        var cmbAccount = new ComboBox { Width = 120, FontSize = 12, SelectedIndex = 0 };
        cmbAccount.Items.Add("全部");
        var accounts = DatabaseService.GetAccounts();
        foreach (var ac in accounts) cmbAccount.Items.Add(ac.Name);
        filterRow1.Children.Add(cmbAccount);
        filterRow1.Children.Add(new TextBlock { Text = "方向:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 6, 0) });
        var cmbDir = new ComboBox { Width = 80, FontSize = 12, SelectedIndex = 0 };
        cmbDir.Items.Add("全部"); cmbDir.Items.Add("收入"); cmbDir.Items.Add("支出");
        filterRow1.Children.Add(cmbDir);
        Grid.SetRow(filterRow1, 0); filterGrid.Children.Add(filterRow1);
        var filterRow2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索流水号/关联单号" };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索流水号/关联单号") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索流水号/关联单号"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow2.Children.Add(txtSearch);
        filterRow2.Children.Add(CreateWhiteButton("导出CSV", (s, ev) => {
            if (_currentUser?.IsTopLevel != true) { MessageBox.Show("仅最高管理员可使用数据导出功能", "权限不足"); return; }
            var sfd = new Microsoft.Win32.SaveFileDialog { Filter = "CSV Files|*.csv", FileName = $"资金流水_{DateTime.Now:yyyyMMdd}" };
            if (sfd.ShowDialog() == true)
            {
                var sb = new StringBuilder();
                sb.AppendLine("流水号,账户,类型,金额,方向,余额,关联单号,时间");
                foreach (var f in allFlows)
                    sb.AppendLine($"\"{f.FlowNo}\",\"{f.AccountName}\",\"{f.FlowType}\",{f.Amount},\"{f.Direction}\",{f.Balance},\"{f.RefOrderNo}\",{f.CreatedAt:yyyy-MM-dd HH:mm}");
                File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("导出成功！");
            }
        }));
        Grid.SetRow(filterRow2, 1); filterGrid.Children.Add(filterRow2);
        filterCard.Child = filterGrid;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "流水号", "账户", "类型", "金额", "方向", "余额", "关联单号", "时间" }, new[] { "FlowNo", "AccountName", "FlowType", "AmountStr", "Direction", "BalanceStr", "RefOrderNo", "DateStr" }, new double[] { 140, 120, 100, 100, 60, 100, 140, 120 });
        void RefreshList()
        {
            var list = allFlows.AsEnumerable();
            if (cmbAccount.SelectedIndex > 0) list = list.Where(f => f.AccountName == cmbAccount.SelectedItem?.ToString());
            if (cmbDir.SelectedIndex == 1) list = list.Where(f => f.Direction == "收入");
            else if (cmbDir.SelectedIndex == 2) list = list.Where(f => f.Direction == "支出");
            var kw = txtSearch.Text == "搜索流水号/关联单号" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(f => (f.FlowNo?.ToLower().Contains(kw) ?? false) || (f.RefOrderNo?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(f => new { f.FlowNo, f.AccountName, f.FlowType, AmountStr = $"¥{f.Amount:N2}", f.Direction, BalanceStr = $"¥{f.Balance:N2}", f.RefOrderNo, DateStr = f.CreatedAt.ToString("yyyy-MM-dd HH:mm") }).ToList();
        }
        RefreshList();
        cmbAccount.SelectionChanged += (s, e) => RefreshList();
        cmbDir.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();
        container.Children.Add(dg);

        scroll.Content = container; ContentArea.Content = scroll;
    }

    private void DrawPieChart(StackPanel parent, List<(string Name, decimal Amount)> data, decimal total, string[] colors)
    {
        var canvas = new Canvas { Width = 200, Height = 200, HorizontalAlignment = HorizontalAlignment.Center };
        if (data.Count > 0 && total > 0)
        {
            double cx = 100, cy = 100, r = 80;
            double startAngle = -Math.PI / 2;
            for (int i = 0; i < data.Count; i++)
            {
                double sweep = (double)(data[i].Amount / total) * 2 * Math.PI;
                if (sweep < 0.01) sweep = 0.01;
                double endAngle = startAngle + sweep;

                var path = new System.Windows.Shapes.Path();
                var fig = new PathFigure { StartPoint = new Point(cx, cy), IsClosed = true };
                fig.Segments.Add(new LineSegment(new Point(cx + r * Math.Cos(startAngle), cy + r * Math.Sin(startAngle)), true));
                fig.Segments.Add(new ArcSegment(new Point(cx + r * Math.Cos(endAngle), cy + r * Math.Sin(endAngle)), new Size(r, r), 0, sweep > Math.PI, SweepDirection.Clockwise, true));
                path.Data = new PathGeometry(new[] { fig });
                path.Fill = (SolidColorBrush)new BrushConverter().ConvertFromString(colors[i % colors.Length])!;
                path.Stroke = Brushes.White;
                path.StrokeThickness = 1;
                canvas.Children.Add(path);
                startAngle = endAngle;
            }
        }
        else
        {
            var ellipse = new System.Windows.Shapes.Ellipse { Width = 160, Height = 160, Fill = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)) };
            Canvas.SetLeft(ellipse, 20); Canvas.SetTop(ellipse, 20);
            canvas.Children.Add(ellipse);
            var noData = new TextBlock { Text = "暂无数据", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)) };
            Canvas.SetLeft(noData, 75); Canvas.SetTop(noData, 92);
            canvas.Children.Add(noData);
        }
        parent.Children.Add(canvas);

        // 图例
        var legendPanel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
        for (int i = 0; i < data.Count; i++)
        {
            var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 2, 8, 2) };
            item.Children.Add(new Border { Background = (SolidColorBrush)new BrushConverter().ConvertFromString(colors[i % colors.Length])!, Width = 10, Height = 10, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
            var pct = total > 0 ? $"{data[i].Amount / total * 100:N1}%" : "0%";
            item.Children.Add(new TextBlock { Text = $"{data[i].Name} {pct}", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center });
            legendPanel.Children.Add(item);
        }
        parent.Children.Add(legendPanel);
    }

    // ==================== 往来对账 ====================
    /// <summary>显示往来对账页面</summary>
    private void ShowReconciliation()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        filterRow.Children.Add(new TextBlock { Text = "类型:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var cmbPartner = new ComboBox { Width = 100, FontSize = 12, SelectedIndex = 0 };
        cmbPartner.Items.Add("全部"); cmbPartner.Items.Add("供应商"); cmbPartner.Items.Add("客户");
        filterRow.Children.Add(cmbPartner);
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索往来单位", Margin = new Thickness(16, 0, 0, 0) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索往来单位") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索往来单位"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow.Children.Add(txtSearch);
        var btnNew = CreatePrimaryButton("新建对账", null); btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "对账单号", "往来单位", "类型", "期初余额", "本期发生额", "期末余额", "对账日期", "状态" }, new[] { "OrderNo", "PartnerName", "TypeText", "OpenStr", "PeriodStr", "CloseStr", "DateStr", "StatusText" }, new double[] { 140, 160, 80, 100, 100, 100, 120, 80 });
        var allData = DatabaseService.GetReconciliations();
        void RefreshList()
        {
            var list = allData.AsEnumerable();
            if (cmbPartner.SelectedIndex == 1) list = list.Where(x => x.PartnerType == "supplier");
            else if (cmbPartner.SelectedIndex == 2) list = list.Where(x => x.PartnerType == "customer");
            var kw = txtSearch.Text == "搜索往来单位" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(x => x.PartnerName?.ToLower().Contains(kw) ?? false);
            dg.ItemsSource = list.Select(x => new { x.OrderNo, x.PartnerName, TypeText = x.PartnerType == "supplier" ? "供应商" : "客户", OpenStr = $"¥{x.OpeningBalance:N2}", PeriodStr = $"¥{x.PeriodAmount:N2}", CloseStr = $"¥{x.ClosingBalance:N2}", DateStr = x.ReconciliationDate.ToString("yyyy-MM-dd"), StatusText = x.Status == "confirmed" ? "已确认" : "草稿" }).ToList();
        }
        void Refresh() { allData = DatabaseService.GetReconciliations(); RefreshList(); }
        RefreshList();
        cmbPartner.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();

        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog("新建往来对账", 580, 500);
            var mainPanel = new DockPanel();
            var btnBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var btnBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            btnBtns.Children.Add(CreateWhiteButton("取消", (s2, e2) => dialog.Close()));
            var btnSave = CreatePrimaryButton("保  存", null);
            btnBtns.Children.Add(btnSave);
            btnBar.Child = btnBtns;
            DockPanel.SetDock(btnBar, Dock.Bottom); mainPanel.Children.Add(btnBar);

            var formScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
            var form = new StackPanel();

            var spPartnerSel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var lblPSel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            lblPSel.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
            lblPSel.Children.Add(new TextBlock { Text = "往来单位", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            spPartnerSel.Children.Add(lblPSel);
            var cmbPartnerSel = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
            foreach (var n in DatabaseService.GetSuppliers().Select(x => x.Name + " [供应商]")) cmbPartnerSel.Items.Add(n);
            foreach (var n in DatabaseService.GetCustomers().Select(x => x.Name + " [客户]")) cmbPartnerSel.Items.Add(n);
            spPartnerSel.Children.Add(cmbPartnerSel);
            form.Children.Add(spPartnerSel);

            var g1 = new Grid(); g1.ColumnDefinitions.Add(new ColumnDefinition()); g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); g1.ColumnDefinitions.Add(new ColumnDefinition());

            TextBox MkFR(string label, string defVal)
            {
                var sp2 = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                sp2.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
                var tb = new TextBox { Height = 32, Padding = new Thickness(8, 0, 8, 0), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Text = defVal };
                sp2.Children.Add(tb);
                return tb;
            }

            var spOpen = new StackPanel(); var txtOpen = MkFR("期初余额", "0"); spOpen.Children.Add(txtOpen.Parent as UIElement ?? txtOpen);
            var spPeriod = new StackPanel(); var txtPeriod = MkFR("本期发生额", "0"); spPeriod.Children.Add(txtPeriod.Parent as UIElement ?? txtPeriod);
            g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(spOpen, 0); Grid.SetColumn(spOpen, 0); g1.Children.Add(spOpen);
            Grid.SetRow(spPeriod, 0); Grid.SetColumn(spPeriod, 2); g1.Children.Add(spPeriod);

            var spClose = new StackPanel(); var txtClose = MkFR("期末余额", "0"); spClose.Children.Add(txtClose.Parent as UIElement ?? txtClose);
            var spDateR = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            spDateR.Children.Add(new TextBlock { Text = "对账日期", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
            var dpR = new DatePicker { Height = 32, FontSize = 12, SelectedDate = DateTime.Now };
            spDateR.Children.Add(dpR);
            g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(spClose, 1); Grid.SetColumn(spClose, 0); g1.Children.Add(spClose);
            Grid.SetRow(spDateR, 1); Grid.SetColumn(spDateR, 2); g1.Children.Add(spDateR);
            form.Children.Add(g1);

            var txtRemarkR = MkFR("备注", "");
            form.Children.Add(txtRemarkR.Parent as UIElement ?? txtRemarkR);

            btnSave.Click += (s2, e2) =>
            {
                if (string.IsNullOrWhiteSpace(cmbPartnerSel.Text)) { MessageBox.Show("请选择往来单位"); return; }
                var partnerType = cmbPartnerSel.Text.Contains("[供应商]") ? "supplier" : "customer";
                var partnerName = cmbPartnerSel.Text.Replace(" [供应商]", "").Replace(" [客户]", "");
                var rc = new Reconciliation { OrderNo = "RC" + DateTime.Now.ToString("yyyyMMddHHmmss"), PartnerName = partnerName, PartnerType = partnerType, OpeningBalance = decimal.TryParse(txtOpen.Text, out var ob) ? ob : 0, PeriodAmount = decimal.TryParse(txtPeriod.Text, out var pa) ? pa : 0, ClosingBalance = decimal.TryParse(txtClose.Text, out var cb) ? cb : 0, ReconciliationDate = dpR.SelectedDate ?? DateTime.Now, Remark = txtRemarkR.Text, Status = "confirmed", CreatedBy = _currentUser!.Id, CreatedByName = _currentUser.RealName };
                DatabaseService.SaveReconciliation(rc);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "新建对账", rc.OrderNo);
                dialog.Close(); Refresh();
            };
            formScroll.Content = form;
            mainPanel.Children.Add(formScroll);
            SetDialogContent(dialog, mainPanel);
            dialog.ShowDialog();
        };
        container.Children.Add(dg);
        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 客户对账 ====================
    /// <summary>显示客户对账页面</summary>
    private void ShowCustomerReconciliation()
    {
        ShowPartnerReconciliation("customer", "客户", () => DatabaseService.GetCustomers().Select(c => (c.Id, c.Name)).ToList());
    }

    // ==================== 供应商对账 ====================
    /// <summary>显示供应商对账页面</summary>
    private void ShowSupplierReconciliation()
    {
        ShowPartnerReconciliation("supplier", "供应商", () => DatabaseService.GetSuppliers().Select(s => (s.Id, s.Name)).ToList());
    }

    private void ShowPartnerReconciliation(string partnerType, string partnerLabel, Func<List<(int Id, string Name)>> getPartners)
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        // 概览卡片
        var allRec = DatabaseService.GetReconciliations().Where(x => x.PartnerType == partnerType).ToList();
        var overviewPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        void AddOvCard(string title, string val, string color)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 12, 0), MinWidth = 160 };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!, Margin = new Thickness(0, 4, 0, 0) });
            card.Child = sp; overviewPanel.Children.Add(card);
        }
        AddOvCard("对账记录", allRec.Count.ToString(), "#333333");
        AddOvCard("已确认", allRec.Count(x => x.Status == "confirmed").ToString(), "#52C41A");
        AddOvCard("期末余额合计", $"¥{allRec.Sum(x => x.ClosingBalance):N2}", "#00BFBF");
        container.Children.Add(overviewPanel);

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterGrid = new Grid();
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var filterRow1 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        filterRow1.Children.Add(new TextBlock { Text = "日期:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var dpStart = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now.AddMonths(-6) }; filterRow1.Children.Add(dpStart);
        filterRow1.Children.Add(new TextBlock { Text = "~", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) });
        var dpEnd = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now }; filterRow1.Children.Add(dpEnd);
        filterRow1.Children.Add(new TextBlock { Text = "状态:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 6, 0) });
        var cmbStatus = new ComboBox { Width = 100, FontSize = 12, SelectedIndex = 0 };
        cmbStatus.Items.Add("全部"); cmbStatus.Items.Add("已确认"); cmbStatus.Items.Add("草稿");
        filterRow1.Children.Add(cmbStatus);
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = $"搜索{partnerLabel}名称", Margin = new Thickness(20, 0, 0, 0) };
        var searchPh = $"搜索{partnerLabel}名称";
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == searchPh) { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = searchPh; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow1.Children.Add(txtSearch);
        Grid.SetRow(filterRow1, 0); filterGrid.Children.Add(filterRow1);

        var dg = CreateDataGrid(new[] { "对账单号", partnerLabel, "期初余额", "本期发生额", "期末余额", "对账日期", "状态" }, new[] { "OrderNo", "PartnerName", "OpenStr", "PeriodStr", "CloseStr", "DateStr", "StatusText" }, new double[] { 140, 160, 110, 110, 110, 120, 80 });
        void RefreshRecList()
        {
            var list = allRec.AsEnumerable();
            if (dpStart.SelectedDate.HasValue) list = list.Where(x => x.ReconciliationDate >= dpStart.SelectedDate.Value);
            if (dpEnd.SelectedDate.HasValue) list = list.Where(x => x.ReconciliationDate <= dpEnd.SelectedDate.Value.AddDays(1));
            if (cmbStatus.SelectedIndex == 1) list = list.Where(x => x.Status == "confirmed");
            else if (cmbStatus.SelectedIndex == 2) list = list.Where(x => x.Status == "draft");
            var kw = txtSearch.Text == searchPh ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(x => x.PartnerName?.ToLower().Contains(kw) ?? false);
            dg.ItemsSource = list.Select(x => new { x.OrderNo, x.PartnerName, OpenStr = $"¥{x.OpeningBalance:N2}", PeriodStr = $"¥{x.PeriodAmount:N2}", CloseStr = $"¥{x.ClosingBalance:N2}", DateStr = x.ReconciliationDate.ToString("yyyy-MM-dd"), StatusText = x.Status == "confirmed" ? "已确认" : "草稿" }).ToList();
        }
        void Refresh() { allRec = DatabaseService.GetReconciliations().Where(x => x.PartnerType == partnerType).ToList(); RefreshRecList(); }

        var filterRow2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var btnNew = CreatePrimaryButton("新建对账", null);
        filterRow2.Children.Add(btnNew);
        filterRow2.Children.Add(CreateWhiteButton("导出CSV", (s, ev) => {
            if (_currentUser?.IsTopLevel != true) { MessageBox.Show("仅最高管理员可使用数据导出功能", "权限不足"); return; }
            ExportReconciliationCsv(allRec, partnerLabel);
        }));
        filterRow2.Children.Add(CreateWhiteButton("一键对账", (s, ev) => {
            if (MessageBox.Show($"将根据所有{partnerLabel}的收付款记录自动生成对账单，是否继续？", "一键对账", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            var partners = getPartners();
            int count = 0;
            foreach (var (pid, pname) in partners)
            {
                decimal totalAmount;
                if (partnerType == "customer")
                    totalAmount = DatabaseService.GetReceipts().Where(r => r.CustomerName == pname && r.Status == "confirmed").Sum(r => r.Amount);
                else
                    totalAmount = DatabaseService.GetPayments().Where(p => p.SupplierName == pname && p.Status == "confirmed").Sum(p => p.Amount);
                if (totalAmount == 0) continue;
                var existing = allRec.FirstOrDefault(x => x.PartnerName == pname && x.ReconciliationDate.Date == DateTime.Today);
                if (existing != null) continue;
                var rc = new Reconciliation { OrderNo = "DZ" + DateTime.Now.ToString("yyyyMMddHHmmss") + count, PartnerName = pname, PartnerType = partnerType, OpeningBalance = 0, PeriodAmount = totalAmount, ClosingBalance = totalAmount, ReconciliationDate = DateTime.Now, Status = "confirmed", CreatedBy = _currentUser?.Id ?? 0, CreatedByName = _currentUser?.RealName ?? "" };
                DatabaseService.SaveReconciliation(rc);
                count++;
            }
            MessageBox.Show($"已自动生成 {count} 条对账记录");
            allRec = DatabaseService.GetReconciliations().Where(x => x.PartnerType == partnerType).ToList();
            RefreshRecList();
        }));
        Grid.SetRow(filterRow2, 1); filterGrid.Children.Add(filterRow2);
        filterCard.Child = filterGrid;
        container.Children.Add(filterCard);

        RefreshRecList();
        dpStart.SelectedDateChanged += (s, e) => RefreshRecList();
        dpEnd.SelectedDateChanged += (s, e) => RefreshRecList();
        cmbStatus.SelectionChanged += (s, e) => RefreshRecList();
        txtSearch.TextChanged += (s, e) => RefreshRecList();

        btnNew.Click += (s, e) =>
        {
            var dialog = CreateStyledDialog($"新建{partnerLabel}对账", 580, 500);
            var mainPanel = new DockPanel();
            var btnBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
            var btnBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            btnBtns.Children.Add(CreateWhiteButton("取消", (s2, e2) => dialog.Close()));
            var btnSave = CreatePrimaryButton("保  存", null);
            btnBtns.Children.Add(btnSave);
            btnBar.Child = btnBtns;
            DockPanel.SetDock(btnBar, Dock.Bottom); mainPanel.Children.Add(btnBar);

            var formScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
            var form = new StackPanel();

            var spPartnerSel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var lblPSel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            lblPSel.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
            lblPSel.Children.Add(new TextBlock { Text = partnerLabel, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            spPartnerSel.Children.Add(lblPSel);
            var cmbPartnerSel = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
            foreach (var (_, name) in getPartners()) cmbPartnerSel.Items.Add(name);
            spPartnerSel.Children.Add(cmbPartnerSel);
            form.Children.Add(spPartnerSel);

            var g1 = new Grid(); g1.ColumnDefinitions.Add(new ColumnDefinition()); g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); g1.ColumnDefinitions.Add(new ColumnDefinition());

            TextBox MkFR(string label, string defVal)
            {
                var sp2 = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                sp2.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
                var tb = new TextBox { Height = 32, Padding = new Thickness(8, 0, 8, 0), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Text = defVal };
                sp2.Children.Add(tb);
                return tb;
            }

            var spOpen = new StackPanel(); var txtOpen = MkFR("期初余额", "0"); spOpen.Children.Add(txtOpen.Parent as UIElement ?? txtOpen);
            var spPeriod = new StackPanel(); var txtPeriod = MkFR("本期发生额", "0"); spPeriod.Children.Add(txtPeriod.Parent as UIElement ?? txtPeriod);
            g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(spOpen, 0); Grid.SetColumn(spOpen, 0); g1.Children.Add(spOpen);
            Grid.SetRow(spPeriod, 0); Grid.SetColumn(spPeriod, 2); g1.Children.Add(spPeriod);

            var spClose = new StackPanel(); var txtClose = MkFR("期末余额", "0"); spClose.Children.Add(txtClose.Parent as UIElement ?? txtClose);
            var spDateR = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            spDateR.Children.Add(new TextBlock { Text = "对账日期", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
            var dpR = new DatePicker { Height = 32, FontSize = 12, SelectedDate = DateTime.Now };
            spDateR.Children.Add(dpR);
            g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(spClose, 1); Grid.SetColumn(spClose, 0); g1.Children.Add(spClose);
            Grid.SetRow(spDateR, 1); Grid.SetColumn(spDateR, 2); g1.Children.Add(spDateR);
            form.Children.Add(g1);

            var txtRemarkR = MkFR("备注", "");
            form.Children.Add(txtRemarkR.Parent as UIElement ?? txtRemarkR);

            btnSave.Click += (s2, e2) =>
            {
                if (string.IsNullOrWhiteSpace(cmbPartnerSel.Text)) { MessageBox.Show($"请选择{partnerLabel}"); return; }
                var rc = new Reconciliation { OrderNo = "DZ" + DateTime.Now.ToString("yyyyMMddHHmmss"), PartnerName = cmbPartnerSel.Text.Trim(), PartnerType = partnerType, OpeningBalance = decimal.TryParse(txtOpen.Text, out var ob) ? ob : 0, PeriodAmount = decimal.TryParse(txtPeriod.Text, out var pa) ? pa : 0, ClosingBalance = decimal.TryParse(txtClose.Text, out var cb) ? cb : 0, ReconciliationDate = dpR.SelectedDate ?? DateTime.Now, Remark = txtRemarkR.Text, Status = "confirmed", CreatedBy = _currentUser?.Id ?? 0, CreatedByName = _currentUser?.RealName ?? "" };
                DatabaseService.SaveReconciliation(rc);
                if (_currentUser != null) DatabaseService.AddLog(_currentUser.Id, _currentUser.Username, $"新建{partnerLabel}对账", rc.OrderNo);
                dialog.Close(); Refresh();
            };
            formScroll.Content = form;
            mainPanel.Children.Add(formScroll);
            SetDialogContent(dialog, mainPanel);
            dialog.ShowDialog();
        };
        container.Children.Add(dg);
        scroll.Content = container; ContentArea.Content = scroll;
    }

    private void ExportReconciliationCsv(List<Reconciliation> data, string typeLabel)
    {
        var sfd = new Microsoft.Win32.SaveFileDialog { Filter = "CSV Files|*.csv", FileName = $"{typeLabel}对账_{DateTime.Now:yyyyMMdd}" };
        if (sfd.ShowDialog() == true)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"对账单号,{typeLabel},期初余额,本期发生额,期末余额,对账日期,状态,备注");
            foreach (var r in data)
                sb.AppendLine($"\"{r.OrderNo}\",\"{r.PartnerName}\",{r.OpeningBalance},{r.PeriodAmount},{r.ClosingBalance},{r.ReconciliationDate:yyyy-MM-dd},\"{(r.Status == "confirmed" ? "已确认" : "草稿")}\",\"{r.Remark}\"");
            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("导出成功！");
        }
    }

    // ==================== 报损单 ====================
    /// <summary>显示报损单列表页面</summary>
    private void ShowLossOrders()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("报损单", "❌", "记录库存损耗、过期、损坏等报损业务"));
        var dg = CreateDataGrid(new[] { "报损单号", "仓库", "报损原因", "总金额", "日期", "状态" }, new[] { "OrderNo", "WarehouseName", "LossReason", "TotalAmount", "OrderDate", "Status" }, new double[] { 160, 140, 180, 100, 140, 80 });
        void Refresh() => dg.ItemsSource = DatabaseService.GetLossOrders();
        Refresh();

        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        toolbar.Children.Add(CreatePrimaryButton("+ 新增报损单", (s, e) =>
        {
            var dialog = CreateStyledDialog("新增报损单", 500, 400);
            var g = CreateEditGrid(5); int r = 0;
            var cmbWh = AddEditCombo(g, r++, "仓库:");
            var warehouses = DatabaseService.GetWarehouses();
            foreach (var w in warehouses) cmbWh.Items.Add(w.Name);
            var cmbReason = AddEditCombo(g, r++, "报损原因:");
            cmbReason.Items.Add("损坏"); cmbReason.Items.Add("过期"); cmbReason.Items.Add("丢失"); cmbReason.Items.Add("质量问题"); cmbReason.Items.Add("其他");
            cmbReason.SelectedIndex = 0;
            var products = DatabaseService.GetProducts().Where(p => p.IsActive).ToList();
            var cmbProd = AddEditCombo(g, r++, "商品:"); cmbProd.ItemsSource = products.Select(x => $"{x.Code} {x.Name}").ToList();
            var txtQty = AddEditField(g, r++, "报损数量:");
            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            btnPanel.Children.Add(CreateWhiteButton("取消", (s2, e2) => dialog.Close()));
            btnPanel.Children.Add(CreatePrimaryButton("保存", (s2, e2) =>
            {
                try
                {
                    var selProd = products[cmbProd.SelectedIndex >= 0 ? cmbProd.SelectedIndex : 0];
                    int qty = int.TryParse(txtQty.Text, out var q) ? q : 1;
                    var whId = warehouses.FirstOrDefault(w => w.Name == cmbWh.Text)?.Id ?? 1;
                    var order = new LossOrder { OrderNo = "LS" + DateTime.Now.ToString("yyyyMMddHHmmss"), WarehouseId = whId, WarehouseName = cmbWh.Text, LossReason = cmbReason.Text, TotalAmount = qty * selProd.CostPrice, OrderDate = DateTime.Now, Status = "confirmed", CreatedBy = _currentUser!.Id, CreatedByName = _currentUser.RealName };
                    order.Details.Add(new LossDetail { ProductId = selProd.Id, ProductName = selProd.Name, ProductCode = selProd.Code, Unit = selProd.Unit, Quantity = qty, CostPrice = selProd.CostPrice, Amount = qty * selProd.CostPrice });
                    DatabaseService.SaveLossOrder(order);
                    DatabaseService.UpdateInventory(selProd.Id, whId, -qty, selProd.CostPrice);
                    DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "新增报损单", order.OrderNo);
                    dialog.Close(); Refresh();
                }
                catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
            }));
            Grid.SetRow(btnPanel, r); Grid.SetColumnSpan(btnPanel, 2); g.Children.Add(btnPanel);
            SetDialogContent(dialog, g);
            dialog.ShowDialog();
        }));
        container.Children.Add(toolbar);
        container.Children.Add(dg);

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 报溢单 ====================
    /// <summary>显示报溢单列表页面</summary>
    private void ShowGainOrders()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();
        container.Children.Add(CreatePageHeader("报溢单", "✅", "记录库存盘点盈余、盘盈入库等报溢业务"));
        var dg = CreateDataGrid(new[] { "报溢单号", "仓库", "报溢原因", "总金额", "日期", "状态" }, new[] { "OrderNo", "WarehouseName", "GainReason", "TotalAmount", "OrderDate", "Status" }, new double[] { 160, 140, 180, 100, 140, 80 });
        void Refresh() => dg.ItemsSource = DatabaseService.GetGainOrders();
        Refresh();

        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        toolbar.Children.Add(CreatePrimaryButton("+ 新增报溢单", (s, e) =>
        {
            var dialog = CreateStyledDialog("新增报溢单", 500, 400);
            var g = CreateEditGrid(5); int r = 0;
            var cmbWh = AddEditCombo(g, r++, "仓库:");
            var warehouses = DatabaseService.GetWarehouses();
            foreach (var w in warehouses) cmbWh.Items.Add(w.Name);
            var cmbReason = AddEditCombo(g, r++, "报溢原因:");
            cmbReason.Items.Add("盘盈"); cmbReason.Items.Add("生产入库"); cmbReason.Items.Add("退货入库"); cmbReason.Items.Add("其他");
            cmbReason.SelectedIndex = 0;
            var products = DatabaseService.GetProducts().Where(p => p.IsActive).ToList();
            var cmbProd = AddEditCombo(g, r++, "商品:"); cmbProd.ItemsSource = products.Select(x => $"{x.Code} {x.Name}").ToList();
            var txtQty = AddEditField(g, r++, "报溢数量:");
            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            btnPanel.Children.Add(CreateWhiteButton("取消", (s2, e2) => dialog.Close()));
            btnPanel.Children.Add(CreatePrimaryButton("保存", (s2, e2) =>
            {
                try
                {
                    var selProd = products[cmbProd.SelectedIndex >= 0 ? cmbProd.SelectedIndex : 0];
                    int qty = int.TryParse(txtQty.Text, out var q) ? q : 1;
                    var whId = warehouses.FirstOrDefault(w => w.Name == cmbWh.Text)?.Id ?? 1;
                    var order = new GainOrder { OrderNo = "GN" + DateTime.Now.ToString("yyyyMMddHHmmss"), WarehouseId = whId, WarehouseName = cmbWh.Text, GainReason = cmbReason.Text, TotalAmount = qty * selProd.CostPrice, OrderDate = DateTime.Now, Status = "confirmed", CreatedBy = _currentUser!.Id, CreatedByName = _currentUser.RealName };
                    order.Details.Add(new GainDetail { ProductId = selProd.Id, ProductName = selProd.Name, ProductCode = selProd.Code, Unit = selProd.Unit, Quantity = qty, CostPrice = selProd.CostPrice, Amount = qty * selProd.CostPrice });
                    DatabaseService.SaveGainOrder(order);
                    DatabaseService.UpdateInventory(selProd.Id, whId, qty, selProd.CostPrice);
                    DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, "新增报溢单", order.OrderNo);
                    dialog.Close(); Refresh();
                }
                catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
            }));
            Grid.SetRow(btnPanel, r); Grid.SetColumnSpan(btnPanel, 2); g.Children.Add(btnPanel);
            SetDialogContent(dialog, g);
            dialog.ShowDialog();
        }));
        container.Children.Add(toolbar);
        container.Children.Add(dg);

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 收款管理 ====================
    /// <summary>显示收款单列表页面</summary>
    private void ShowReceipts()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterGrid = new Grid();
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var filterRow1 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        filterRow1.Children.Add(new TextBlock { Text = "日期:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var dpStart = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now.AddMonths(-3) }; filterRow1.Children.Add(dpStart);
        filterRow1.Children.Add(new TextBlock { Text = "~", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) });
        var dpEnd = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now }; filterRow1.Children.Add(dpEnd);
        filterRow1.Children.Add(new TextBlock { Text = "状态:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 6, 0) });
        var cmbStatus = new ComboBox { Width = 100, FontSize = 12, SelectedIndex = 0 };
        cmbStatus.Items.Add("全部"); cmbStatus.Items.Add("草稿"); cmbStatus.Items.Add("已确认"); cmbStatus.Items.Add("已取消");
        filterRow1.Children.Add(cmbStatus);
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索编号/客户", Margin = new Thickness(20, 0, 0, 0) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索编号/客户") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索编号/客户"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow1.Children.Add(txtSearch);
        Grid.SetRow(filterRow1, 0); filterGrid.Children.Add(filterRow1);
        var filterRow2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var btnNew = CreatePrimaryButton("新增收款", null);
        filterRow2.Children.Add(btnNew);
        filterRow2.Children.Add(CreateWhiteButton("导出CSV", (s, ev) => { if (_currentUser?.IsTopLevel != true) { MessageBox.Show("仅最高管理员可使用数据导出功能", "权限不足"); return; } ExportReceiptsCsv(DatabaseService.GetReceipts()); }));
        Grid.SetRow(filterRow2, 1); filterGrid.Children.Add(filterRow2);
        filterCard.Child = filterGrid;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "收款编号", "客户", "关联销售单", "金额", "结算方式", "收款日期", "状态" }, new[] { "ReceiptNo", "CustomerName", "SalesOrderNo", "AmountStr", "PayMethod", "DateStr", "StatusText" }, new double[] { 140, 140, 140, 100, 100, 120, 80 });
        var allReceipts = DatabaseService.GetReceipts();
        void RefreshList()
        {
            var list = allReceipts.AsEnumerable();
            if (dpStart.SelectedDate.HasValue) list = list.Where(r2 => r2.ReceiptDate >= dpStart.SelectedDate.Value);
            if (dpEnd.SelectedDate.HasValue) list = list.Where(r2 => r2.ReceiptDate <= dpEnd.SelectedDate.Value.AddDays(1));
            var statusIdx = cmbStatus.SelectedIndex;
            if (statusIdx == 1) list = list.Where(r2 => r2.Status == "draft");
            else if (statusIdx == 2) list = list.Where(r2 => r2.Status == "confirmed");
            else if (statusIdx == 3) list = list.Where(r2 => r2.Status == "cancelled");
            var kw = txtSearch.Text == "搜索编号/客户" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(r2 => (r2.ReceiptNo?.ToLower().Contains(kw) ?? false) || (r2.CustomerName?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(r2 => new { r2.Id, r2.ReceiptNo, r2.CustomerName, r2.SalesOrderNo, AmountStr = $"¥{r2.Amount:N2}", r2.PayMethod, DateStr = r2.ReceiptDate.ToString("yyyy-MM-dd"), StatusText = r2.Status == "confirmed" ? "已确认" : r2.Status == "cancelled" ? "已取消" : "草稿" }).ToList();
        }
        void Refresh() { allReceipts = DatabaseService.GetReceipts(); RefreshList(); }
        RefreshList();
        dpStart.SelectedDateChanged += (s, e) => RefreshList();
        dpEnd.SelectedDateChanged += (s, e) => RefreshList();
        cmbStatus.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();
        btnNew.Click += (s, ev) => { ShowReceiptEdit(null, Refresh); };
        dg.MouseDoubleClick += (s, e) =>
        {
            if (dg.SelectedItem != null)
            {
                var id = (int)((dynamic)dg.SelectedItem).Id;
                var rc = allReceipts.FirstOrDefault(x => x.Id == id);
                if (rc != null) ShowReceiptEdit(rc, Refresh);
            }
        };
        container.Children.Add(dg);
        scroll.Content = container; ContentArea.Content = scroll;
    }

    private void ShowReceiptEdit(Receipt? r, Action refresh)
    {
        var isNew = r == null;
        var receipt = r ?? new Receipt();
        var dialog = CreateStyledDialog(isNew ? "新增收款" : "编辑收款", 580, 520);
        var mainPanel = new DockPanel();

        var btnBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
        var btnBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        string? receiptAttachPath = receipt.AttachmentPath;
        var txtRecAttachLabel = new TextBlock { Text = string.IsNullOrEmpty(receiptAttachPath) ? "" : System.IO.Path.GetFileName(receiptAttachPath), FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), MaxWidth = 160 };
        btnBtns.Children.Add(txtRecAttachLabel);
        btnBtns.Children.Add(CreateWhiteButton("上传附件", (sa, ea) => {
            var ofd = new OpenFileDialog { Title = "选择附件", Filter = "所有文件|*.*|PDF|*.pdf|图片|*.jpg;*.png;*.bmp|Word|*.docx;*.doc|Excel|*.xlsx;*.xls" };
            if (ofd.ShowDialog() == true) { receiptAttachPath = ofd.FileName; txtRecAttachLabel.Text = System.IO.Path.GetFileName(ofd.FileName); }
        }));
        btnBtns.Children.Add(CreateWhiteButton("取消", (s2, e2) => dialog.Close()));
        var btnSave = CreatePrimaryButton("保  存", null);
        btnBtns.Children.Add(btnSave);
        btnBar.Child = btnBtns;
        DockPanel.SetDock(btnBar, Dock.Bottom);
        mainPanel.Children.Add(btnBar);

        var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
        var form = new StackPanel();
        var g1 = new Grid(); g1.ColumnDefinitions.Add(new ColumnDefinition()); g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); g1.ColumnDefinitions.Add(new ColumnDefinition());

        var spCust = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var lblCust = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        lblCust.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
        lblCust.Children.Add(new TextBlock { Text = "客户", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
        spCust.Children.Add(lblCust);
        var cmbCust = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
        var customers = DatabaseService.GetCustomers();
        cmbCust.ItemsSource = customers; cmbCust.DisplayMemberPath = "Name"; cmbCust.SelectedValuePath = "Id";
        if (receipt.CustomerId > 0) cmbCust.SelectedValue = receipt.CustomerId;
        spCust.Children.Add(cmbCust);

        var spOrder = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        spOrder.Children.Add(new TextBlock { Text = "关联销售单", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
        var cmbOrder = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
        var salesOrders = DatabaseService.GetSalesOrders().Where(o => o.CustomerId == receipt.CustomerId).ToList();
        cmbOrder.ItemsSource = salesOrders; cmbOrder.DisplayMemberPath = "OrderNo"; cmbOrder.SelectedValuePath = "Id";
        if (receipt.SalesOrderId > 0) cmbOrder.SelectedValue = receipt.SalesOrderId;
        cmbCust.SelectionChanged += (s, ev) => { if (cmbCust.SelectedValue is int custId) { cmbOrder.ItemsSource = DatabaseService.GetSalesOrders().Where(o => o.CustomerId == custId).ToList(); cmbOrder.SelectedIndex = -1; } };
        spOrder.Children.Add(cmbOrder);

        g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(spCust, 0); Grid.SetColumn(spCust, 0); g1.Children.Add(spCust);
        Grid.SetRow(spOrder, 0); Grid.SetColumn(spOrder, 2); g1.Children.Add(spOrder);

        TextBox MkF2(string label, bool req, string ph)
        {
            var sp2 = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var lbl2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            if (req) lbl2.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
            lbl2.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            sp2.Children.Add(lbl2);
            var tb = new TextBox { Height = 32, Padding = new Thickness(8, 0, 8, 0), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = ph };
            tb.GotFocus += (s3, e3) => { if (tb.Text == ph) { tb.Text = ""; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
            tb.LostFocus += (s3, e3) => { if (string.IsNullOrWhiteSpace(tb.Text)) { tb.Text = ph; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
            sp2.Children.Add(tb);
            return tb;
        }
        var spAmt = new StackPanel(); var txtAmount = MkF2("金额", true, "请输入金额"); spAmt.Children.Add(txtAmount.Parent as UIElement ?? txtAmount);
        if (receipt.Amount > 0) { txtAmount.Text = receipt.Amount.ToString("F2"); txtAmount.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); }
        var spMethod = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        spMethod.Children.Add(new TextBlock { Text = "结算方式", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
        var cmbMethod = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
        cmbMethod.Items.Add("银行转账"); cmbMethod.Items.Add("现金"); cmbMethod.Items.Add("微信"); cmbMethod.Items.Add("支付宝"); cmbMethod.Items.Add("支票");
        cmbMethod.Text = receipt.PayMethod;
        spMethod.Children.Add(cmbMethod);
        g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(spAmt, 1); Grid.SetColumn(spAmt, 0); g1.Children.Add(spAmt);
        Grid.SetRow(spMethod, 1); Grid.SetColumn(spMethod, 2); g1.Children.Add(spMethod);

        var spDate = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        spDate.Children.Add(new TextBlock { Text = "收款日期", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
        var dpDate = new DatePicker { Height = 32, FontSize = 12, SelectedDate = receipt.ReceiptDate == default ? DateTime.Now : receipt.ReceiptDate };
        spDate.Children.Add(dpDate);
        var spSt = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        spSt.Children.Add(new TextBlock { Text = "状态", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
        var cmbSt = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
        cmbSt.Items.Add("draft"); cmbSt.Items.Add("confirmed"); cmbSt.Items.Add("cancelled"); cmbSt.Text = string.IsNullOrEmpty(receipt.Status) ? "confirmed" : receipt.Status;
        spSt.Children.Add(cmbSt);
        g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(spDate, 2); Grid.SetColumn(spDate, 0); g1.Children.Add(spDate);
        Grid.SetRow(spSt, 2); Grid.SetColumn(spSt, 2); g1.Children.Add(spSt);
        form.Children.Add(g1);

        var txtRemark = MkF2("备注", false, "请输入");
        if (!string.IsNullOrEmpty(receipt.Remark)) { txtRemark.Text = receipt.Remark; txtRemark.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); }
        form.Children.Add(txtRemark.Parent as UIElement ?? txtRemark);

        string RdF(TextBox tb, string ph) => tb.Text == ph ? "" : tb.Text.Trim();
        btnSave.Click += (s2, e2) =>
        {
            if (cmbCust.SelectedValue == null) { MessageBox.Show("请选择客户"); return; }
            if (!decimal.TryParse(RdF(txtAmount, "请输入金额"), out var amt) || amt <= 0) { MessageBox.Show("请输入正确的金额"); return; }
            receipt.ReceiptNo = isNew ? "RC" + DateTime.Now.ToString("yyyyMMddHHmmss") : receipt.ReceiptNo;
            receipt.CustomerId = (int)cmbCust.SelectedValue;
            receipt.CustomerName = ((Customer)cmbCust.SelectedItem).Name;
            receipt.SalesOrderId = cmbOrder.SelectedValue as int?;
            receipt.SalesOrderNo = cmbOrder.SelectedValue != null ? ((SalesOrder)cmbOrder.SelectedItem).OrderNo : null;
            receipt.Amount = amt; receipt.PayMethod = cmbMethod.Text;
            receipt.ReceiptDate = dpDate.SelectedDate ?? DateTime.Now;
            receipt.Status = cmbSt.Text; receipt.Remark = RdF(txtRemark, "请输入");
            receipt.AttachmentPath = receiptAttachPath;
            receipt.CreatedBy = _currentUser?.Id ?? 0; receipt.CreatedByName = _currentUser?.Username ?? "";
            if (isNew) receipt.CreatedAt = DateTime.Now;
            DatabaseService.SaveReceipt(receipt);
            if (_currentUser != null) DatabaseService.AddLog(_currentUser.Id, _currentUser.Username, isNew ? "新增收款单" : "编辑收款单", receipt.ReceiptNo);
            dialog.Close(); refresh();
        };
        scrollInner.Content = form;
        mainPanel.Children.Add(scrollInner);
        SetDialogContent(dialog, mainPanel);
        dialog.ShowDialog();
    }

    private void ExportReceiptsCsv(List<Receipt> receipts)
    {
        var sfd = new Microsoft.Win32.SaveFileDialog { Filter = "CSV Files|*.csv", FileName = "收款记录_" + DateTime.Now.ToString("yyyyMMdd") };
        if (sfd.ShowDialog() == true)
        {
            var sb = new StringBuilder();
            sb.AppendLine("收款编号,客户,关联销售单,金额,结算方式,收款日期,状态,备注");
            foreach (var r in receipts)
                sb.AppendLine($"\"{r.ReceiptNo}\",\"{r.CustomerName}\",\"{r.SalesOrderNo}\",{r.Amount},\"{r.PayMethod}\",{r.ReceiptDate:yyyy-MM-dd},\"{r.Status}\",\"{r.Remark}\"");
            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("导出成功！");
        }
    }

    // ==================== 付款管理 ====================
    /// <summary>显示付款单列表页面</summary>
    private void ShowPayments()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterGrid = new Grid();
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        filterGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var filterRow1 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        filterRow1.Children.Add(new TextBlock { Text = "日期:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var dpStart = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now.AddMonths(-3) }; filterRow1.Children.Add(dpStart);
        filterRow1.Children.Add(new TextBlock { Text = "~", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) });
        var dpEnd = new DatePicker { FontSize = 12, Width = 120, SelectedDate = DateTime.Now }; filterRow1.Children.Add(dpEnd);
        filterRow1.Children.Add(new TextBlock { Text = "状态:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 6, 0) });
        var cmbStatus = new ComboBox { Width = 100, FontSize = 12, SelectedIndex = 0 };
        cmbStatus.Items.Add("全部"); cmbStatus.Items.Add("草稿"); cmbStatus.Items.Add("已确认"); cmbStatus.Items.Add("已取消");
        filterRow1.Children.Add(cmbStatus);
        var txtSearch = new TextBox { Width = 180, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索编号/供应商", Margin = new Thickness(20, 0, 0, 0) };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索编号/供应商") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索编号/供应商"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow1.Children.Add(txtSearch);
        Grid.SetRow(filterRow1, 0); filterGrid.Children.Add(filterRow1);
        var filterRow2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var btnNew = CreatePrimaryButton("新增付款", null);
        filterRow2.Children.Add(btnNew);
        filterRow2.Children.Add(CreateWhiteButton("导出CSV", (s, ev) => { if (_currentUser?.IsTopLevel != true) { MessageBox.Show("仅最高管理员可使用数据导出功能", "权限不足"); return; } ExportPaymentsCsv(DatabaseService.GetPayments()); }));
        Grid.SetRow(filterRow2, 1); filterGrid.Children.Add(filterRow2);
        filterCard.Child = filterGrid;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "付款编号", "供应商", "关联采购单", "金额", "结算方式", "付款日期", "状态" }, new[] { "PaymentNo", "SupplierName", "PurchaseOrderNo", "AmountStr", "PayMethod", "DateStr", "StatusText" }, new double[] { 140, 140, 140, 100, 100, 120, 80 });
        var allPayments = DatabaseService.GetPayments();
        void RefreshList()
        {
            var list = allPayments.AsEnumerable();
            if (dpStart.SelectedDate.HasValue) list = list.Where(p2 => p2.PaymentDate >= dpStart.SelectedDate.Value);
            if (dpEnd.SelectedDate.HasValue) list = list.Where(p2 => p2.PaymentDate <= dpEnd.SelectedDate.Value.AddDays(1));
            var statusIdx = cmbStatus.SelectedIndex;
            if (statusIdx == 1) list = list.Where(p2 => p2.Status == "draft");
            else if (statusIdx == 2) list = list.Where(p2 => p2.Status == "confirmed");
            else if (statusIdx == 3) list = list.Where(p2 => p2.Status == "cancelled");
            var kw = txtSearch.Text == "搜索编号/供应商" ? "" : txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(kw)) list = list.Where(p2 => (p2.PaymentNo?.ToLower().Contains(kw) ?? false) || (p2.SupplierName?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.Select(p2 => new { p2.Id, p2.PaymentNo, p2.SupplierName, p2.PurchaseOrderNo, AmountStr = $"¥{p2.Amount:N2}", p2.PayMethod, DateStr = p2.PaymentDate.ToString("yyyy-MM-dd"), StatusText = p2.Status == "confirmed" ? "已确认" : p2.Status == "cancelled" ? "已取消" : "草稿" }).ToList();
        }
        void Refresh() { allPayments = DatabaseService.GetPayments(); RefreshList(); }
        RefreshList();
        dpStart.SelectedDateChanged += (s, e) => RefreshList();
        dpEnd.SelectedDateChanged += (s, e) => RefreshList();
        cmbStatus.SelectionChanged += (s, e) => RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();
        btnNew.Click += (s, ev) => { ShowPaymentEdit(null, Refresh); };
        dg.MouseDoubleClick += (s, e) =>
        {
            if (dg.SelectedItem != null)
            {
                var id = (int)((dynamic)dg.SelectedItem).Id;
                var pm = allPayments.FirstOrDefault(x => x.Id == id);
                if (pm != null) ShowPaymentEdit(pm, Refresh);
            }
        };
        container.Children.Add(dg);
        scroll.Content = container; ContentArea.Content = scroll;
    }

    private void ShowPaymentEdit(Payment? p, Action refresh)
    {
        var isNew = p == null;
        var payment = p ?? new Payment();
        var dialog = CreateStyledDialog(isNew ? "新增付款" : "编辑付款", 580, 520);
        var mainPanel = new DockPanel();

        var btnBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
        var btnBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        string? payAttachPath = payment.AttachmentPath;
        var txtPayAttachLabel = new TextBlock { Text = string.IsNullOrEmpty(payAttachPath) ? "" : System.IO.Path.GetFileName(payAttachPath), FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), MaxWidth = 160 };
        btnBtns.Children.Add(txtPayAttachLabel);
        btnBtns.Children.Add(CreateWhiteButton("上传附件", (sa, ea) => {
            var ofd = new OpenFileDialog { Title = "选择附件", Filter = "所有文件|*.*|PDF|*.pdf|图片|*.jpg;*.png;*.bmp|Word|*.docx;*.doc|Excel|*.xlsx;*.xls" };
            if (ofd.ShowDialog() == true) { payAttachPath = ofd.FileName; txtPayAttachLabel.Text = System.IO.Path.GetFileName(ofd.FileName); }
        }));
        btnBtns.Children.Add(CreateWhiteButton("取消", (s2, e2) => dialog.Close()));
        var btnSave = CreatePrimaryButton("保  存", null);
        btnBtns.Children.Add(btnSave);
        btnBar.Child = btnBtns;
        DockPanel.SetDock(btnBar, Dock.Bottom);
        mainPanel.Children.Add(btnBar);

        var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
        var form = new StackPanel();
        var g1 = new Grid(); g1.ColumnDefinitions.Add(new ColumnDefinition()); g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); g1.ColumnDefinitions.Add(new ColumnDefinition());

        var spSupp = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var lblSupp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        lblSupp.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
        lblSupp.Children.Add(new TextBlock { Text = "供应商", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
        spSupp.Children.Add(lblSupp);
        var cmbSupp = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
        var suppliers = DatabaseService.GetSuppliers();
        cmbSupp.ItemsSource = suppliers; cmbSupp.DisplayMemberPath = "Name"; cmbSupp.SelectedValuePath = "Id";
        if (payment.SupplierId > 0) cmbSupp.SelectedValue = payment.SupplierId;
        spSupp.Children.Add(cmbSupp);

        var spOrder = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        spOrder.Children.Add(new TextBlock { Text = "关联采购单", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
        var cmbOrder = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
        var purchaseOrders = DatabaseService.GetPurchaseOrders().Where(o => o.SupplierId == payment.SupplierId).ToList();
        cmbOrder.ItemsSource = purchaseOrders; cmbOrder.DisplayMemberPath = "OrderNo"; cmbOrder.SelectedValuePath = "Id";
        if (payment.PurchaseOrderId > 0) cmbOrder.SelectedValue = payment.PurchaseOrderId;
        cmbSupp.SelectionChanged += (s, ev) => { if (cmbSupp.SelectedValue is int suppId) { cmbOrder.ItemsSource = DatabaseService.GetPurchaseOrders().Where(o => o.SupplierId == suppId).ToList(); cmbOrder.SelectedIndex = -1; } };
        spOrder.Children.Add(cmbOrder);

        g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(spSupp, 0); Grid.SetColumn(spSupp, 0); g1.Children.Add(spSupp);
        Grid.SetRow(spOrder, 0); Grid.SetColumn(spOrder, 2); g1.Children.Add(spOrder);

        TextBox MkF3(string label, bool req, string ph)
        {
            var sp2 = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var lbl2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            if (req) lbl2.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
            lbl2.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            sp2.Children.Add(lbl2);
            var tb = new TextBox { Height = 32, Padding = new Thickness(8, 0, 8, 0), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = ph };
            tb.GotFocus += (s3, e3) => { if (tb.Text == ph) { tb.Text = ""; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
            tb.LostFocus += (s3, e3) => { if (string.IsNullOrWhiteSpace(tb.Text)) { tb.Text = ph; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
            sp2.Children.Add(tb);
            return tb;
        }
        var spAmt = new StackPanel(); var txtAmount = MkF3("金额", true, "请输入金额"); spAmt.Children.Add(txtAmount.Parent as UIElement ?? txtAmount);
        if (payment.Amount > 0) { txtAmount.Text = payment.Amount.ToString("F2"); txtAmount.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); }
        var spMethod = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        spMethod.Children.Add(new TextBlock { Text = "结算方式", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
        var cmbMethod = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
        cmbMethod.Items.Add("银行转账"); cmbMethod.Items.Add("现金"); cmbMethod.Items.Add("微信"); cmbMethod.Items.Add("支付宝"); cmbMethod.Items.Add("支票");
        cmbMethod.Text = payment.PayMethod;
        spMethod.Children.Add(cmbMethod);
        g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(spAmt, 1); Grid.SetColumn(spAmt, 0); g1.Children.Add(spAmt);
        Grid.SetRow(spMethod, 1); Grid.SetColumn(spMethod, 2); g1.Children.Add(spMethod);

        var spDate = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        spDate.Children.Add(new TextBlock { Text = "付款日期", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
        var dpDate = new DatePicker { Height = 32, FontSize = 12, SelectedDate = payment.PaymentDate == default ? DateTime.Now : payment.PaymentDate };
        spDate.Children.Add(dpDate);
        var spSt = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        spSt.Children.Add(new TextBlock { Text = "状态", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 4) });
        var cmbSt = new ComboBox { Height = 32, FontSize = 13, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
        cmbSt.Items.Add("draft"); cmbSt.Items.Add("confirmed"); cmbSt.Items.Add("cancelled"); cmbSt.Text = string.IsNullOrEmpty(payment.Status) ? "confirmed" : payment.Status;
        spSt.Children.Add(cmbSt);
        g1.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(spDate, 2); Grid.SetColumn(spDate, 0); g1.Children.Add(spDate);
        Grid.SetRow(spSt, 2); Grid.SetColumn(spSt, 2); g1.Children.Add(spSt);
        form.Children.Add(g1);

        var txtRemark = MkF3("备注", false, "请输入");
        if (!string.IsNullOrEmpty(payment.Remark)) { txtRemark.Text = payment.Remark; txtRemark.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); }
        form.Children.Add(txtRemark.Parent as UIElement ?? txtRemark);

        string RdF(TextBox tb, string ph) => tb.Text == ph ? "" : tb.Text.Trim();
        btnSave.Click += (s2, e2) =>
        {
            if (cmbSupp.SelectedValue == null) { MessageBox.Show("请选择供应商"); return; }
            if (!decimal.TryParse(RdF(txtAmount, "请输入金额"), out var amt) || amt <= 0) { MessageBox.Show("请输入正确的金额"); return; }
            payment.PaymentNo = isNew ? "PY" + DateTime.Now.ToString("yyyyMMddHHmmss") : payment.PaymentNo;
            payment.SupplierId = (int)cmbSupp.SelectedValue;
            payment.SupplierName = ((Supplier)cmbSupp.SelectedItem).Name;
            payment.PurchaseOrderId = cmbOrder.SelectedValue as int?;
            payment.PurchaseOrderNo = cmbOrder.SelectedValue != null ? ((PurchaseOrder)cmbOrder.SelectedItem).OrderNo : null;
            payment.Amount = amt; payment.PayMethod = cmbMethod.Text;
            payment.PaymentDate = dpDate.SelectedDate ?? DateTime.Now;
            payment.Status = cmbSt.Text; payment.Remark = RdF(txtRemark, "请输入");
            payment.AttachmentPath = payAttachPath;
            payment.CreatedBy = _currentUser?.Id ?? 0; payment.CreatedByName = _currentUser?.Username ?? "";
            if (isNew) payment.CreatedAt = DateTime.Now;
            DatabaseService.SavePayment(payment);
            if (_currentUser != null) DatabaseService.AddLog(_currentUser.Id, _currentUser.Username, isNew ? "新增付款单" : "编辑付款单", payment.PaymentNo);
            dialog.Close(); refresh();
        };
        scrollInner.Content = form;
        mainPanel.Children.Add(scrollInner);
        SetDialogContent(dialog, mainPanel);
        dialog.ShowDialog();
    }

    private void ExportPaymentsCsv(List<Payment> payments)
    {
        var sfd = new Microsoft.Win32.SaveFileDialog { Filter = "CSV Files|*.csv", FileName = "付款记录_" + DateTime.Now.ToString("yyyyMMdd") };
        if (sfd.ShowDialog() == true)
        {
            var sb = new StringBuilder();
            sb.AppendLine("付款编号,供应商,关联采购单,金额,结算方式,付款日期,状态,备注");
            foreach (var p in payments)
                sb.AppendLine($"\"{p.PaymentNo}\",\"{p.SupplierName}\",\"{p.PurchaseOrderNo}\",{p.Amount},\"{p.PayMethod}\",{p.PaymentDate:yyyy-MM-dd},\"{p.Status}\",\"{p.Remark}\"");
            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("导出成功！");
        }
    }

    // ==================== 结算账户管理 ====================
    /// <summary>显示结算账户管理页面</summary>
    private void ShowAccounts()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        var accounts = DatabaseService.GetAccounts();

        // 概览卡片
        var overviewPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        decimal totalBalance = accounts.Sum(a => a.Balance);
        decimal bankBalance = accounts.Where(a => a.AccountType == "银行账户").Sum(a => a.Balance);
        decimal cashBalance = accounts.Where(a => a.AccountType == "现金").Sum(a => a.Balance);
        void AddOvCard(string title, string val, string color)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 12, 0), MinWidth = 160 };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!, Margin = new Thickness(0, 4, 0, 0) });
            card.Child = sp; overviewPanel.Children.Add(card);
        }
        AddOvCard("账户总数", accounts.Count.ToString(), "#333333");
        AddOvCard("总余额", $"¥{totalBalance:N2}", "#00BFBF");
        AddOvCard("银行存款", $"¥{bankBalance:N2}", "#333333");
        AddOvCard("现金", $"¥{cashBalance:N2}", "#52C41A");
        container.Children.Add(overviewPanel);

        // 筛选卡片
        var filterCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 12) };
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var txtSearch = new TextBox { Width = 220, Height = 30, FontSize = 12, Padding = new Thickness(8, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = "搜索账户名称/账号" };
        txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "搜索账户名称/账号") { txtSearch.Text = ""; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
        txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "搜索账户名称/账号"; txtSearch.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
        filterRow.Children.Add(txtSearch);
        filterRow.Children.Add(new TextBlock { Text = "类型:", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 6, 0) });
        var cmbType = new ComboBox { Width = 100, FontSize = 12, SelectedIndex = 0 };
        cmbType.Items.Add("全部"); cmbType.Items.Add("银行账户"); cmbType.Items.Add("现金"); cmbType.Items.Add("微信"); cmbType.Items.Add("支付宝");
        filterRow.Children.Add(cmbType);
        var btnNew = CreatePrimaryButton("新增账户", null); btnNew.Margin = new Thickness(12, 0, 0, 0);
        filterRow.Children.Add(btnNew);
        filterCard.Child = filterRow;
        container.Children.Add(filterCard);

        var dg = CreateDataGrid(new[] { "账户名称", "账号", "账户类型", "余额", "备注" }, new[] { "Name", "AccountNo", "AccountType", "Balance", "Remark" }, new double[] { 150, 180, 100, 130, 200 });
        void RefreshList()
        {
            var kw = txtSearch.Text == "搜索账户名称/账号" ? "" : txtSearch.Text.Trim().ToLower();
            var list = accounts.AsEnumerable();
            if (cmbType.SelectedIndex > 0) list = list.Where(a => a.AccountType == cmbType.SelectedItem?.ToString());
            if (!string.IsNullOrEmpty(kw)) list = list.Where(a => (a.Name?.ToLower().Contains(kw) ?? false) || (a.AccountNo?.ToLower().Contains(kw) ?? false));
            dg.ItemsSource = list.ToList();
        }
        void Refresh() { accounts = DatabaseService.GetAccounts(); RefreshList(); }
        RefreshList();
        txtSearch.TextChanged += (s, e) => RefreshList();
        cmbType.SelectionChanged += (s, e) => RefreshList();
        btnNew.Click += (s, e) => ShowAccountEdit(null, Refresh);
        dg.MouseDoubleClick += (s, e) => { if (dg.SelectedItem is Account ac) ShowAccountEdit(ac, Refresh); };
        container.Children.Add(dg);

        scroll.Content = container; ContentArea.Content = scroll;
    }

    private void ShowAccountEdit(Account? a, Action refresh)
    {
        var dialog = CreateStyledDialog(a == null ? "新增账户" : "编辑账户", 520, 420);
        var mainPanel = new DockPanel();

        var btnBar = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 10) };
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        btnPanel.Children.Add(CreateWhiteButton("取消", (s2, e2) => dialog.Close()));
        var btnSave = CreatePrimaryButton("保  存", null);
        btnPanel.Children.Add(btnSave);
        btnBar.Child = btnPanel;
        DockPanel.SetDock(btnBar, Dock.Bottom);
        mainPanel.Children.Add(btnBar);

        var scrollInner = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 16, 24, 16) };
        var form = new StackPanel();
        var g1 = new Grid(); g1.ColumnDefinitions.Add(new ColumnDefinition()); g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); g1.ColumnDefinitions.Add(new ColumnDefinition());

        TextBox MkF(string label, bool required, string placeholder)
        {
            var sp2 = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var lbl = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            if (required) lbl.Children.Add(new TextBlock { Text = "*", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 2, 0), FontSize = 13 });
            lbl.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            sp2.Children.Add(lbl);
            var tb = new TextBox { Height = 32, Padding = new Thickness(8, 0, 8, 0), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xD9, 0xD9)), BorderThickness = new Thickness(1), Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)), Text = placeholder };
            tb.GotFocus += (s3, e3) => { if (tb.Text == placeholder) { tb.Text = ""; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } };
            tb.LostFocus += (s3, e3) => { if (string.IsNullOrWhiteSpace(tb.Text)) { tb.Text = placeholder; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)); } };
            sp2.Children.Add(tb);
            return tb;
        }
        void AddRow(Grid g, int row2, UIElement left, UIElement right) { g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Grid.SetRow(left, row2); Grid.SetColumn(left, 0); g.Children.Add(left); Grid.SetRow(right, row2); Grid.SetColumn(right, 2); g.Children.Add(right); }

        var spName = new StackPanel(); var spNo = new StackPanel();
        var txtName = MkF("账户名称", true, "请输入"); spName.Children.Add(txtName.Parent as UIElement ?? txtName);
        var txtNo = MkF("账号", false, "请输入账号"); spNo.Children.Add(txtNo.Parent as UIElement ?? txtNo);
        AddRow(g1, 0, spName, spNo);

        var spType = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var lblType = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        lblType.Children.Add(new TextBlock { Text = "账户类型", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
        spType.Children.Add(lblType);
        var cmbAccountType = new ComboBox { Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, IsEditable = true };
        cmbAccountType.Items.Add("银行账户"); cmbAccountType.Items.Add("现金"); cmbAccountType.Items.Add("微信"); cmbAccountType.Items.Add("支付宝");
        spType.Children.Add(cmbAccountType);

        var spBalance = new StackPanel();
        var txtBalance = MkF("余额", false, "0.00"); spBalance.Children.Add(txtBalance.Parent as UIElement ?? txtBalance);
        AddRow(g1, 1, spType, spBalance);
        form.Children.Add(g1);

        var txtRemark = MkF("备注", false, "请输入");
        var spRemark = txtRemark.Parent as UIElement ?? txtRemark;
        form.Children.Add(spRemark);

        void SetF(TextBox tb, string? val, string ph) { if (!string.IsNullOrEmpty(val)) { tb.Text = val; tb.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)); } }
        if (a != null) { SetF(txtName, a.Name, ""); SetF(txtNo, a.AccountNo, ""); cmbAccountType.Text = a.AccountType; SetF(txtBalance, a.Balance.ToString("F2"), ""); SetF(txtRemark, a.Remark, ""); }
        string RdF(TextBox tb, string ph) => tb.Text == ph ? "" : tb.Text.Trim();

        btnSave.Click += (s2, e2) =>
        {
            if (string.IsNullOrWhiteSpace(RdF(txtName, "请输入"))) { MessageBox.Show("请输入账户名称", "提示"); return; }
            try
            {
                var account = a ?? new Account(); account.Name = RdF(txtName, "请输入"); account.AccountNo = RdF(txtNo, "请输入账号"); account.AccountType = cmbAccountType.Text;
                account.Balance = decimal.TryParse(RdF(txtBalance, "0.00"), out var bal) ? bal : 0; account.Remark = RdF(txtRemark, "请输入");
                DatabaseService.SaveAccount(account);
                DatabaseService.AddLog(_currentUser!.Id, _currentUser.Username, a == null ? "新增结算账户" : "编辑结算账户", account.Name);
                dialog.Close(); refresh();
            }
            catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
        };
        scrollInner.Content = form;
        mainPanel.Children.Add(scrollInner);
        SetDialogContent(dialog, mainPanel);
        dialog.ShowDialog();
    }

    // ==================== 数据备份与恢复 ====================
    private void BackupDatabase()
    {
        var sfd = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "SQLite Database (*.db)|*.db|All Files (*.*)|*.*",
            FileName = $"erp_backup_{DateTime.Now:yyyyMMdd_HHmmss}.db"
        };
        if (sfd.ShowDialog() == true)
        {
            try
            {
                var sourceDir = AppDomain.CurrentDomain.BaseDirectory;
                var sourceFile = Path.Combine(sourceDir, "erp.db");
                File.Copy(sourceFile, sfd.FileName, true);
                if (_currentUser != null) DatabaseService.AddLog(_currentUser.Id, _currentUser.Username, "数据备份", sfd.FileName);
                MessageBox.Show($"备份成功！\n文件已保存至：{sfd.FileName}", "备份成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"备份失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void RestoreDatabase()
    {
        var ofd = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "SQLite Database (*.db)|*.db|All Files (*.*)|*.*",
            Title = "选择备份文件进行恢复"
        };
        if (ofd.ShowDialog() == true)
        {
            if (MessageBox.Show("恢复将覆盖当前所有数据！\n\n该操作不可逆，是否继续？\n\n建议先备份当前数据。", "⚠ 警告", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    var sourceDir = AppDomain.CurrentDomain.BaseDirectory;
                    var targetFile = Path.Combine(sourceDir, "erp.db");

                    // 自动备份当前数据
                    var autoBackup = Path.Combine(sourceDir, $"erp_autobackup_{DateTime.Now:yyyyMMdd_HHmmss}.db");
                    File.Copy(targetFile, autoBackup, true);

                    // 恢复
                    var conn = DatabaseService.GetConnection();
                    conn.Close();
                    conn.Dispose();
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    System.Threading.Thread.Sleep(500);

                    File.Copy(ofd.FileName, targetFile, true);
                    if (_currentUser != null) DatabaseService.AddLog(_currentUser.Id, _currentUser.Username, "数据恢复", ofd.FileName);
                    MessageBox.Show($"恢复成功！已自动备份恢复前数据到：\n{autoBackup}\n\n请重新登录以应用更改。", "恢复成功", MessageBoxButton.OK, MessageBoxImage.Information);

                    // 重新登录
                    _mallServer.Stop();
                    var loginWindow = new LoginWindow();
                    if (loginWindow.ShowDialog() == true && loginWindow.LoggedInUser != null)
                    {
                        _currentUser = loginWindow.LoggedInUser;
                        LoadUserInfo();
                        Navigate("dashboard");
                    }
                    else
                    {
                        Close();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"恢复失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }

    // ==================== 编辑工具方法 ====================
    private Grid CreateEditGrid(int rows)
    {
        var grid = new Grid { Margin = new Thickness(24) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int i = 0; i < rows; i++)
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });
        return grid;
    }

    private TextBox AddEditField(Grid grid, int row, string label)
    {
        var lbl = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) };
        Grid.SetRow(lbl, row); Grid.SetColumn(lbl, 0); grid.Children.Add(lbl);
        var tb = new TextBox { Padding = new Thickness(8, 6, 8, 6), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 3, 0, 3), BorderBrush = new SolidColorBrush(Color.FromRgb(0xd9, 0xd9, 0xd9)), BorderThickness = new Thickness(1) };
        Grid.SetRow(tb, row); Grid.SetColumn(tb, 1); grid.Children.Add(tb);
        return tb;
    }

    private ComboBox AddEditCombo(Grid grid, int row, string label)
    {
        var lbl = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) };
        Grid.SetRow(lbl, row); Grid.SetColumn(lbl, 0); grid.Children.Add(lbl);
        var cmb = new ComboBox { Padding = new Thickness(8, 4, 8, 4), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, IsEditable = true, Margin = new Thickness(0, 3, 0, 3) };
        Grid.SetRow(cmb, row); Grid.SetColumn(cmb, 1); grid.Children.Add(cmb);
        return cmb;
    }

    private void AddSectionHeader(Grid grid, int row, string title)
    {
        var lbl = new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x2b, 0x3e, 0x43)), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 8, 0, 0) };
        Grid.SetRow(lbl, row); Grid.SetColumnSpan(lbl, 2); grid.Children.Add(lbl);
    }

    private Window CreateStyledDialog(string title, double width = 520, double height = 580)
    {
        var dialog = new Window
        {
            Width = width, Height = height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this, ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.None, AllowsTransparency = true,
            Background = Brushes.Transparent
        };
        var outerBorder = new Border
        {
            Background = Brushes.White, CornerRadius = new CornerRadius(8),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xe0, 0xe0, 0xe0)),
            BorderThickness = new Thickness(1),
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 16, Opacity = 0.15, ShadowDepth = 4 }
        };
        var mainGrid = new Grid();
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // 标题栏
        var titleBar = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xBF)),
            CornerRadius = new CornerRadius(8, 8, 0, 0), Padding = new Thickness(16, 0, 8, 0)
        };
        titleBar.MouseLeftButtonDown += (s, e) => { if (e.ClickCount == 1) dialog.DragMove(); };
        var titleGrid = new Grid();
        titleGrid.Children.Add(new TextBlock { Text = title, Foreground = Brushes.White, FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        var btnClose = new Button
        {
            Content = "\u2715", Foreground = Brushes.White, Background = Brushes.Transparent,
            BorderThickness = new Thickness(0), FontSize = 16, Width = 32, Height = 32,
            HorizontalAlignment = HorizontalAlignment.Right, Cursor = System.Windows.Input.Cursors.Hand
        };
        btnClose.Click += (s, e) => dialog.Close();
        titleGrid.Children.Add(btnClose);
        titleBar.Child = titleGrid;
        Grid.SetRow(titleBar, 0); mainGrid.Children.Add(titleBar);

        outerBorder.Child = mainGrid;
        dialog.Content = outerBorder;
        dialog.Tag = mainGrid; // 用于后续添加内容
        return dialog;
    }

    private void SetDialogContent(Window dialog, UIElement content)
    {
        if (dialog.Tag is Grid mainGrid)
        {
            Grid.SetRow(content, 1);
            mainGrid.Children.Add(content);
        }
    }

    private StackPanel CreateToolbar(params Button[] buttons)
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        foreach (var btn in buttons) bar.Children.Add(btn);
        return bar;
    }

    private Button CreateDangerButton(string text, RoutedEventHandler? click = null)
    {
        var btn = new Button { Content = text, Background = new SolidColorBrush(Color.FromRgb(0xff, 0x4d, 0x4f)), Foreground = Brushes.White, BorderThickness = new Thickness(0), Padding = new Thickness(20, 8, 20, 8), Cursor = System.Windows.Input.Cursors.Hand, FontSize = 14, Margin = new Thickness(0, 0, 8, 0) };
        if (click != null) btn.Click += click;
        return btn;
    }

    private Button CreateWhiteButton(string text, RoutedEventHandler? click = null)
    {
        var btn = new Button { Content = text, Background = Brushes.White, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x49, 0x4f)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xd9, 0xd9, 0xd9)), BorderThickness = new Thickness(1), Padding = new Thickness(20, 8, 20, 8), Cursor = System.Windows.Input.Cursors.Hand, FontSize = 14, Margin = new Thickness(0, 0, 8, 0) };
        if (click != null) btn.Click += click;
        return btn;
    }

    private Border CreateFilterBar(params UIElement[] elements)
    {
        var border = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 0, 0, 12), BorderBrush = new SolidColorBrush(Color.FromRgb(0xe8, 0xed, 0xf0)), BorderThickness = new Thickness(1) };
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var el in elements) { if (el is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 8, 0); sp.Children.Add(el); }
        border.Child = sp;
        return border;
    }

    // ==================== CSV导出工具方法 ====================

    /// <summary>导出销售单为购销合同CSV（按照武汉合同模板格式）</summary>
    private void ExportSalesContractCsv(SalesOrder order)
    {
        var sfd = new SaveFileDialog { Filter = "CSV文件|*.csv", FileName = $"购销合同_{order.OrderNo}.csv", Title = "导出购销合同" };
        if (sfd.ShowDialog() != true) return;
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("购销合同");
            sb.AppendLine();
            sb.AppendLine($"合同编号:,{order.OrderNo},,日期:,{order.OrderDate:yyyy-MM-dd}");
            sb.AppendLine($"甲方（卖方）:,武汉普诺迈自动化科技有限公司");
            sb.AppendLine($"乙方（买方）:,{order.CustomerName}");
            sb.AppendLine();
            sb.AppendLine("序号,品牌/品名/型号,数量,单位,单价(RMB),金额(RMB),备注");
            decimal totalAmt = 0;
            for (int i = 0; i < order.Details.Count; i++)
            {
                var d = order.Details[i];
                var amt = d.Quantity * d.Price;
                totalAmt += amt;
                sb.AppendLine($"{i + 1},{CsvEscape(d.ProductName + " " + d.ProductCode)},{d.Quantity},{d.Unit},{d.Price:F2},{amt:F2},");
            }
            // 填充空行到11行
            for (int i = order.Details.Count; i < 11; i++)
                sb.AppendLine($"{i + 1},,,,,,");
            sb.AppendLine($",合计,,,,{totalAmt:F2},");
            sb.AppendLine();
            sb.AppendLine("备注:,以上价格含13%增值税");
            sb.AppendLine("交货方式:,送货上门 / 自提");
            sb.AppendLine("付款方式:,款到发货");
            sb.AppendLine($"付款期限:,{(order.DueDate?.ToString("yyyy-MM-dd") ?? "签订合同后30天内")}");
            sb.AppendLine("质保期:,按厂家标准质保");
            sb.AppendLine();
            sb.AppendLine("甲方（盖章）:,武汉普诺迈自动化科技有限公司,,乙方（盖章）:,");
            sb.AppendLine("代理人:,郑安伟,,代理人:,");
            sb.AppendLine("电话:,13545898181,,电话:,");
            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show($"合同已导出至:\n{sfd.FileName}", "导出成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show($"导出失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    /// <summary>导出采购单为CSV</summary>
    private void ExportPurchaseOrderCsv(PurchaseOrder order)
    {
        var sfd = new SaveFileDialog { Filter = "CSV文件|*.csv", FileName = $"采购单_{order.OrderNo}.csv", Title = "导出采购单" };
        if (sfd.ShowDialog() != true) return;
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("采购订单");
            sb.AppendLine();
            sb.AppendLine($"单号:,{order.OrderNo},,日期:,{order.OrderDate:yyyy-MM-dd}");
            sb.AppendLine($"供应商:,{order.SupplierName},,仓库:,{order.WarehouseName}");
            sb.AppendLine($"付款日期:,{(order.DueDate?.ToString("yyyy-MM-dd") ?? "-")},,折扣:,{order.DiscountRate}%");
            sb.AppendLine();
            sb.AppendLine("序号,商品名称,编号,数量,单位,单价,金额");
            decimal totalAmt = 0;
            for (int i = 0; i < order.Details.Count; i++)
            {
                var d = order.Details[i];
                var amt = d.Quantity * d.Price;
                totalAmt += amt;
                sb.AppendLine($"{i + 1},{CsvEscape(d.ProductName)},{d.ProductCode},{d.Quantity},{d.Unit},{d.Price:F2},{amt:F2}");
            }
            sb.AppendLine($",合计,,,,, {totalAmt:F2}");
            sb.AppendLine($",折后金额,,,,, {order.TotalAmount:F2}");
            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show($"采购单已导出至:\n{sfd.FileName}", "导出成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show($"导出失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    /// <summary>通用CSV导出（DataGrid数据）</summary>
    private void ExportDataGridToCsv(DataGrid dg, string defaultFileName)
    {
        var sfd = new SaveFileDialog { Filter = "CSV文件|*.csv", FileName = defaultFileName, Title = "导出CSV" };
        if (sfd.ShowDialog() != true) return;
        try
        {
            var sb = new StringBuilder();
            // 表头
            var headers = new List<string>();
            foreach (var col in dg.Columns)
                headers.Add(CsvEscape(col.Header?.ToString() ?? ""));
            sb.AppendLine(string.Join(",", headers));
            // 数据行
            if (dg.ItemsSource != null)
            {
                foreach (var item in dg.ItemsSource)
                {
                    var vals = new List<string>();
                    foreach (var col in dg.Columns)
                    {
                        if (col is DataGridTextColumn tc && tc.Binding is System.Windows.Data.Binding b)
                        {
                            var prop = item.GetType().GetProperty(b.Path.Path);
                            vals.Add(CsvEscape(prop?.GetValue(item)?.ToString() ?? ""));
                        }
                        else vals.Add("");
                    }
                    sb.AppendLine(string.Join(",", vals));
                }
            }
            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show($"已导出至:\n{sfd.FileName}", "导出成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show($"导出失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private static string CsvEscape(string val)
    {
        if (val.Contains(',') || val.Contains('"') || val.Contains('\n'))
            return "\"" + val.Replace("\"", "\"\"") + "\"";
        return val;
    }

    // ==================== 采购统计 ====================
    /// <summary>显示采购统计报表页面</summary>
    private void ShowPurchaseStats()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        var allOrders = DatabaseService.GetPurchaseOrders();
        var thisMonth = allOrders.Where(o => o.OrderDate.Month == DateTime.Now.Month && o.OrderDate.Year == DateTime.Now.Year).ToList();
        var lastMonth = allOrders.Where(o => o.OrderDate.Month == DateTime.Now.AddMonths(-1).Month && o.OrderDate.Year == DateTime.Now.AddMonths(-1).Year).ToList();

        // 概览卡片
        var overviewPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        void AddOvCard(string title, string val, string color)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 12, 0), MinWidth = 160 };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!, Margin = new Thickness(0, 4, 0, 0) });
            card.Child = sp; overviewPanel.Children.Add(card);
        }
        AddOvCard("采购总单数", allOrders.Count.ToString(), "#333333");
        AddOvCard("采购总额", $"¥{allOrders.Sum(o => o.TotalAmount):N2}", "#00BFBF");
        AddOvCard("本月采购额", $"¥{thisMonth.Sum(o => o.TotalAmount):N2}", "#1890FF");
        AddOvCard("上月采购额", $"¥{lastMonth.Sum(o => o.TotalAmount):N2}", "#333333");
        container.Children.Add(overviewPanel);

        // 按供应商汇总
        var supplierCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12) };
        var supplierPanel = new StackPanel();
        supplierPanel.Children.Add(new TextBlock { Text = "按供应商采购统计", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 12) });
        var dgSupp = CreateDataGrid(new[] { "供应商", "采购单数", "采购总额", "平均单价", "最近采购" }, new[] { "Name", "OrderCount", "TotalStr", "AvgStr", "LastDate" }, new double[] { 180, 100, 130, 130, 120 });
        var suppStats = allOrders.GroupBy(o => o.SupplierName).Select(g => new { Name = g.Key, OrderCount = g.Count(), TotalStr = $"¥{g.Sum(o => o.TotalAmount):N2}", AvgStr = $"¥{(g.Count() > 0 ? g.Sum(o => o.TotalAmount) / g.Count() : 0):N2}", LastDate = g.Max(o => o.OrderDate).ToString("yyyy-MM-dd") }).OrderByDescending(x => x.TotalStr).ToList();
        dgSupp.ItemsSource = suppStats;
        supplierPanel.Children.Add(dgSupp);
        supplierCard.Child = supplierPanel;
        container.Children.Add(supplierCard);

        // 按月汇总
        var monthCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12) };
        var monthPanel = new StackPanel();
        monthPanel.Children.Add(new TextBlock { Text = "月度采购趋势", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 12) });
        var dgMonth = CreateDataGrid(new[] { "月份", "采购单数", "采购总额" }, new[] { "Month", "Count", "TotalStr" }, new double[] { 150, 100, 150 });
        var monthStats = allOrders.GroupBy(o => o.OrderDate.ToString("yyyy-MM")).Select(g => new { Month = g.Key, Count = g.Count(), TotalStr = $"¥{g.Sum(o => o.TotalAmount):N2}" }).OrderByDescending(x => x.Month).Take(12).ToList();
        dgMonth.ItemsSource = monthStats;
        monthPanel.Children.Add(dgMonth);

        // 添加导出按钮
        var btnExport = CreatePrimaryButton("导出采购统计CSV", null);
        btnExport.Margin = new Thickness(0, 12, 0, 0);
        btnExport.Click += (s, e) =>
        {
            if (_currentUser?.IsTopLevel != true) { MessageBox.Show("仅最高管理员可使用数据导出功能", "权限不足"); return; }
            var sfd = new Microsoft.Win32.SaveFileDialog { Filter = "CSV Files|*.csv", FileName = $"采购统计_{DateTime.Now:yyyyMMdd}" };
            if (sfd.ShowDialog() == true)
            {
                var sb = new StringBuilder();
                sb.AppendLine("供应商,采购单数,采购总额,平均单价,最近采购");
                foreach (var ss in suppStats)
                    sb.AppendLine($"\"{ss.Name}\",{ss.OrderCount},{ss.TotalStr},{ss.AvgStr},{ss.LastDate}");
                File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("导出成功！");
            }
        };
        monthPanel.Children.Add(btnExport);
        monthCard.Child = monthPanel;
        container.Children.Add(monthCard);

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 库存统计 ====================
    /// <summary>显示库存统计报表页面</summary>
    private void ShowInventoryStats()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        var inventory = DatabaseService.GetInventory();
        var products = DatabaseService.GetProducts();
        var prodMap = products.ToDictionary(p => p.Id, p => p);

        // 概览卡片
        var overviewPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        void AddOvCard(string title, string val, string color)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 12, 0), MinWidth = 160 };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!, Margin = new Thickness(0, 4, 0, 0) });
            card.Child = sp; overviewPanel.Children.Add(card);
        }
        int totalSKU = inventory.Count;
        decimal totalQty = inventory.Sum(i => i.Quantity);
        decimal totalValue = inventory.Sum(i => i.TotalValue);
        int lowStock = inventory.Count(i => { var p = prodMap.GetValueOrDefault(i.ProductId); int min = p?.MinStock > 0 ? p.MinStock : 10; return i.Quantity <= min; });
        AddOvCard("SKU总数", totalSKU.ToString(), "#333333");
        AddOvCard("库存总量", totalQty.ToString("N0"), "#00BFBF");
        AddOvCard("库存总价值", $"¥{totalValue:N2}", "#1890FF");
        AddOvCard("低库存预警", lowStock.ToString(), lowStock > 0 ? "#FF4D4F" : "#52C41A");
        container.Children.Add(overviewPanel);

        // 按分类汇总
        var catCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12) };
        var catPanel = new StackPanel();
        catPanel.Children.Add(new TextBlock { Text = "按分类库存分布", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 12) });
        var dgCat = CreateDataGrid(new[] { "分类", "SKU数", "总库存", "库存价值", "占比" }, new[] { "Category", "SKUCount", "TotalQty", "ValueStr", "Ratio" }, new double[] { 160, 80, 100, 130, 80 });
        var catStats = inventory.GroupBy(i => prodMap.GetValueOrDefault(i.ProductId)?.CategoryName ?? "未分类").Select(g => {
            var val = g.Sum(i => i.TotalValue);
            return new { Category = g.Key, SKUCount = g.Count(), TotalQty = g.Sum(i => i.Quantity).ToString("N0"), ValueStr = $"¥{val:N2}", Ratio = totalValue > 0 ? $"{val / totalValue * 100:N1}%" : "0%", RawValue = val };
        }).OrderByDescending(x => x.RawValue).ToList();
        dgCat.ItemsSource = catStats;
        catPanel.Children.Add(dgCat);
        catCard.Child = catPanel;
        container.Children.Add(catCard);

        // 低库存预警列表
        var warnCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12) };
        var warnPanel = new StackPanel();
        warnPanel.Children.Add(new TextBlock { Text = "低库存预警商品", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), Margin = new Thickness(0, 0, 0, 12) });
        var dgWarn = CreateDataGrid(new[] { "商品编码", "商品名称", "分类", "仓库", "当前库存", "最低库存", "成本均价" }, new[] { "Code", "Name", "Category", "Warehouse", "Qty", "MinQty", "Cost" }, new double[] { 120, 180, 100, 100, 80, 80, 100 });
        var warnList = inventory.Where(i => { var p = prodMap.GetValueOrDefault(i.ProductId); int min = p?.MinStock > 0 ? p.MinStock : 10; return i.Quantity <= min; }).Select(i => { var p = prodMap.GetValueOrDefault(i.ProductId); return new { Code = i.ProductCode, Name = i.ProductName, Category = p?.CategoryName ?? "未分类", Warehouse = i.WarehouseName, Qty = i.Quantity.ToString("N0"), MinQty = (p?.MinStock > 0 ? p.MinStock : 10).ToString("N0"), Cost = $"¥{i.AvgCost:N2}" }; }).ToList();
        dgWarn.ItemsSource = warnList;
        warnPanel.Children.Add(dgWarn);

        // 导出按钮
        var btnExport = CreatePrimaryButton("导出库存统计CSV", null);
        btnExport.Margin = new Thickness(0, 12, 0, 0);
        btnExport.Click += (s, e) =>
        {
            if (_currentUser?.IsTopLevel != true) { MessageBox.Show("仅最高管理员可使用数据导出功能", "权限不足"); return; }
            var sfd = new Microsoft.Win32.SaveFileDialog { Filter = "CSV Files|*.csv", FileName = $"库存统计_{DateTime.Now:yyyyMMdd}" };
            if (sfd.ShowDialog() == true)
            {
                var sb = new StringBuilder();
                sb.AppendLine("商品编码,商品名称,分类,仓库,当前库存,成本均价,库存价值");
                foreach (var i in inventory)
                {
                    var p = prodMap.GetValueOrDefault(i.ProductId);
                    sb.AppendLine($"\"{i.ProductCode}\",\"{i.ProductName}\",\"{p?.CategoryName ?? "未分类"}\",\"{i.WarehouseName}\",{i.Quantity},{i.AvgCost},{i.TotalValue}");
                }
                File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("导出成功！");
            }
        };
        warnPanel.Children.Add(btnExport);
        warnCard.Child = warnPanel;
        container.Children.Add(warnCard);

        scroll.Content = container; ContentArea.Content = scroll;
    }

    // ==================== 利润统计 ====================
    /// <summary>显示利润统计报表页面</summary>
    private void ShowProfitStats()
    {
        var scroll = CreatePageContainer();
        var container = new StackPanel();

        var salesOrders = DatabaseService.GetSalesOrders();
        var purchaseOrders = DatabaseService.GetPurchaseOrders();
        var receipts = DatabaseService.GetReceipts();
        var payments = DatabaseService.GetPayments();

        decimal totalSales = salesOrders.Sum(o => o.TotalAmount);
        decimal totalPurchase = purchaseOrders.Sum(o => o.TotalAmount);
        decimal totalReceipt = receipts.Where(r => r.Status == "confirmed").Sum(r => r.Amount);
        decimal totalPayment = payments.Where(p => p.Status == "confirmed").Sum(p => p.Amount);
        decimal grossProfit = totalSales - totalPurchase;
        decimal profitRate = totalSales > 0 ? grossProfit / totalSales * 100 : 0;

        // 概览卡片
        var overviewPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        void AddOvCard(string title, string val, string color)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 12, 0), MinWidth = 160 };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!, Margin = new Thickness(0, 4, 0, 0) });
            card.Child = sp; overviewPanel.Children.Add(card);
        }
        AddOvCard("销售总额", $"¥{totalSales:N2}", "#00BFBF");
        AddOvCard("采购总额", $"¥{totalPurchase:N2}", "#1890FF");
        AddOvCard("毛利润", $"¥{grossProfit:N2}", grossProfit >= 0 ? "#52C41A" : "#FF4D4F");
        AddOvCard("毛利率", $"{profitRate:N1}%", profitRate >= 0 ? "#52C41A" : "#FF4D4F");
        container.Children.Add(overviewPanel);

        // 资金概览
        var fundPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        void AddFundCard(string title, string val, string color)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 12, 0), MinWidth = 160 };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 20, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!, Margin = new Thickness(0, 4, 0, 0) });
            card.Child = sp; fundPanel.Children.Add(card);
        }
        AddFundCard("已收款", $"¥{totalReceipt:N2}", "#52C41A");
        AddFundCard("已付款", $"¥{totalPayment:N2}", "#FF4D4F");
        AddFundCard("应收未收", $"¥{totalSales - totalReceipt:N2}", "#FAAD14");
        AddFundCard("应付未付", $"¥{totalPurchase - totalPayment:N2}", "#FAAD14");
        container.Children.Add(fundPanel);

        // 月度利润趋势
        var monthCard = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12) };
        var monthPanel = new StackPanel();
        monthPanel.Children.Add(new TextBlock { Text = "月度利润趋势", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), Margin = new Thickness(0, 0, 0, 12) });
        var dgMonth = CreateDataGrid(new[] { "月份", "销售额", "采购额", "毛利润", "毛利率" }, new[] { "Month", "SalesStr", "PurchaseStr", "ProfitStr", "RateStr" }, new double[] { 120, 130, 130, 130, 80 });
        var months = Enumerable.Range(0, 12).Select(i => DateTime.Now.AddMonths(-i).ToString("yyyy-MM")).Reverse().ToList();
        var monthStats = months.Select(m =>
        {
            var mSales = salesOrders.Where(o => o.OrderDate.ToString("yyyy-MM") == m).Sum(o => o.TotalAmount);
            var mPurchase = purchaseOrders.Where(o => o.OrderDate.ToString("yyyy-MM") == m).Sum(o => o.TotalAmount);
            var mProfit = mSales - mPurchase;
            return new { Month = m, SalesStr = $"¥{mSales:N2}", PurchaseStr = $"¥{mPurchase:N2}", ProfitStr = $"¥{mProfit:N2}", RateStr = mSales > 0 ? $"{mProfit / mSales * 100:N1}%" : "0%", RawProfit = mProfit };
        }).ToList();
        dgMonth.ItemsSource = monthStats;
        monthPanel.Children.Add(dgMonth);

        // 可视化利润条形图（WPF Canvas）
        var barCanvas = new Canvas { Height = 200, Margin = new Thickness(0, 16, 0, 0), Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xFA)) };
        if (monthStats.Count > 0)
        {
            var maxVal = monthStats.Max(m => Math.Abs(m.RawProfit));
            if (maxVal == 0) maxVal = 1;
            double barWidth = 40;
            double spacing = 20;
            double totalWidth = monthStats.Count * (barWidth + spacing);
            barCanvas.Width = Math.Max(totalWidth, 600);
            for (int i = 0; i < monthStats.Count; i++)
            {
                var m = monthStats[i];
                double barHeight = (double)(Math.Abs(m.RawProfit) / maxVal) * 150;
                if (barHeight < 2) barHeight = 2;
                var rect = new System.Windows.Shapes.Rectangle { Width = barWidth, Height = barHeight, Fill = m.RawProfit >= 0 ? new SolidColorBrush(Color.FromRgb(0x52, 0xC4, 0x1A)) : new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)), RadiusX = 3, RadiusY = 3 };
                Canvas.SetLeft(rect, i * (barWidth + spacing) + 10);
                Canvas.SetTop(rect, 160 - barHeight);
                barCanvas.Children.Add(rect);

                var lbl = new TextBlock { Text = m.Month.Substring(5), FontSize = 10, Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)) };
                Canvas.SetLeft(lbl, i * (barWidth + spacing) + 15);
                Canvas.SetTop(lbl, 165);
                barCanvas.Children.Add(lbl);

                var valLbl = new TextBlock { Text = $"¥{m.RawProfit:N0}", FontSize = 9, Foreground = m.RawProfit >= 0 ? new SolidColorBrush(Color.FromRgb(0x52, 0xC4, 0x1A)) : new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x4F)) };
                Canvas.SetLeft(valLbl, i * (barWidth + spacing) + 5);
                Canvas.SetTop(valLbl, 160 - barHeight - 15);
                barCanvas.Children.Add(valLbl);
            }
        }
        monthPanel.Children.Add(new ScrollViewer { Content = barCanvas, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxHeight = 220 });

        // 导出按钮
        var btnExport = CreatePrimaryButton("导出利润统计CSV", null);
        btnExport.Margin = new Thickness(0, 12, 0, 0);
        btnExport.Click += (s, e) =>
        {
            if (_currentUser?.IsTopLevel != true) { MessageBox.Show("仅最高管理员可使用数据导出功能", "权限不足"); return; }
            var sfd = new Microsoft.Win32.SaveFileDialog { Filter = "CSV Files|*.csv", FileName = $"利润统计_{DateTime.Now:yyyyMMdd}" };
            if (sfd.ShowDialog() == true)
            {
                var sb = new StringBuilder();
                sb.AppendLine("月份,销售额,采购额,毛利润,毛利率");
                foreach (var m in monthStats)
                    sb.AppendLine($"{m.Month},{m.SalesStr},{m.PurchaseStr},{m.ProfitStr},{m.RateStr}");
                File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("导出成功！");
            }
        };
        monthPanel.Children.Add(btnExport);
        monthCard.Child = monthPanel;
        container.Children.Add(monthCard);

        scroll.Content = container; ContentArea.Content = scroll;
    }
}
