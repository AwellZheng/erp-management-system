using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using ErpWpf.Models;
using ErpWpf.Services;

namespace ErpWpf.Views;

/// <summary>
/// 商品编辑对话框 - 参照金蝶智慧记商品管理模式
/// </summary>
public class ProductEditDialog : Window
{
    public Product Product { get; private set; } = null!;
    private readonly bool _isNew;
    private TextBox? _txtName, _txtCode, _txtUnit, _txtSpec, _txtBarcode, _txtCostPrice, _txtSalePrice;
    private TextBox? _txtMinStock, _txtMaxStock, _txtRemark;
    private ComboBox? _cboCategory;
    private CheckBox? _chkIsMall;
    private TextBox? _txtMallDesc;

    public ProductEditDialog(Product? product)
    {
        _isNew = product == null;
        Product = new Product
        {
            Id = product?.Id ?? 0,
            Code = product?.Code ?? "",
            Name = product?.Name ?? "",
            CategoryId = product?.CategoryId ?? 0,
            Unit = product?.Unit ?? "个",
            Spec = product?.Spec,
            Barcode = product?.Barcode,
            CostPrice = product?.CostPrice ?? 0,
            SalePrice = product?.SalePrice ?? 0,
            MinStock = product?.MinStock ?? 0,
            MaxStock = product?.MaxStock ?? 0,
            Remark = product?.Remark,
            IsMall = product?.IsMall ?? false,
            MallDesc = product?.MallDesc
        };

        Title = _isNew ? "新增商品" : "编辑商品";
        Width = 520;
        Height = 580;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(245, 247, 250));
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;

        BuildUI();
    }

    private void BuildUI()
    {
        var outerBorder = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(8) };
        var mainStack = new StackPanel { Margin = new Thickness(24) };

        // 标题
        mainStack.Children.Add(new TextBlock
        {
            Text = _isNew ? "新增商品" : "编辑商品",
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(24, 144, 255)),
            Margin = new Thickness(0, 0, 0, 20)
        });

        // 基本信息
        mainStack.Children.Add(CreateSectionTitle("基本信息"));

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        int row = 0;
        AddFormRow(grid, ref row, "商品名称：", out _txtName, Product.Name, true);
        AddFormRow(grid, ref row, "商品编码：", out _txtCode, Product.Code);
        AddFormRow(grid, ref row, "商品分类：", out _cboCategory, isCombo: true);
        _cboCategory!.DisplayMemberPath = "Name";
        _cboCategory.SelectedValuePath = "Id";
        _cboCategory.ItemsSource = DatabaseService.GetCategories();
        if (Product.CategoryId > 0) _cboCategory.SelectedValue = Product.CategoryId;
        AddFormRow(grid, ref row, "计量单位：", out _txtUnit, Product.Unit);
        AddFormRow(grid, ref row, "规格型号：", out _txtSpec, Product.Spec);
        AddFormRow(grid, ref row, "条形码：", out _txtBarcode, Product.Barcode);
        AddFormRow(grid, ref row, "成本价：", out _txtCostPrice, Product.CostPrice.ToString("F2"));
        AddFormRow(grid, ref row, "销售价：", out _txtSalePrice, Product.SalePrice.ToString("F2"));
        mainStack.Children.Add(grid);

        // 库存信息
        mainStack.Children.Add(CreateSectionTitle("库存设置", 15));
        var grid2 = new Grid();
        grid2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        int row2 = 0;
        AddFormRow(grid2, ref row2, "库存下限：", out _txtMinStock, Product.MinStock.ToString());
        AddFormRow(grid2, ref row2, "库存上限：", out _txtMaxStock, Product.MaxStock.ToString());
        AddFormRow(grid2, ref row2, "备　　注：", out _txtRemark, Product.Remark);
        mainStack.Children.Add(grid2);

        // 商城设置
        mainStack.Children.Add(CreateSectionTitle("商城设置", 15));
        var mallRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        _chkIsMall = new CheckBox { Content = "上架到商城", IsChecked = Product.IsMall, VerticalAlignment = VerticalAlignment.Center };
        mallRow.Children.Add(_chkIsMall);
        mainStack.Children.Add(mallRow);

        var mallDescLabel = new TextBlock { Text = "商城描述：", Margin = new Thickness(0, 0, 0, 4) };
        mainStack.Children.Add(mallDescLabel);
        _txtMallDesc = new TextBox { Height = 60, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Text = Product.MallDesc ?? "" };
        mainStack.Children.Add(_txtMallDesc);

        // 按钮
        var btnBar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
        var btnCancel = new Button { Content = "取消", Width = 80, Height = 36, Margin = new Thickness(0, 0, 12, 0) };
        btnCancel.Click += (s, e) => { DialogResult = false; Close(); };
        btnBar.Children.Add(btnCancel);
        var btnOk = new Button { Content = "确定", Width = 80, Height = 36, Background = new SolidColorBrush(Color.FromRgb(24, 144, 255)),
            Foreground = Brushes.White, BorderThickness = new Thickness(0) };
        btnOk.Click += BtnOk_Click;
        btnBar.Children.Add(btnOk);
        mainStack.Children.Add(btnBar);

        outerBorder.Child = mainStack;
        Content = outerBorder;
    }

    private TextBlock CreateSectionTitle(string text, int topMargin = 12)
    {
        return new TextBlock
        {
            Text = text,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
            Margin = new Thickness(0, topMargin, 0, 8)
        };
    }

    private void AddFormRow(Grid grid, ref int row, string label, out TextBox textBox, string? value = null, bool autoFocus = false)
    {
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        var lbl = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102)) };
        Grid.SetRow(lbl, row); Grid.SetColumn(lbl, 0);
        grid.Children.Add(lbl);

        textBox = new TextBox { Text = value ?? "", VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 8, 2) };
        Grid.SetRow(textBox, row); Grid.SetColumn(textBox, 1);
        grid.Children.Add(textBox);
        row++;
    }

    private void AddFormRow(Grid grid, ref int row, string label, out ComboBox combo, bool isCombo)
    {
        if (!isCombo) { combo = null!; return; }
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        var lbl = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102)) };
        Grid.SetRow(lbl, row); Grid.SetColumn(lbl, 0);
        grid.Children.Add(lbl);

        combo = new ComboBox { Margin = new Thickness(0, 2, 8, 2) };
        Grid.SetRow(combo, row); Grid.SetColumn(combo, 1);
        grid.Children.Add(combo);
        row++;
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        var name = _txtName!.Text.Trim();
        if (string.IsNullOrEmpty(name)) { MessageBox.Show("请输入商品名称"); return; }

        Product.Name = name;
        Product.Code = _txtCode!.Text.Trim();
        Product.CategoryId = _cboCategory?.SelectedValue as int? ?? 0;
        Product.Unit = string.IsNullOrEmpty(_txtUnit!.Text.Trim()) ? "个" : _txtUnit.Text.Trim();
        Product.Spec = _txtSpec?.Text.Trim();
        Product.Barcode = _txtBarcode?.Text.Trim();

        if (!decimal.TryParse(_txtCostPrice!.Text.Trim(), out var cp)) cp = 0;
        Product.CostPrice = cp;
        if (!decimal.TryParse(_txtSalePrice!.Text.Trim(), out var sp)) sp = 0;
        Product.SalePrice = sp;

        if (!int.TryParse(_txtMinStock!.Text.Trim(), out var ms)) ms = 0;
        Product.MinStock = ms;
        if (!int.TryParse(_txtMaxStock!.Text.Trim(), out var mx)) mx = 0;
        Product.MaxStock = mx;

        Product.Remark = _txtRemark?.Text.Trim();
        Product.IsMall = _chkIsMall?.IsChecked ?? false;
        Product.MallDesc = _txtMallDesc?.Text.Trim();

        DialogResult = true;
        Close();
    }
}


/// <summary>
/// 采购订单编辑对话框
/// </summary>
public class PurchaseOrderDialog : Window
{
    public PurchaseOrder Order { get; private set; } = null!;
    public ObservableCollection<PurchaseDetail> Details { get; } = new();
    private readonly bool _isNew;
    private TextBox? _txtOrderNo;
    private ComboBox? _cboSupplier, _cboWarehouse;
    private DatePicker? _dpOrderDate;
    private TextBox? _txtRemark;
    private DataGrid? _dgDetails;
    private TextBlock? _txtTotalAmount;

    public PurchaseOrderDialog(PurchaseOrder? order = null)
    {
        _isNew = order == null;
        Order = new PurchaseOrder
        {
            Id = order?.Id ?? 0,
            OrderNo = order?.OrderNo ?? "",
            SupplierId = order?.SupplierId ?? 0,
            WarehouseId = order?.WarehouseId ?? 0,
            OrderDate = order?.OrderDate ?? DateTime.Now,
            TotalAmount = order?.TotalAmount ?? 0,
            Status = order?.Status ?? "draft",
            Remark = order?.Remark
        };

        if (order?.Details != null)
            foreach (var d in order.Details) Details.Add(d);

        Title = _isNew ? "新建采购单" : "编辑采购单";
        Width = 720;
        Height = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(245, 247, 250));
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;

        BuildUI();
    }

    private void BuildUI()
    {
        var outerBorder = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(8) };
        var mainStack = new StackPanel { Margin = new Thickness(24) };

        mainStack.Children.Add(new TextBlock
        {
            Text = _isNew ? "新建采购单" : "编辑采购单",
            FontSize = 20, FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(24, 144, 255)),
            Margin = new Thickness(0, 0, 0, 16)
        });

        // 订单头
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        int r = 0;
        AddLabeledTextBox(grid, ref r, "订单号：", out _txtOrderNo, Order.OrderNo);
        AddLabeledComboBox(grid, ref r, "供应商：", out _cboSupplier, DatabaseService.GetSuppliers(), "Name", "Id");
        if (Order.SupplierId > 0 && _cboSupplier != null) _cboSupplier.SelectedValue = Order.SupplierId;
        AddLabeledComboBox(grid, ref r, "仓库：", out _cboWarehouse, DatabaseService.GetWarehouses(), "Name", "Id");
        if (Order.WarehouseId > 0 && _cboWarehouse != null) _cboWarehouse.SelectedValue = Order.WarehouseId;
        AddLabeledDatePicker(grid, ref r, "日期：", out _dpOrderDate, Order.OrderDate);
        AddLabeledTextBox(grid, ref r, "备注：", out _txtRemark, Order.Remark);
        mainStack.Children.Add(grid);

        // 明细操作栏
        var detailBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        var btnAddDetail = new Button { Content = "+ 添加商品", Background = new SolidColorBrush(Color.FromRgb(24, 144, 255)),
            Foreground = Brushes.White, Width = 100, Height = 32, BorderThickness = new Thickness(0), FontSize = 13 };
        btnAddDetail.Click += BtnAddDetail_Click;
        detailBar.Children.Add(btnAddDetail);
        var btnDelDetail = new Button { Content = "删除行", Width = 80, Height = 32, Margin = new Thickness(8, 0, 0, 0) };
        btnDelDetail.Click += (s, e) => { if (_dgDetails?.SelectedItem is PurchaseDetail d) { Details.Remove(d); UpdateTotal(); } };
        detailBar.Children.Add(btnDelDetail);
        _txtTotalAmount = new TextBlock { Text = "合计：¥0.00", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 0, 0),
            FontWeight = FontWeights.Bold, FontSize = 14 };
        detailBar.Children.Add(_txtTotalAmount);
        mainStack.Children.Add(detailBar);

        // 明细表
        _dgDetails = new DataGrid { Height = 200, AutoGenerateColumns = false, IsReadOnly = false };
        _dgDetails.Columns.Add(new DataGridTextColumn { Header = "商品编码", Binding = new Binding("ProductCode"), Width = 100, IsReadOnly = true });
        _dgDetails.Columns.Add(new DataGridTextColumn { Header = "商品名称", Binding = new Binding("ProductName"), Width = 140, IsReadOnly = true });
        _dgDetails.Columns.Add(new DataGridTextColumn { Header = "数量", Binding = new Binding("Quantity"), Width = 80 });
        _dgDetails.Columns.Add(new DataGridTextColumn { Header = "单价", Binding = new Binding("Price") { StringFormat = "F2" }, Width = 90 });
        _dgDetails.Columns.Add(new DataGridTextColumn { Header = "金额", Binding = new Binding("Amount") { StringFormat = "F2" }, Width = 100 });
        _dgDetails.ItemsSource = Details;
        mainStack.Children.Add(_dgDetails);

        // 按钮
        var btnBar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var btnCancel = new Button { Content = "取消", Width = 80, Height = 36, Margin = new Thickness(0, 0, 12, 0) };
        btnCancel.Click += (s, e) => { DialogResult = false; Close(); };
        btnBar.Children.Add(btnCancel);
        var btnOk = new Button { Content = "确定", Width = 80, Height = 36,
            Background = new SolidColorBrush(Color.FromRgb(24, 144, 255)), Foreground = Brushes.White, BorderThickness = new Thickness(0) };
        btnOk.Click += BtnOk_Click;
        btnBar.Children.Add(btnOk);
        mainStack.Children.Add(btnBar);

        outerBorder.Child = mainStack;
        Content = outerBorder;
    }

    private void AddLabeledTextBox(Grid g, ref int row, string label, out TextBox tb, string? val = null)
    {
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        g.Children.Add(CreateLabel(label, row, 0));
        tb = new TextBox { Text = val ?? "", VerticalContentAlignment = VerticalAlignment.Center };
        Grid.SetRow(tb, row); Grid.SetColumn(tb, 1);
        g.Children.Add(tb);
        row++;
    }

    private void AddLabeledComboBox(Grid g, ref int row, string label, out ComboBox cb, IEnumerable<object> items, string dp, string svp)
    {
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        g.Children.Add(CreateLabel(label, row, 0));
        cb = new ComboBox { DisplayMemberPath = dp, SelectedValuePath = svp, ItemsSource = items };
        Grid.SetRow(cb, row); Grid.SetColumn(cb, 1);
        g.Children.Add(cb);
        row++;
    }

    private void AddLabeledDatePicker(Grid g, ref int row, string label, out DatePicker dp, DateTime? val)
    {
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        g.Children.Add(CreateLabel(label, row, 0));
        dp = new DatePicker { SelectedDate = val ?? DateTime.Now };
        Grid.SetRow(dp, row); Grid.SetColumn(dp, 1);
        g.Children.Add(dp);
        row++;
    }

    private TextBlock CreateLabel(string text, int row, int col)
    {
        var lbl = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102)) };
        Grid.SetRow(lbl, row); Grid.SetColumn(lbl, col);
        return lbl;
    }

    private void BtnAddDetail_Click(object? sender, RoutedEventArgs e)
    {
        var selDlg = new ProductSelectDialog();
        selDlg.Owner = this;
        if (selDlg.ShowDialog() == true && selDlg.SelectedProduct != null)
        {
            Details.Add(new PurchaseDetail
            {
                ProductId = selDlg.SelectedProduct.Id,
                ProductCode = selDlg.SelectedProduct.Code,
                ProductName = selDlg.SelectedProduct.Name,
                Quantity = 1,
                Price = selDlg.SelectedProduct.CostPrice,
                Amount = selDlg.SelectedProduct.CostPrice
            });
            UpdateTotal();
        }
    }

    private void UpdateTotal()
    {
        var total = Details.Sum(d => d.Quantity * d.Price);
        if (_txtTotalAmount != null) _txtTotalAmount.Text = $"合计：¥{total:F2}";
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        if (_cboSupplier?.SelectedValue is int sid && sid > 0)
            Order.SupplierId = sid;
        else { MessageBox.Show("请选择供应商"); return; }
        if (_cboWarehouse?.SelectedValue is int wid && wid > 0)
            Order.WarehouseId = wid;
        else { MessageBox.Show("请选择仓库"); return; }

        Order.OrderNo = string.IsNullOrEmpty(_txtOrderNo!.Text.Trim()) ? Order.OrderNo : _txtOrderNo.Text.Trim();
        Order.OrderDate = _dpOrderDate?.SelectedDate ?? DateTime.Now;
        Order.Remark = _txtRemark?.Text.Trim();
        Order.TotalAmount = Details.Sum(d => d.Quantity * d.Price);
        Order.Details = Details.ToList();

        DialogResult = true;
        Close();
    }
}


/// <summary>
/// 销售订单编辑对话框
/// </summary>
public class SalesOrderDialog : Window
{
    public SalesOrder Order { get; private set; } = null!;
    public ObservableCollection<SalesDetail> Details { get; } = new();
    private readonly bool _isNew;
    private TextBox? _txtOrderNo;
    private ComboBox? _cboCustomer, _cboWarehouse;
    private DatePicker? _dpOrderDate;
    private TextBox? _txtRemark;
    private DataGrid? _dgDetails;
    private TextBlock? _txtTotalAmount;

    public SalesOrderDialog(SalesOrder? order = null)
    {
        _isNew = order == null;
        Order = new SalesOrder
        {
            Id = order?.Id ?? 0,
            OrderNo = order?.OrderNo ?? "",
            CustomerId = order?.CustomerId ?? 0,
            WarehouseId = order?.WarehouseId ?? 0,
            OrderDate = order?.OrderDate ?? DateTime.Now,
            TotalAmount = order?.TotalAmount ?? 0,
            Status = order?.Status ?? "draft",
            Remark = order?.Remark
        };

        if (order?.Details != null)
            foreach (var d in order.Details) Details.Add(d);

        Title = _isNew ? "新建销售单" : "编辑销售单";
        Width = 720;
        Height = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(245, 247, 250));
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;

        BuildUI();
    }

    private void BuildUI()
    {
        var outerBorder = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(8) };
        var mainStack = new StackPanel { Margin = new Thickness(24) };

        mainStack.Children.Add(new TextBlock
        {
            Text = _isNew ? "新建销售单" : "编辑销售单",
            FontSize = 20, FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(24, 144, 255)),
            Margin = new Thickness(0, 0, 0, 16)
        });

        var grid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        int r = 0;
        AddLabeledTextBox(grid, ref r, "订单号：", out _txtOrderNo, Order.OrderNo);
        AddLabeledComboBox(grid, ref r, "客户：", out _cboCustomer, DatabaseService.GetCustomers(), "Name", "Id");
        if (Order.CustomerId > 0 && _cboCustomer != null) _cboCustomer.SelectedValue = Order.CustomerId;
        AddLabeledComboBox(grid, ref r, "仓库：", out _cboWarehouse, DatabaseService.GetWarehouses(), "Name", "Id");
        if (Order.WarehouseId > 0 && _cboWarehouse != null) _cboWarehouse.SelectedValue = Order.WarehouseId;
        AddLabeledDatePicker(grid, ref r, "日期：", out _dpOrderDate, Order.OrderDate);
        AddLabeledTextBox(grid, ref r, "备注：", out _txtRemark, Order.Remark);
        mainStack.Children.Add(grid);

        var detailBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        var btnAddDetail = new Button { Content = "+ 添加商品", Background = new SolidColorBrush(Color.FromRgb(24, 144, 255)),
            Foreground = Brushes.White, Width = 100, Height = 32, BorderThickness = new Thickness(0), FontSize = 13 };
        btnAddDetail.Click += BtnAddDetail_Click;
        detailBar.Children.Add(btnAddDetail);
        var btnDelDetail = new Button { Content = "删除行", Width = 80, Height = 32, Margin = new Thickness(8, 0, 0, 0) };
        btnDelDetail.Click += (s, e) => { if (_dgDetails?.SelectedItem is SalesDetail d) { Details.Remove(d); UpdateTotal(); } };
        detailBar.Children.Add(btnDelDetail);
        _txtTotalAmount = new TextBlock { Text = "合计：¥0.00", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 0, 0),
            FontWeight = FontWeights.Bold, FontSize = 14 };
        detailBar.Children.Add(_txtTotalAmount);
        mainStack.Children.Add(detailBar);

        _dgDetails = new DataGrid { Height = 200, AutoGenerateColumns = false, IsReadOnly = false };
        _dgDetails.Columns.Add(new DataGridTextColumn { Header = "商品编码", Binding = new Binding("ProductCode"), Width = 100, IsReadOnly = true });
        _dgDetails.Columns.Add(new DataGridTextColumn { Header = "商品名称", Binding = new Binding("ProductName"), Width = 140, IsReadOnly = true });
        _dgDetails.Columns.Add(new DataGridTextColumn { Header = "数量", Binding = new Binding("Quantity"), Width = 80 });
        _dgDetails.Columns.Add(new DataGridTextColumn { Header = "单价", Binding = new Binding("Price") { StringFormat = "F2" }, Width = 90 });
        _dgDetails.Columns.Add(new DataGridTextColumn { Header = "金额", Binding = new Binding("Amount") { StringFormat = "F2" }, Width = 100 });
        _dgDetails.ItemsSource = Details;
        mainStack.Children.Add(_dgDetails);

        var btnBar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var btnCancel = new Button { Content = "取消", Width = 80, Height = 36, Margin = new Thickness(0, 0, 12, 0) };
        btnCancel.Click += (s, e) => { DialogResult = false; Close(); };
        btnBar.Children.Add(btnCancel);
        var btnOk = new Button { Content = "确定", Width = 80, Height = 36,
            Background = new SolidColorBrush(Color.FromRgb(24, 144, 255)), Foreground = Brushes.White, BorderThickness = new Thickness(0) };
        btnOk.Click += BtnOk_Click;
        btnBar.Children.Add(btnOk);
        mainStack.Children.Add(btnBar);

        outerBorder.Child = mainStack;
        Content = outerBorder;
    }

    private void AddLabeledTextBox(Grid g, ref int row, string label, out TextBox tb, string? val = null)
    {
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        g.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102)) });
        tb = new TextBox { Text = val ?? "", VerticalContentAlignment = VerticalAlignment.Center };
        Grid.SetRow(tb, row); Grid.SetColumn(tb, 1);
        g.Children.Add(tb);
        row++;
    }

    private void AddLabeledComboBox(Grid g, ref int row, string label, out ComboBox cb, IEnumerable<object> items, string dp, string svp)
    {
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        g.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102)) });
        cb = new ComboBox { DisplayMemberPath = dp, SelectedValuePath = svp, ItemsSource = items };
        Grid.SetRow(cb, row); Grid.SetColumn(cb, 1);
        g.Children.Add(cb);
        row++;
    }

    private void AddLabeledDatePicker(Grid g, ref int row, string label, out DatePicker dp, DateTime? val)
    {
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        g.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102)) });
        dp = new DatePicker { SelectedDate = val ?? DateTime.Now };
        Grid.SetRow(dp, row); Grid.SetColumn(dp, 1);
        g.Children.Add(dp);
        row++;
    }

    private void BtnAddDetail_Click(object? sender, RoutedEventArgs e)
    {
        var selDlg = new ProductSelectDialog();
        selDlg.Owner = this;
        if (selDlg.ShowDialog() == true && selDlg.SelectedProduct != null)
        {
            Details.Add(new SalesDetail
            {
                ProductId = selDlg.SelectedProduct.Id,
                ProductCode = selDlg.SelectedProduct.Code,
                ProductName = selDlg.SelectedProduct.Name,
                Quantity = 1,
                Price = selDlg.SelectedProduct.SalePrice,
                Amount = selDlg.SelectedProduct.SalePrice
            });
            UpdateTotal();
        }
    }

    private void UpdateTotal()
    {
        var total = Details.Sum(d => d.Quantity * d.Price);
        if (_txtTotalAmount != null) _txtTotalAmount.Text = $"合计：¥{total:F2}";
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        if (_cboCustomer?.SelectedValue is int cid && cid > 0)
            Order.CustomerId = cid;
        else { MessageBox.Show("请选择客户"); return; }
        if (_cboWarehouse?.SelectedValue is int wid && wid > 0)
            Order.WarehouseId = wid;
        else { MessageBox.Show("请选择仓库"); return; }

        Order.OrderNo = string.IsNullOrEmpty(_txtOrderNo!.Text.Trim()) ? Order.OrderNo : _txtOrderNo.Text.Trim();
        Order.OrderDate = _dpOrderDate?.SelectedDate ?? DateTime.Now;
        Order.Remark = _txtRemark?.Text.Trim();
        Order.TotalAmount = Details.Sum(d => d.Quantity * d.Price);
        Order.Details = Details.ToList();

        DialogResult = true;
        Close();
    }
}


/// <summary>
/// 商品选择对话框（用于采购/销售单添加商品时快速搜索选择）
/// </summary>
public class ProductSelectDialog : Window
{
    public Product? SelectedProduct { get; private set; }
    private DataGrid? _dg;
    private TextBox? _txtSearch;

    public ProductSelectDialog()
    {
        Title = "选择商品";
        Width = 600;
        Height = 450;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(245, 247, 250));
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;

        BuildUI();
        Refresh();
    }

    private void BuildUI()
    {
        var outerBorder = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(8) };
        var mainStack = new StackPanel { Margin = new Thickness(24) };

        mainStack.Children.Add(new TextBlock
        {
            Text = "选择商品",
            FontSize = 18, FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(24, 144, 255)),
            Margin = new Thickness(0, 0, 0, 12)
        });

        var searchBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        _txtSearch = new TextBox { Width = 300, Height = 32, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 0, 0, 0) };
        _txtSearch.TextChanged += (s, e) => Refresh();
        searchBar.Children.Add(_txtSearch);
        var btnSearch = new Button { Content = "搜索", Width = 60, Height = 32, Margin = new Thickness(8, 0, 0, 0) };
        btnSearch.Click += (s, e) => Refresh();
        searchBar.Children.Add(btnSearch);
        mainStack.Children.Add(searchBar);

        _dg = new DataGrid { Height = 260, AutoGenerateColumns = false, IsReadOnly = true };
        _dg.Columns.Add(new DataGridTextColumn { Header = "编码", Binding = new Binding("Code"), Width = 100 });
        _dg.Columns.Add(new DataGridTextColumn { Header = "名称", Binding = new Binding("Name"), Width = 160 });
        _dg.Columns.Add(new DataGridTextColumn { Header = "规格", Binding = new Binding("Spec"), Width = 100 });
        _dg.Columns.Add(new DataGridTextColumn { Header = "成本价", Binding = new Binding("CostPrice") { StringFormat = "F2" }, Width = 80 });
        _dg.Columns.Add(new DataGridTextColumn { Header = "销售价", Binding = new Binding("SalePrice") { StringFormat = "F2" }, Width = 80 });
        _dg.MouseDoubleClick += (s, e) => SelectProduct();
        mainStack.Children.Add(_dg);

        var btnBar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var btnCancel = new Button { Content = "取消", Width = 80, Height = 36, Margin = new Thickness(0, 0, 12, 0) };
        btnCancel.Click += (s, e) => { DialogResult = false; Close(); };
        btnBar.Children.Add(btnCancel);
        var btnOk = new Button { Content = "选择", Width = 80, Height = 36,
            Background = new SolidColorBrush(Color.FromRgb(24, 144, 255)), Foreground = Brushes.White, BorderThickness = new Thickness(0) };
        btnOk.Click += (s, e) => SelectProduct();
        btnBar.Children.Add(btnOk);
        mainStack.Children.Add(btnBar);

        outerBorder.Child = mainStack;
        Content = outerBorder;
    }

    private void Refresh()
    {
        if (_dg == null) return;
        var kw = _txtSearch?.Text.Trim();
        var products = DatabaseService.GetProducts();
        if (!string.IsNullOrEmpty(kw))
            products = products.Where(p =>
                (p.Name?.Contains(kw) ?? false) ||
                (p.Code?.Contains(kw) ?? false) ||
                (p.Spec?.Contains(kw) ?? false) ||
                (p.Barcode?.Contains(kw) ?? false)).ToList();
        _dg.ItemsSource = products;
    }

    private void SelectProduct()
    {
        SelectedProduct = _dg?.SelectedItem as Product;
        if (SelectedProduct == null) { MessageBox.Show("请选择商品"); return; }
        DialogResult = true;
        Close();
    }
}