using System;
using System.Collections.Generic;

namespace ErpWpf.Models;

/// <summary>
/// 系统用户 - 管理登录账号和权限
/// </summary>
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string RealName { get; set; } = "";
    public string Role { get; set; } = "operator";
    public int Level { get; set; } = 3; // 1=最高管理员, 2=经理, 3=操作员
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsActive { get; set; } = true;

    public bool IsTopLevel => Level == 1;
    public string LevelName => Level switch { 1 => "最高管理员", 2 => "经理", _ => "操作员" };
}

/// <summary>系统配置项</summary>
public class SystemConfig
{
    public int Id { get; set; }
    public string ConfigKey { get; set; } = "";
    public string ConfigValue { get; set; } = "";
}

/// <summary>价格等级（1-10级）</summary>
public class PriceLevel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int LevelIndex { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>商品分类 - 支持树形结构（ParentId）</summary>
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int? ParentId { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>商品多单位（如1箱=12瓶）</summary>
public class ProductUnit
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string UnitName { get; set; } = "";
    public decimal Ratio { get; set; } = 1;
    public decimal Price { get; set; }
    public bool IsBase { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>商品品牌</summary>
public class Brand
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Remark { get; set; }
}

/// <summary>资金账户</summary>
public class Account
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string AccountNo { get; set; } = "";
    public string AccountType { get; set; } = ""; // 银行账户/现金/微信/支付宝等
    public decimal Balance { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>仓库</summary>
public class Warehouse
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>商品 - 核心数据模型，包含基本信息、价格、批次、套装等属性</summary>
public class Product
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string Unit { get; set; } = "个";
    public string? Spec { get; set; }
    public string? Barcode { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SalePrice { get; set; }
    public int MinStock { get; set; }
    public int MaxStock { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsActive { get; set; } = true;
    public bool IsMall { get; set; }
    public string? ImageUrl { get; set; }
    public string? MallDesc { get; set; }
    // ---- 新增字段 ----
    public int BrandId { get; set; }
    public string BrandName { get; set; } = "";
    public string? Origin { get; set; }
    public decimal Weight { get; set; }
    // 10级价格
    public decimal Price1 { get; set; }
    public decimal Price2 { get; set; }
    public decimal Price3 { get; set; }
    public decimal Price4 { get; set; }
    public decimal Price5 { get; set; }
    public decimal Price6 { get; set; }
    public decimal Price7 { get; set; }
    public decimal Price8 { get; set; }
    public decimal Price9 { get; set; }
    public decimal Price10 { get; set; }
    // 批次保质期
    public bool EnableBatch { get; set; }
    public bool EnableShelfLife { get; set; }
    public int ShelfLifeDays { get; set; }
    // 套装
    public bool IsBundle { get; set; }
}

/// <summary>供应商</summary>
public class Supplier
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Contact { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Remark { get; set; }
    public string? Email { get; set; }
    public string? BankAccount { get; set; }
    public string? BankName { get; set; }
    public string? WeChat { get; set; }
    public string? TaxNo { get; set; }
    public string? DeliveryAddress { get; set; }
    public DateTime? Birthday { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>客户</summary>
public class Customer
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Contact { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Remark { get; set; }
    public string? Email { get; set; }
    public string? BankAccount { get; set; }
    public string? BankName { get; set; }
    public string? WeChat { get; set; }
    public string? TaxNo { get; set; }
    public string? DeliveryAddress { get; set; }
    public DateTime? Birthday { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>采购订单 - 记录向供应商采购商品的信息</summary>
public class PurchaseOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = "";
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = "";
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public DateTime? DueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountRate { get; set; } = 100;
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? AttachmentPath { get; set; }
    public List<PurchaseDetail> Details { get; set; } = new();
}

/// <summary>采购订单明细 - 记录采购订单中每个商品的数量、价格等信息</summary>
public class PurchaseDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Amount { get; set; }
    public decimal DiscountRate { get; set; } = 100;
    public string? BatchNo { get; set; }
    public DateTime? ProductionDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
}

/// <summary>销售订单 - 记录向客户销售商品的信息</summary>
public class SalesOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = "";
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public DateTime? DueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountRate { get; set; } = 100;
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? AttachmentPath { get; set; }
    public List<SalesDetail> Details { get; set; } = new();
}

/// <summary>销售订单明细 - 记录销售订单中每个商品的数量、价格等信息</summary>
public class SalesDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Amount { get; set; }
    public decimal DiscountRate { get; set; } = 100;
    public string? BatchNo { get; set; }
    public decimal CostPrice { get; set; }
}

/// <summary>库存 - 记录每个商品在各仓库中的库存数量和成本</summary>
public class Inventory
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal AvgCost { get; set; }
    public decimal TotalValue { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    public string? BatchNo { get; set; }
    public DateTime? ProductionDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
}

/// <summary>库存流水日志 - 记录所有库存变动的历史</summary>
public class InventoryLog
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = "";
    public string Type { get; set; } = "";
    public int ChangeQuantity { get; set; }
    public int BeforeQuantity { get; set; }
    public int AfterQuantity { get; set; }
    public string? RefOrderNo { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>商城订单 - 来自线上商城的客户订单</summary>
public class MallOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public string? CustomerAddress { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "pending";
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<MallOrderDetail> Details { get; set; } = new();
}

/// <summary>商城订单明细</summary>
public class MallOrderDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Amount { get; set; }
}

/// <summary>系统操作日志 - 记录用户的操作行为</summary>
public class SystemLog
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    public string Action { get; set; } = "";
    public string? Detail { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>经营报表数据 - 用于统计商品销售和利润情况</summary>
public class ReportData
{
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string? CategoryName { get; set; }
    public string Unit { get; set; } = "";
    public decimal AvgCostPrice { get; set; }
    public decimal AvgSalePrice { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal ProfitRate { get; set; }
    public int TotalSold { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalCost { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal StockValue { get; set; }
}

// ==================== 采购退货 ====================

/// <summary>采购退货单</summary>
public class PurchaseReturnOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public int PurchaseOrderId { get; set; }
    public string PurchaseOrderNo { get; set; } = "";
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = "";
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = "";
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<PurchaseReturnDetail> Details { get; set; } = new();
}

/// <summary>采购退货明细</summary>
public class PurchaseReturnDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Amount { get; set; }
}

// ==================== 销售退货 ====================

/// <summary>销售退货单</summary>
public class SalesReturnOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public int SalesOrderId { get; set; }
    public string SalesOrderNo { get; set; } = "";
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = "";
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<SalesReturnDetail> Details { get; set; } = new();
}

/// <summary>销售退货明细</summary>
public class SalesReturnDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Amount { get; set; }
}

// ==================== 库存盘点 ====================

/// <summary>库存盘点单</summary>
public class InventoryCheck
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = "";
    public DateTime CheckDate { get; set; } = DateTime.Now;
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<InventoryCheckDetail> Details { get; set; } = new();
}

/// <summary>库存盘点明细 - 记录盘点时系统数量与实际数量的差异</summary>
public class InventoryCheckDetail
{
    public int Id { get; set; }
    public int CheckId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int SysQuantity { get; set; }
    public int ActualQuantity { get; set; }
    public int DiffQuantity { get; set; }
    public decimal CostPrice { get; set; }
    public decimal DiffAmount { get; set; }
}

// ==================== 资金管理 ====================

/// <summary>收款单 - 记录客户付款信息</summary>
public class Receipt
{
    public int Id { get; set; }
    public string ReceiptNo { get; set; } = "";
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public int? SalesOrderId { get; set; }
    public string? SalesOrderNo { get; set; }
    public decimal Amount { get; set; }
    public string PayMethod { get; set; } = "银行转账";
    public DateTime ReceiptDate { get; set; } = DateTime.Now;
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? AttachmentPath { get; set; }
}

/// <summary>付款单 - 记录向供应商付款的信息</summary>
public class Payment
{
    public int Id { get; set; }
    public string PaymentNo { get; set; } = "";
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = "";
    public int? PurchaseOrderId { get; set; }
    public string? PurchaseOrderNo { get; set; }
    public decimal Amount { get; set; }
    public string PayMethod { get; set; } = "银行转账";
    public DateTime PaymentDate { get; set; } = DateTime.Now;
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? AttachmentPath { get; set; }
}

/// <summary>财务记录 - 统一的收付款记录视图</summary>
public class FinancialRecord
{
    public int Id { get; set; }
    public string RecordType { get; set; } = "";
    public string RecordNo { get; set; } = "";
    public string PartnerName { get; set; } = "";
    public string? RefOrderNo { get; set; }
    public decimal Amount { get; set; }
    public string PayMethod { get; set; } = "";
    public DateTime RecordDate { get; set; }
    public string Status { get; set; } = "";
}

/// <summary>应收应付汇总 - 按往来单位统计应收应付余额</summary>
public class ArApSummary
{
    public string PartnerName { get; set; } = "";
    public string PartnerType { get; set; } = "";
    public decimal TotalOrderAmount { get; set; }
    public decimal TotalPaidAmount { get; set; }
    public decimal Balance { get; set; }
}

/// <summary>采购统计数据 - 用于采购统计报表</summary>
public class PurchaseReportData
{
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string? CategoryName { get; set; }
    public string Unit { get; set; } = "";
    public decimal AvgPrice { get; set; }
    public int TotalPurchased { get; set; }
    public decimal TotalAmount { get; set; }
    public string? SupplierName { get; set; }
}

/// <summary>利润汇总 - 按期间统计收入、成本、利润等财务指标</summary>
public class ProfitSummary
{
    public string Period { get; set; } = "";
    public decimal SalesRevenue { get; set; }
    public decimal SalesCost { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal ProfitRate { get; set; }
    public decimal PurchaseAmount { get; set; }
    public decimal NetCashFlow { get; set; }
    public decimal ReceivedAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal ArBalance { get; set; }
    public decimal ApBalance { get; set; }
}

// ==================== 组装拆卸 ====================

/// <summary>组装拆卸单（assembly=组装, disassembly=拆卸）</summary>
public class AssemblyOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public string OrderType { get; set; } = "assembly";
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = "";
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<AssemblyDetail> Details { get; set; } = new();
}

/// <summary>组装拆卸明细 - 记录组成商品的子件和数量</summary>
public class AssemblyDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal CostPrice { get; set; }
}

// ==================== 仓库调拨 ====================

/// <summary>仓库调拨单 - 记录商品在不同仓库之间的转移</summary>
public class TransferOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public int FromWarehouseId { get; set; }
    public string FromWarehouseName { get; set; } = "";
    public int ToWarehouseId { get; set; }
    public string ToWarehouseName { get; set; } = "";
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<TransferDetail> Details { get; set; } = new();
}

/// <summary>调拨明细 - 记录调拨单中每个商品的调拨数量</summary>
public class TransferDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
}

// ==================== 销售报价单 ====================

/// <summary>销售报价单 - 向客户提供的商品报价</summary>
public class Quotation
{
    public int Id { get; set; }
    public string QuotationNo { get; set; } = "";
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public DateTime QuotationDate { get; set; } = DateTime.Now;
    public DateTime? ValidUntil { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<QuotationDetail> Details { get; set; } = new();
}

/// <summary>销售报价明细</summary>
public class QuotationDetail
{
    public int Id { get; set; }
    public int QuotationId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Amount { get; set; }
}

// ==================== 套装商品BOM ====================

/// <summary>套装商品BOM - 定义套装商品由哪些子件组成</summary>
public class BundleItem
{
    public int Id { get; set; }
    public int BundleProductId { get; set; }
    public int ComponentProductId { get; set; }
    public string ComponentName { get; set; } = "";
    public string ComponentCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
}

// ==================== 其他收支 ====================

/// <summary>其他收支单（日常杂项收支记录）</summary>
public class OtherTransaction
{
    public int Id { get; set; }
    public string TransactionNo { get; set; } = "";     // 单据编号 XT+时间戳
    public string OrderNo { get; set; } = "";            // 兼容别名
    public string Direction { get; set; } = "收入";      // 收入/支出
    public string TransactionType { get; set; } = "收入"; // 兼容别名
    public string Category { get; set; } = "";           // 收支类别：日常开支、运费、手续费、利息、其他收入等
    public decimal Amount { get; set; }
    public string? PartnerName { get; set; }             // 往来单位（可选）
    public string PayMethod { get; set; } = "银行转账";   // 结算方式
    public DateTime TransactionDate { get; set; } = DateTime.Now;
    public string Status { get; set; } = "confirmed";    // draft/confirmed
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>账户资金流水（统一视图）</summary>
public class AccountFlow
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public string AccountName { get; set; } = "";
    public string FlowType { get; set; } = "";  // 收款/付款/其他收入/其他支出
    public string FlowNo { get; set; } = "";
    public string Direction { get; set; } = "收入";
    public string PartnerName { get; set; } = "";
    public decimal Amount { get; set; }         // 正=流入, 负=流出
    public decimal Balance { get; set; }
    public string PayMethod { get; set; } = "";
    public string? RefOrderNo { get; set; }
    public DateTime FlowDate { get; set; }
    public string Status { get; set; } = "";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>往来对账单</summary>
public class Reconciliation
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public string PartnerName { get; set; } = "";
    public string PartnerType { get; set; } = ""; // supplier / customer
    public decimal OpeningBalance { get; set; }
    public decimal PeriodAmount { get; set; }
    public decimal ClosingBalance { get; set; }
    public DateTime ReconciliationDate { get; set; } = DateTime.Now;
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>往来对账明细</summary>
public class ReconciliationItem
{
    public string PartnerName { get; set; } = "";
    public string PartnerType { get; set; } = ""; // 客户/供应商
    public decimal OpeningBalance { get; set; }    // 期初余额
    public decimal CurrentSales { get; set; }      // 本期销售/采购
    public decimal CurrentReceived { get; set; }   // 本期收/付款
    public decimal ClosingBalance { get; set; }    // 期末余额
}

// ==================== 库存管理扩展 ====================

/// <summary>报损单</summary>
public class LossOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = "";
    public string? LossReason { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<LossDetail> Details { get; set; } = new();
}

/// <summary>报损明细行 - 记录报损商品的数量和成本</summary>
public class LossDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal CostPrice { get; set; }
    public decimal Amount { get; set; }
}

/// <summary>报溢单</summary>
public class GainOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = "";
    public string? GainReason { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "draft";
    public string? Remark { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<GainDetail> Details { get; set; } = new();
}

/// <summary>报溢明细行 - 记录报溢商品的数量和成本</summary>
public class GainDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal CostPrice { get; set; }
    public decimal Amount { get; set; }
}

// ==================== 基础资料扩展 ====================

/// <summary>部门</summary>
public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int? ParentId { get; set; }
    public string? ParentName { get; set; }
    public string? Manager { get; set; }
    public string? Phone { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>员工</summary>
public class Employee
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Position { get; set; }
    public DateTime? HireDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}   

   
   