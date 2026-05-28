using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using System.IO;
using System.Linq;
using ErpWpf.Models;

namespace ErpWpf.Services;

public static class DatabaseService
{
    private static readonly string DbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "erp.db");
    private static readonly string ConnStr = $"Data Source={DbPath}";

    /// <summary>创建新的 SQLite 数据库连接</summary>
    public static SqliteConnection GetConnection() => new SqliteConnection(ConnStr);

    // ==================== 初始化 ====================
    /// <summary>初始化数据库：创建所有表结构并填充种子数据</summary>
    public static void Initialize()
    {
        using var conn = GetConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = GetCreateTablesSql();
        cmd.ExecuteNonQuery();
    }
    // 数据库字段迁移（给已有表添加新列）
    // 为已有表添加新列，兼容数据库结构升级
    private static void MigrateColumns(SqliteConnection conn)
        { 

        // 种子数据
        SeedData(conn);
    }

    //private static void MigrateColumns(SqliteConnection conn)
    //{
    //    void AddColumnIfNotExists(string table, string column, string type)
    //    {
    //        try { conn.ExecuteNonQuery($"ALTER TABLE {table} ADD COLUMN {column} {type}"); } catch { /* column already exists */ }
    //    }
    //    // 客户/供应商新字段
    //    foreach (var tbl in new[] { "customers", "suppliers" })
    //    {
    //        AddColumnIfNotExists(tbl, "email", "TEXT");
    //        AddColumnIfNotExists(tbl, "bank_account", "TEXT");
    //        AddColumnIfNotExists(tbl, "bank_name", "TEXT");
    //        AddColumnIfNotExists(tbl, "wechat", "TEXT");
    //        AddColumnIfNotExists(tbl, "tax_no", "TEXT");
    //        AddColumnIfNotExists(tbl, "delivery_address", "TEXT");
    //        AddColumnIfNotExists(tbl, "birthday", "TEXT");
    //    }
    //    // 订单附件字段
    //    AddColumnIfNotExists("purchase_orders", "attachment_path", "TEXT");
    //    AddColumnIfNotExists("sales_orders", "attachment_path", "TEXT");
    //    AddColumnIfNotExists("receipts", "attachment_path", "TEXT");
    //    AddColumnIfNotExists("payments", "attachment_path", "TEXT");
    //}

    private static string GetCreateTablesSql()
    {
        return @"
CREATE TABLE IF NOT EXISTS users (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    username TEXT NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    real_name TEXT NOT NULL DEFAULT '',
    role TEXT NOT NULL DEFAULT 'operator',
    level INTEGER NOT NULL DEFAULT 3,
    created_at DATETIME DEFAULT (datetime('now','localtime')),
    is_active INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS system_config (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    config_key TEXT NOT NULL UNIQUE,
    config_value TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS categories (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    parent_id INTEGER,
    sort_order INTEGER DEFAULT 0,
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS brands (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    remark TEXT
);

CREATE TABLE IF NOT EXISTS price_levels (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    level_index INTEGER NOT NULL DEFAULT 1,
    is_active INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS warehouses (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    address TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS suppliers (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    code TEXT NOT NULL DEFAULT '',
    name TEXT NOT NULL,
    contact TEXT,
    phone TEXT,
    address TEXT,
    remark TEXT,
    email TEXT,
    bank_account TEXT,
    bank_name TEXT,
    wechat TEXT,
    tax_no TEXT,
    delivery_address TEXT,
    birthday TEXT,
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS customers (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    code TEXT NOT NULL DEFAULT '',
    name TEXT NOT NULL,
    contact TEXT,
    phone TEXT,
    address TEXT,
    remark TEXT,
    email TEXT,
    bank_account TEXT,
    bank_name TEXT,
    wechat TEXT,
    tax_no TEXT,
    delivery_address TEXT,
    birthday TEXT,
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS products (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    code TEXT NOT NULL DEFAULT '',
    name TEXT NOT NULL,
    category_id INTEGER DEFAULT 0,
    unit TEXT DEFAULT '个',
    spec TEXT,
    barcode TEXT,
    cost_price REAL DEFAULT 0,
    sale_price REAL DEFAULT 0,
    min_stock INTEGER DEFAULT 0,
    max_stock INTEGER DEFAULT 0,
    remark TEXT,
    created_at DATETIME DEFAULT (datetime('now','localtime')),
    is_active INTEGER DEFAULT 1,
    is_mall INTEGER DEFAULT 0,
    image_url TEXT,
    mall_desc TEXT,
    brand_id INTEGER DEFAULT 0,
    origin TEXT,
    weight REAL DEFAULT 0,
    price1 REAL DEFAULT 0,
    price2 REAL DEFAULT 0,
    price3 REAL DEFAULT 0,
    price4 REAL DEFAULT 0,
    price5 REAL DEFAULT 0,
    price6 REAL DEFAULT 0,
    price7 REAL DEFAULT 0,
    price8 REAL DEFAULT 0,
    price9 REAL DEFAULT 0,
    price10 REAL DEFAULT 0,
    enable_batch INTEGER DEFAULT 0,
    enable_shelf_life INTEGER DEFAULT 0,
    shelf_life_days INTEGER DEFAULT 0,
    is_bundle INTEGER DEFAULT 0
);

CREATE TABLE IF NOT EXISTS product_units (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    product_id INTEGER NOT NULL,
    unit_name TEXT NOT NULL,
    ratio REAL DEFAULT 1,
    price REAL DEFAULT 0,
    is_base INTEGER DEFAULT 0,
    sort_order INTEGER DEFAULT 0
);

CREATE TABLE IF NOT EXISTS bundle_items (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    bundle_product_id INTEGER NOT NULL,
    component_product_id INTEGER NOT NULL,
    quantity INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS purchase_orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL,
    supplier_id INTEGER,
    supplier_name TEXT DEFAULT '',
    warehouse_id INTEGER,
    warehouse_name TEXT DEFAULT '',
    order_date DATETIME DEFAULT (datetime('now','localtime')),
    total_amount REAL DEFAULT 0,
    discount_rate REAL DEFAULT 100,
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS purchase_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0,
    price REAL DEFAULT 0,
    amount REAL DEFAULT 0,
    discount_rate REAL DEFAULT 100,
    batch_no TEXT,
    production_date DATETIME,
    expiry_date DATETIME
);

CREATE TABLE IF NOT EXISTS sales_orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL,
    customer_id INTEGER,
    customer_name TEXT DEFAULT '',
    warehouse_id INTEGER,
    warehouse_name TEXT DEFAULT '',
    order_date DATETIME DEFAULT (datetime('now','localtime')),
    total_amount REAL DEFAULT 0,
    discount_rate REAL DEFAULT 100,
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS sales_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0,
    price REAL DEFAULT 0,
    amount REAL DEFAULT 0,
    discount_rate REAL DEFAULT 100,
    batch_no TEXT,
    cost_price REAL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS inventory (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    product_id INTEGER NOT NULL,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    warehouse_id INTEGER,
    warehouse_name TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0,
    avg_cost REAL DEFAULT 0,
    total_value REAL DEFAULT 0,
    updated_at DATETIME DEFAULT (datetime('now','localtime')),
    batch_no TEXT,
    production_date DATETIME,
    expiry_date DATETIME
);

CREATE TABLE IF NOT EXISTS inventory_logs (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    warehouse_id INTEGER,
    warehouse_name TEXT DEFAULT '',
    type TEXT DEFAULT '',
    change_quantity INTEGER DEFAULT 0,
    before_quantity INTEGER DEFAULT 0,
    after_quantity INTEGER DEFAULT 0,
    ref_order_no TEXT,
    created_by INTEGER,
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS mall_orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL,
    customer_name TEXT DEFAULT '',
    customer_phone TEXT DEFAULT '',
    customer_address TEXT,
    total_amount REAL DEFAULT 0,
    status TEXT DEFAULT 'pending',
    remark TEXT,
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS mall_order_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL,
    product_id INTEGER,
    quantity INTEGER DEFAULT 0,
    price REAL DEFAULT 0,
    amount REAL DEFAULT 0
);

-- ============ 组装拆卸 ============
CREATE TABLE IF NOT EXISTS assembly_orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL,
    order_type TEXT DEFAULT 'assembly',
    warehouse_id INTEGER,
    warehouse_name TEXT DEFAULT '',
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0,
    order_date DATETIME DEFAULT (datetime('now','localtime')),
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS assembly_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0,
    cost_price REAL DEFAULT 0
);

-- ============ 调拨单 ============
CREATE TABLE IF NOT EXISTS transfer_orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL,
    from_warehouse_id INTEGER,
    from_warehouse_name TEXT DEFAULT '',
    to_warehouse_id INTEGER,
    to_warehouse_name TEXT DEFAULT '',
    order_date DATETIME DEFAULT (datetime('now','localtime')),
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS transfer_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0
);

-- ============ 报价单 ============
CREATE TABLE IF NOT EXISTS quotations (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    quotation_no TEXT NOT NULL,
    customer_id INTEGER,
    customer_name TEXT DEFAULT '',
    quotation_date DATETIME DEFAULT (datetime('now','localtime')),
    valid_until DATETIME,
    total_amount REAL DEFAULT 0,
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS quotation_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    quotation_id INTEGER NOT NULL,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0,
    price REAL DEFAULT 0,
    amount REAL DEFAULT 0
);

-- ============ 采购退货 ============
CREATE TABLE IF NOT EXISTS purchase_return_orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL,
    purchase_order_id INTEGER,
    purchase_order_no TEXT DEFAULT '',
    supplier_id INTEGER,
    supplier_name TEXT DEFAULT '',
    warehouse_id INTEGER,
    warehouse_name TEXT DEFAULT '',
    order_date DATETIME DEFAULT (datetime('now','localtime')),
    total_amount REAL DEFAULT 0,
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS purchase_return_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0,
    price REAL DEFAULT 0,
    amount REAL DEFAULT 0
);

-- ============ 销售退货 ============
CREATE TABLE IF NOT EXISTS sales_return_orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL,
    sales_order_id INTEGER,
    sales_order_no TEXT DEFAULT '',
    customer_id INTEGER,
    customer_name TEXT DEFAULT '',
    warehouse_id INTEGER,
    warehouse_name TEXT DEFAULT '',
    order_date DATETIME DEFAULT (datetime('now','localtime')),
    total_amount REAL DEFAULT 0,
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS sales_return_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0,
    price REAL DEFAULT 0,
    amount REAL DEFAULT 0
);

-- ============ 盘点单 ============
CREATE TABLE IF NOT EXISTS inventory_checks (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL,
    warehouse_id INTEGER,
    warehouse_name TEXT DEFAULT '',
    check_date DATETIME DEFAULT (datetime('now','localtime')),
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS inventory_check_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    check_id INTEGER NOT NULL,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    sys_quantity INTEGER DEFAULT 0,
    actual_quantity INTEGER DEFAULT 0,
    diff_quantity INTEGER DEFAULT 0,
    cost_price REAL DEFAULT 0,
    diff_amount REAL DEFAULT 0
);

-- ============ 资金管理 ============
CREATE TABLE IF NOT EXISTS receipts (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    receipt_no TEXT NOT NULL,
    customer_id INTEGER,
    customer_name TEXT DEFAULT '',
    sales_order_id INTEGER,
    sales_order_no TEXT,
    amount REAL DEFAULT 0,
    pay_method TEXT DEFAULT '银行转账',
    receipt_date DATETIME DEFAULT (datetime('now','localtime')),
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS payments (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    payment_no TEXT NOT NULL,
    supplier_id INTEGER,
    supplier_name TEXT DEFAULT '',
    purchase_order_id INTEGER,
    purchase_order_no TEXT,
    amount REAL DEFAULT 0,
    pay_method TEXT DEFAULT '银行转账',
    payment_date DATETIME DEFAULT (datetime('now','localtime')),
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS system_logs (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    user_id INTEGER,
    username TEXT DEFAULT '',
    action TEXT DEFAULT '',
    detail TEXT,
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

-- ============ 其他收支 ============
CREATE TABLE IF NOT EXISTS other_transactions (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    transaction_no TEXT NOT NULL,
    direction TEXT DEFAULT '收入',
    category TEXT DEFAULT '',
    amount REAL DEFAULT 0,
    partner_name TEXT DEFAULT '',
    pay_method TEXT DEFAULT '银行转账',
    transaction_date DATETIME DEFAULT (datetime('now','localtime')),
    status TEXT DEFAULT 'confirmed',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

-- ============ 报损单 ============
CREATE TABLE IF NOT EXISTS loss_orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL,
    warehouse_id INTEGER,
    warehouse_name TEXT DEFAULT '',
    order_date DATETIME DEFAULT (datetime('now','localtime')),
    total_amount REAL DEFAULT 0,
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS loss_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0,
    cost_price REAL DEFAULT 0,
    amount REAL DEFAULT 0
);

-- ============ 报溢单 ============
CREATE TABLE IF NOT EXISTS gain_orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL,
    warehouse_id INTEGER,
    warehouse_name TEXT DEFAULT '',
    order_date DATETIME DEFAULT (datetime('now','localtime')),
    total_amount REAL DEFAULT 0,
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS gain_details (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL,
    product_id INTEGER,
    product_name TEXT DEFAULT '',
    product_code TEXT DEFAULT '',
    unit TEXT DEFAULT '',
    quantity INTEGER DEFAULT 0,
    cost_price REAL DEFAULT 0,
    amount REAL DEFAULT 0
);

-- ============ 部门 ============
CREATE TABLE IF NOT EXISTS departments (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    remark TEXT,
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

-- ============ 员工 ============
CREATE TABLE IF NOT EXISTS employees (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    code TEXT NOT NULL DEFAULT '',
    name TEXT NOT NULL,
    department_id INTEGER DEFAULT 0,
    department_name TEXT DEFAULT '',
    phone TEXT,
    position TEXT,
    is_active INTEGER DEFAULT 1,
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

-- ============ 资金账户 ============
CREATE TABLE IF NOT EXISTS accounts (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    account_no TEXT DEFAULT '',
    account_type TEXT DEFAULT '',
    balance REAL DEFAULT 0,
    remark TEXT,
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

-- ============ 账户流水 ============
CREATE TABLE IF NOT EXISTS account_flows (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    account_id INTEGER DEFAULT 0,
    account_name TEXT DEFAULT '',
    flow_type TEXT DEFAULT '',
    flow_no TEXT DEFAULT '',
    direction TEXT DEFAULT '收入',
    partner_name TEXT DEFAULT '',
    amount REAL DEFAULT 0,
    balance REAL DEFAULT 0,
    pay_method TEXT DEFAULT '',
    ref_order_no TEXT,
    flow_date DATETIME,
    status TEXT DEFAULT 'confirmed',
    remark TEXT,
    created_by INTEGER DEFAULT 0,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);

-- ============ 往来对账 ============
CREATE TABLE IF NOT EXISTS reconciliations (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT DEFAULT '',
    partner_name TEXT DEFAULT '',
    partner_type TEXT DEFAULT '',
    opening_balance REAL DEFAULT 0,
    period_amount REAL DEFAULT 0,
    closing_balance REAL DEFAULT 0,
    reconciliation_date DATETIME,
    status TEXT DEFAULT 'draft',
    remark TEXT,
    created_by INTEGER DEFAULT 0,
    created_by_name TEXT DEFAULT '',
    created_at DATETIME DEFAULT (datetime('now','localtime'))
);
";
    }

    private static void SeedData(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();

        // 添加 level 列（兼容旧数据库）
        try
        {
            cmd.CommandText = "ALTER TABLE users ADD COLUMN level INTEGER NOT NULL DEFAULT 3";
            cmd.ExecuteNonQuery();
        }
        catch { /* 列已存在则忽略 */ }

        // 添加 due_date 列（兼容旧数据库）
        try { cmd.CommandText = "ALTER TABLE sales_orders ADD COLUMN due_date DATETIME"; cmd.ExecuteNonQuery(); } catch { }
        try { cmd.CommandText = "ALTER TABLE purchase_orders ADD COLUMN due_date DATETIME"; cmd.ExecuteNonQuery(); } catch { }

        // 最高管理员 Awell (Level 1)
        var awellHash = BCrypt.Net.BCrypt.HashPassword("zaw7765472");
        cmd.CommandText = "SELECT COUNT(*) FROM users WHERE username='Awell'";
        var awellExists = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        if (!awellExists)
        {
            cmd.CommandText = "INSERT INTO users(username,password_hash,real_name,role,level) VALUES('Awell',@hash,'Awell','admin',1)";
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("@hash", awellHash);
            cmd.ExecuteNonQuery();
            cmd.Parameters.Clear();
        }

        // 默认管理员 admin (Level 2 经理)
        var adminHash = BCrypt.Net.BCrypt.HashPassword("admin123");
        cmd.CommandText = "SELECT COUNT(*) FROM users WHERE username='admin'";
        var adminExists = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        if (!adminExists)
        {
            cmd.CommandText = "INSERT INTO users(username,password_hash,real_name,role,level) VALUES('admin',@hash,'系统管理员','admin',2)";
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("@hash", adminHash);
            cmd.ExecuteNonQuery();
            cmd.Parameters.Clear();
        }
        else
        {
            // 如果 admin 已存在但密码是明文，升级为BCrypt
            cmd.CommandText = "SELECT password_hash FROM users WHERE username='admin'";
            var existingHash = cmd.ExecuteScalar()?.ToString() ?? "";
            if (!existingHash.StartsWith("$2"))
            {
                cmd.CommandText = "UPDATE users SET password_hash=@hash, level=2 WHERE username='admin'";
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@hash", adminHash);
                cmd.ExecuteNonQuery();
                cmd.Parameters.Clear();
            }
        }

        // 默认仓库
        cmd.CommandText = "INSERT OR IGNORE INTO warehouses(id,name,address) VALUES(1,'默认仓库','')";
        cmd.ExecuteNonQuery();
        // 默认价格等级
        cmd.CommandText = @"
INSERT OR IGNORE INTO price_levels(id,name,level_index) VALUES(1,'零售价',1);
INSERT OR IGNORE INTO price_levels(id,name,level_index) VALUES(2,'批发价1',2);
INSERT OR IGNORE INTO price_levels(id,name,level_index) VALUES(3,'批发价2',3);
INSERT OR IGNORE INTO price_levels(id,name,level_index) VALUES(4,'会员价',4);
INSERT OR IGNORE INTO price_levels(id,name,level_index) VALUES(5,'大客户价',5);
INSERT OR IGNORE INTO price_levels(id,name,level_index) VALUES(6,'等级6',6);
INSERT OR IGNORE INTO price_levels(id,name,level_index) VALUES(7,'等级7',7);
INSERT OR IGNORE INTO price_levels(id,name,level_index) VALUES(8,'等级8',8);
INSERT OR IGNORE INTO price_levels(id,name,level_index) VALUES(9,'等级9',9);
INSERT OR IGNORE INTO price_levels(id,name,level_index) VALUES(10,'等级10',10);
";
        cmd.ExecuteNonQuery();
    }

    // ==================== 通用执行方法 ====================
    /// <summary>
    /// 执行查询SQL并返回结果行列表
    /// </summary>
    public static List<Dictionary<string, object>> ExecuteQuery(string sql, Dictionary<string, object>? param = null)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery(sql, param);
    }

    /// <summary>执行非查询SQL（INSERT/UPDATE/DELETE），返回影响行数</summary>
    public static int ExecuteNonQuery(string sql, Dictionary<string, object>? param = null)
    {
        using var conn = GetConnection();
        return conn.ExecuteNonQuery(sql, param);
    }

    /// <summary>执行查询并返回第一行第一列的值</summary>
    public static object? ExecuteScalar(string sql, Dictionary<string, object>? param = null)
    {
        using var conn = GetConnection();
        return conn.ExecuteScalar(sql, param);
    }

    // ==================== 用户管理 ====================
    /// <summary>用户登录验证（支持BCrypt和明文密码兼容）</summary>
    public static User? Login(string username, string password)
    {
        using var conn = GetConnection();
        var rows = conn.ExecuteQuery("SELECT * FROM users WHERE username=@u AND is_active=1",
            new() { ["@u"] = username });
        if (rows.Count == 0) return null;
        var r = rows[0];
        var storedHash = r["password_hash"]?.ToString() ?? "";

        // 支持BCrypt和明文密码（兼容旧数据）
        bool passwordValid;
        if (storedHash.StartsWith("$2"))
            passwordValid = BCrypt.Net.BCrypt.Verify(password, storedHash);
        else
            passwordValid = storedHash == password;

        if (!passwordValid) return null;

        return new User
        {
            Id = Convert.ToInt32(r["id"]),
            Username = r["username"]?.ToString() ?? "",
            PasswordHash = storedHash,
            RealName = r["real_name"]?.ToString() ?? "",
            Role = r["role"]?.ToString() ?? "operator",
            Level = SafeGetInt(r, "level", 3),
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? DateTime.Now.ToString()),
            IsActive = Convert.ToBoolean(Convert.ToInt32(r["is_active"]))
        };
    }

    /// <summary>获取所有用户列表（按等级和ID排序）</summary>
    public static List<User> GetUsers()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM users ORDER BY level, id").Select(r => new User
        {
            Id = Convert.ToInt32(r["id"]),
            Username = r["username"]?.ToString() ?? "",
            PasswordHash = r["password_hash"]?.ToString() ?? "",
            RealName = r["real_name"]?.ToString() ?? "",
            Role = r["role"]?.ToString() ?? "operator",
            Level = SafeGetInt(r, "level", 3),
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? DateTime.Now.ToString()),
            IsActive = Convert.ToBoolean(Convert.ToInt32(r["is_active"]))
        }).ToList();
    }

    /// <summary>保存用户（新增或更新），自动加密明文密码</summary>
    public static void SaveUser(User u)
    {
        using var conn = GetConnection();
        // 如果密码不是BCrypt格式，进行加密
        var hash = u.PasswordHash;
        if (!string.IsNullOrEmpty(hash) && !hash.StartsWith("$2"))
            hash = BCrypt.Net.BCrypt.HashPassword(hash);

        if (u.Id > 0)
            conn.ExecuteNonQuery("UPDATE users SET username=@u,password_hash=@p,real_name=@r,role=@ro,level=@lv,is_active=@ia WHERE id=@id",
                new() { ["@u"] = u.Username, ["@p"] = hash, ["@r"] = u.RealName, ["@ro"] = u.Role, ["@lv"] = u.Level, ["@ia"] = u.IsActive ? 1 : 0, ["@id"] = u.Id });
        else
            conn.ExecuteNonQuery("INSERT INTO users(username,password_hash,real_name,role,level,is_active) VALUES(@u,@p,@r,@ro,@lv,@ia)",
                new() { ["@u"] = u.Username, ["@p"] = hash, ["@r"] = u.RealName, ["@ro"] = u.Role, ["@lv"] = u.Level, ["@ia"] = u.IsActive ? 1 : 0 });
    }

    // ==================== 系统配置 ====================
    /// <summary>获取系统配置项的值，不存在时返回默认值</summary>
    public static string GetConfig(string key, string defaultValue = "")
    {
        using var conn = GetConnection();
        var rows = conn.ExecuteQuery("SELECT config_value FROM system_config WHERE config_key=@k", new() { ["@k"] = key });
        return rows.Count > 0 ? (rows[0]["config_value"]?.ToString() ?? defaultValue) : defaultValue;
    }

    /// <summary>保存系统配置项（存在则更新，不存在则插入）</summary>
    public static void SetConfig(string key, string value)
    {
        using var conn = GetConnection();
        int c = Convert.ToInt32(conn.ExecuteScalar("SELECT COUNT(*) FROM system_config WHERE config_key=@k", new() { ["@k"] = key }) ?? 0);
        if (c > 0)
            conn.ExecuteNonQuery("UPDATE system_config SET config_value=@v WHERE config_key=@k", new() { ["@k"] = key, ["@v"] = value });
        else
            conn.ExecuteNonQuery("INSERT INTO system_config(config_key,config_value) VALUES(@k,@v)", new() { ["@k"] = key, ["@v"] = value });
    }

    // ==================== 分类 ====================
    /// <summary>获取商品分类列表（按父级和排序序号排序）</summary>
    public static List<Category> GetCategories()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM categories ORDER BY parent_id,sort_order").Select(r => new Category
        {
            Id = Convert.ToInt32(r["id"]), Name = r["name"]?.ToString() ?? "",
            ParentId = r["parent_id"] == DBNull.Value ? null : Convert.ToInt32(r["parent_id"]),
            SortOrder = Convert.ToInt32(r["sort_order"]), CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
    }

    /// <summary>保存商品分类（新增或更新）</summary>
    public static void SaveCategory(Category c)
    {
        using var conn = GetConnection();
        if (c.Id > 0)
            conn.ExecuteNonQuery("UPDATE categories SET name=@n,parent_id=@p,sort_order=@s WHERE id=@id",
                new() { ["@n"] = c.Name, ["@p"] = (object?)c.ParentId ?? DBNull.Value, ["@s"] = c.SortOrder, ["@id"] = c.Id });
        else
            conn.ExecuteNonQuery("INSERT INTO categories(name,parent_id,sort_order) VALUES(@n,@p,@s)",
                new() { ["@n"] = c.Name, ["@p"] = (object?)c.ParentId ?? DBNull.Value, ["@s"] = c.SortOrder });
    }

    /// <summary>根据ID删除商品分类</summary>
    public static void DeleteCategory(int id)
    {
        using var conn = GetConnection();
        conn.ExecuteNonQuery("DELETE FROM categories WHERE id=@id", new() { ["@id"] = id });
    }

    // ==================== 品牌 ====================
    /// <summary>获取品牌列表</summary>
    public static List<Brand> GetBrands()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM brands ORDER BY id").Select(r => new Brand
        {
            Id = Convert.ToInt32(r["id"]), Name = r["name"]?.ToString() ?? "",
            Remark = r["remark"]?.ToString()
        }).ToList();
    }

    /// <summary>保存品牌（新增或更新）</summary>
    public static void SaveBrand(Brand b)
    {
        using var conn = GetConnection();
        if (b.Id > 0)
            conn.ExecuteNonQuery("UPDATE brands SET name=@n,remark=@r WHERE id=@id",
                new() { ["@n"] = b.Name, ["@r"] = (object?)b.Remark ?? DBNull.Value, ["@id"] = b.Id });
        else
            conn.ExecuteNonQuery("INSERT INTO brands(name,remark) VALUES(@n,@r)",
                new() { ["@n"] = b.Name, ["@r"] = (object?)b.Remark ?? DBNull.Value });
    }

    /// <summary>根据ID删除品牌</summary>
    public static void DeleteBrand(int id) { using var conn = GetConnection(); conn.ExecuteNonQuery("DELETE FROM brands WHERE id=@id", new() { ["@id"] = id }); }

    // ==================== 价格等级 ====================
    /// <summary>获取价格等级列表（按等级序号排序）</summary>
    public static List<PriceLevel> GetPriceLevels()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM price_levels ORDER BY level_index").Select(r => new PriceLevel
        {
            Id = Convert.ToInt32(r["id"]), Name = r["name"]?.ToString() ?? "",
            LevelIndex = Convert.ToInt32(r["level_index"]),
            IsActive = Convert.ToBoolean(Convert.ToInt32(r["is_active"]))
        }).ToList();
    }

    /// <summary>保存价格等级（新增或更新）</summary>
    public static void SavePriceLevel(PriceLevel p)
    {
        using var conn = GetConnection();
        if (p.Id > 0)
            conn.ExecuteNonQuery("UPDATE price_levels SET name=@n,level_index=@li,is_active=@ia WHERE id=@id",
                new() { ["@n"] = p.Name, ["@li"] = p.LevelIndex, ["@ia"] = p.IsActive ? 1 : 0, ["@id"] = p.Id });
        else
            conn.ExecuteNonQuery("INSERT INTO price_levels(name,level_index,is_active) VALUES(@n,@li,@ia)",
                new() { ["@n"] = p.Name, ["@li"] = p.LevelIndex, ["@ia"] = p.IsActive ? 1 : 0 });
    }

    // ==================== 仓库 ====================
    /// <summary>获取仓库列表</summary>
    public static List<Warehouse> GetWarehouses()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM warehouses ORDER BY id").Select(r => new Warehouse
        {
            Id = Convert.ToInt32(r["id"]), Name = r["name"]?.ToString() ?? "",
            Address = r["address"]?.ToString() ?? "", CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
    }

    /// <summary>保存仓库（新增或更新）</summary>
    public static void SaveWarehouse(Warehouse w)
    {
        using var conn = GetConnection();
        if (w.Id > 0)
            conn.ExecuteNonQuery("UPDATE warehouses SET name=@n,address=@a WHERE id=@id",
                new() { ["@n"] = w.Name, ["@a"] = w.Address, ["@id"] = w.Id });
        else
            conn.ExecuteNonQuery("INSERT INTO warehouses(name,address) VALUES(@n,@a)", new() { ["@n"] = w.Name, ["@a"] = w.Address });
    }

    // ==================== 供应商 ====================
    /// <summary>获取供应商列表</summary>
    public static List<Supplier> GetSuppliers()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM suppliers ORDER BY id").Select(r => new Supplier
        {
            Id = Convert.ToInt32(r["id"]), Code = r["code"]?.ToString() ?? "", Name = r["name"]?.ToString() ?? "",
            Contact = r["contact"]?.ToString(), Phone = r["phone"]?.ToString(), Address = r["address"]?.ToString(),
            Remark = r["remark"]?.ToString(), Email = r["email"]?.ToString(), BankAccount = r["bank_account"]?.ToString(),
            BankName = r["bank_name"]?.ToString(), WeChat = r["wechat"]?.ToString(), TaxNo = r["tax_no"]?.ToString(),
            DeliveryAddress = r["delivery_address"]?.ToString(),
            Birthday = DateTime.TryParse(r["birthday"]?.ToString(), out var bd) ? bd : null,
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
    }

    /// <summary>保存供应商（新增或更新）</summary>
    public static void SaveSupplier(Supplier s)
    {
        using var conn = GetConnection();
        var pars = new Dictionary<string, object>
        {
            ["@c"] = s.Code, ["@n"] = s.Name, ["@ct"] = (object?)s.Contact ?? DBNull.Value,
            ["@p"] = (object?)s.Phone ?? DBNull.Value, ["@a"] = (object?)s.Address ?? DBNull.Value,
            ["@r"] = (object?)s.Remark ?? DBNull.Value, ["@em"] = (object?)s.Email ?? DBNull.Value,
            ["@ba"] = (object?)s.BankAccount ?? DBNull.Value, ["@bn"] = (object?)s.BankName ?? DBNull.Value,
            ["@wc"] = (object?)s.WeChat ?? DBNull.Value, ["@tn"] = (object?)s.TaxNo ?? DBNull.Value,
            ["@da"] = (object?)s.DeliveryAddress ?? DBNull.Value,
            ["@bd"] = s.Birthday.HasValue ? (object)s.Birthday.Value.ToString("yyyy-MM-dd") : DBNull.Value
        };
        if (s.Id > 0)
        {
            pars["@id"] = s.Id;
            conn.ExecuteNonQuery("UPDATE suppliers SET code=@c,name=@n,contact=@ct,phone=@p,address=@a,remark=@r,email=@em,bank_account=@ba,bank_name=@bn,wechat=@wc,tax_no=@tn,delivery_address=@da,birthday=@bd WHERE id=@id", pars);
        }
        else
            conn.ExecuteNonQuery("INSERT INTO suppliers(code,name,contact,phone,address,remark,email,bank_account,bank_name,wechat,tax_no,delivery_address,birthday) VALUES(@c,@n,@ct,@p,@a,@r,@em,@ba,@bn,@wc,@tn,@da,@bd)", pars);
    }

    // ==================== 客户 ====================
    /// <summary>根据ID删除供应商</summary>
    public static void DeleteSupplier(int id) { using var conn = GetConnection(); conn.ExecuteNonQuery("DELETE FROM suppliers WHERE id=@id", new() { ["@id"] = id }); }

    /// <summary>获取客户列表</summary>
    public static List<Customer> GetCustomers()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM customers ORDER BY id").Select(r => new Customer
        {
            Id = Convert.ToInt32(r["id"]), Code = r["code"]?.ToString() ?? "", Name = r["name"]?.ToString() ?? "",
            Contact = r["contact"]?.ToString(), Phone = r["phone"]?.ToString(), Address = r["address"]?.ToString(),
            Remark = r["remark"]?.ToString(), Email = r["email"]?.ToString(), BankAccount = r["bank_account"]?.ToString(),
            BankName = r["bank_name"]?.ToString(), WeChat = r["wechat"]?.ToString(), TaxNo = r["tax_no"]?.ToString(),
            DeliveryAddress = r["delivery_address"]?.ToString(),
            Birthday = DateTime.TryParse(r["birthday"]?.ToString(), out var bd2) ? bd2 : null,
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
    }

    /// <summary>保存客户（新增或更新）</summary>
    public static void SaveCustomer(Customer c)
    {
        using var conn = GetConnection();
        var pars = new Dictionary<string, object>
        {
            ["@co"] = c.Code, ["@n"] = c.Name, ["@ct"] = (object?)c.Contact ?? DBNull.Value,
            ["@p"] = (object?)c.Phone ?? DBNull.Value, ["@a"] = (object?)c.Address ?? DBNull.Value,
            ["@r"] = (object?)c.Remark ?? DBNull.Value, ["@em"] = (object?)c.Email ?? DBNull.Value,
            ["@ba"] = (object?)c.BankAccount ?? DBNull.Value, ["@bn"] = (object?)c.BankName ?? DBNull.Value,
            ["@wc"] = (object?)c.WeChat ?? DBNull.Value, ["@tn"] = (object?)c.TaxNo ?? DBNull.Value,
            ["@da"] = (object?)c.DeliveryAddress ?? DBNull.Value,
            ["@bd"] = c.Birthday.HasValue ? (object)c.Birthday.Value.ToString("yyyy-MM-dd") : DBNull.Value
        };
        if (c.Id > 0)
        {
            pars["@id"] = c.Id;
            conn.ExecuteNonQuery("UPDATE customers SET code=@co,name=@n,contact=@ct,phone=@p,address=@a,remark=@r,email=@em,bank_account=@ba,bank_name=@bn,wechat=@wc,tax_no=@tn,delivery_address=@da,birthday=@bd WHERE id=@id", pars);
        }
        else
            conn.ExecuteNonQuery("INSERT INTO customers(code,name,contact,phone,address,remark,email,bank_account,bank_name,wechat,tax_no,delivery_address,birthday) VALUES(@co,@n,@ct,@p,@a,@r,@em,@ba,@bn,@wc,@tn,@da,@bd)", pars);
    }

    /// <summary>根据ID删除客户</summary>
    public static void DeleteCustomer(int id) { using var conn = GetConnection(); conn.ExecuteNonQuery("DELETE FROM customers WHERE id=@id", new() { ["@id"] = id }); }

    /// <summary>根据ID删除报价单及其明细</summary>
    public static void DeleteQuotation(int id) { using var conn = GetConnection(); conn.ExecuteNonQuery("DELETE FROM quotation_items WHERE quotation_id=@id", new() { ["@id"] = id }); conn.ExecuteNonQuery("DELETE FROM quotations WHERE id=@id", new() { ["@id"] = id }); }

    // ==================== 商品 ====================
    /// <summary>获取所有商品列表</summary>
    public static List<Product> GetProducts()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery(@"
            SELECT p.*,c.name as category_name,b.name as brand_name
            FROM products p LEFT JOIN categories c ON p.category_id=c.id LEFT JOIN brands b ON p.brand_id=b.id
            ORDER BY p.id").Select(r => MapProduct(r)).ToList();
    }

    private static Product MapProduct(Dictionary<string, object> r)
    {
        return new Product
        {
            Id = Convert.ToInt32(r["id"]), Code = r["code"]?.ToString() ?? "", Name = r["name"]?.ToString() ?? "",
            CategoryId = Convert.ToInt32(r["category_id"]), CategoryName = r["category_name"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "个", Spec = r["spec"]?.ToString(), Barcode = r["barcode"]?.ToString(),
            CostPrice = Convert.ToDecimal(r["cost_price"]), SalePrice = Convert.ToDecimal(r["sale_price"]),
            MinStock = Convert.ToInt32(r["min_stock"]), MaxStock = Convert.ToInt32(r["max_stock"]),
            Remark = r["remark"]?.ToString(), CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? ""),
            IsActive = Convert.ToBoolean(Convert.ToInt32(r["is_active"])),
            IsMall = Convert.ToBoolean(Convert.ToInt32(r["is_mall"])),
            ImageUrl = r["image_url"]?.ToString(), MallDesc = r["mall_desc"]?.ToString(),
            BrandId = SafeGetInt(r, "brand_id"), BrandName = r["brand_name"]?.ToString() ?? "",
            Origin = r["origin"]?.ToString(), Weight = SafeGetDecimal(r, "weight"),
            Price1 = SafeGetDecimal(r, "price1"), Price2 = SafeGetDecimal(r, "price2"),
            Price3 = SafeGetDecimal(r, "price3"), Price4 = SafeGetDecimal(r, "price4"),
            Price5 = SafeGetDecimal(r, "price5"), Price6 = SafeGetDecimal(r, "price6"),
            Price7 = SafeGetDecimal(r, "price7"), Price8 = SafeGetDecimal(r, "price8"),
            Price9 = SafeGetDecimal(r, "price9"), Price10 = SafeGetDecimal(r, "price10"),
            EnableBatch = Convert.ToBoolean(SafeGetInt(r, "enable_batch")),
            EnableShelfLife = Convert.ToBoolean(SafeGetInt(r, "enable_shelf_life")),
            ShelfLifeDays = SafeGetInt(r, "shelf_life_days"),
            IsBundle = Convert.ToBoolean(SafeGetInt(r, "is_bundle"))
        };
    }

    /// <summary>保存商品（新增或更新）</summary>
    public static void SaveProduct(Product p)
    {
        using var conn = GetConnection();
        if (p.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE products SET code=@c,name=@n,category_id=@ci,unit=@u,spec=@s,barcode=@b,
                cost_price=@cp,sale_price=@sp,min_stock=@mn,max_stock=@mx,remark=@r,is_active=@ia,is_mall=@im,
                image_url=@iu,mall_desc=@md,brand_id=@bi,origin=@o,weight=@w,
                price1=@p1,price2=@p2,price3=@p3,price4=@p4,price5=@p5,
                price6=@p6,price7=@p7,price8=@p8,price9=@p9,price10=@p10,
                enable_batch=@eb,enable_shelf_life=@esl,shelf_life_days=@sld,is_bundle=@ib
                WHERE id=@id", ProductParams(p, true));
        else
            conn.ExecuteNonQuery(@"INSERT INTO products(code,name,category_id,unit,spec,barcode,
                cost_price,sale_price,min_stock,max_stock,remark,is_active,is_mall,
                image_url,mall_desc,brand_id,origin,weight,
                price1,price2,price3,price4,price5,price6,price7,price8,price9,price10,
                enable_batch,enable_shelf_life,shelf_life_days,is_bundle)
                VALUES(@c,@n,@ci,@u,@s,@b,@cp,@sp,@mn,@mx,@r,@ia,@im,@iu,@md,@bi,@o,@w,
                @p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@eb,@esl,@sld,@ib)", ProductParams(p, false));
    }

    private static Dictionary<string, object> ProductParams(Product p, bool includeId)
    {
        var d = new Dictionary<string, object>
        {
            ["@c"] = p.Code, ["@n"] = p.Name, ["@ci"] = p.CategoryId, ["@u"] = p.Unit, ["@s"] = (object?)p.Spec ?? DBNull.Value,
            ["@b"] = (object?)p.Barcode ?? DBNull.Value, ["@cp"] = p.CostPrice, ["@sp"] = p.SalePrice,
            ["@mn"] = p.MinStock, ["@mx"] = p.MaxStock, ["@r"] = (object?)p.Remark ?? DBNull.Value,
            ["@ia"] = p.IsActive ? 1 : 0, ["@im"] = p.IsMall ? 1 : 0,
            ["@iu"] = (object?)p.ImageUrl ?? DBNull.Value, ["@md"] = (object?)p.MallDesc ?? DBNull.Value,
            ["@bi"] = p.BrandId, ["@o"] = (object?)p.Origin ?? DBNull.Value, ["@w"] = p.Weight,
            ["@p1"] = p.Price1, ["@p2"] = p.Price2, ["@p3"] = p.Price3, ["@p4"] = p.Price4, ["@p5"] = p.Price5,
            ["@p6"] = p.Price6, ["@p7"] = p.Price7, ["@p8"] = p.Price8, ["@p9"] = p.Price9, ["@p10"] = p.Price10,
            ["@eb"] = p.EnableBatch ? 1 : 0, ["@esl"] = p.EnableShelfLife ? 1 : 0, ["@sld"] = p.ShelfLifeDays, ["@ib"] = p.IsBundle ? 1 : 0
        };
        if (includeId) d["@id"] = p.Id;
        return d;
    }

    // ==================== 商品多单位 ====================
    /// <summary>获取指定商品的多单位信息</summary>
    public static List<ProductUnit> GetProductUnits(int productId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM product_units WHERE product_id=@pid ORDER BY sort_order", new() { ["@pid"] = productId })
            .Select(r => new ProductUnit
            {
                Id = Convert.ToInt32(r["id"]), ProductId = Convert.ToInt32(r["product_id"]),
                UnitName = r["unit_name"]?.ToString() ?? "", Ratio = Convert.ToDecimal(r["ratio"]),
                Price = Convert.ToDecimal(r["price"]), IsBase = Convert.ToBoolean(Convert.ToInt32(r["is_base"])),
                SortOrder = Convert.ToInt32(r["sort_order"])
            }).ToList();
    }

    /// <summary>保存商品单位（新增或更新）</summary>
    public static void SaveProductUnit(ProductUnit u)
    {
        using var conn = GetConnection();
        if (u.Id > 0)
            conn.ExecuteNonQuery("UPDATE product_units SET unit_name=@un,ratio=@r,price=@p,is_base=@ib,sort_order=@so WHERE id=@id",
                new() { ["@un"] = u.UnitName, ["@r"] = u.Ratio, ["@p"] = u.Price, ["@ib"] = u.IsBase ? 1 : 0, ["@so"] = u.SortOrder, ["@id"] = u.Id });
        else
            conn.ExecuteNonQuery("INSERT INTO product_units(product_id,unit_name,ratio,price,is_base,sort_order) VALUES(@pid,@un,@r,@p,@ib,@so)",
                new() { ["@pid"] = u.ProductId, ["@un"] = u.UnitName, ["@r"] = u.Ratio, ["@p"] = u.Price, ["@ib"] = u.IsBase ? 1 : 0, ["@so"] = u.SortOrder });
    }

    /// <summary>根据ID删除商品单位</summary>
    public static void DeleteProductUnit(int id) { using var conn = GetConnection(); conn.ExecuteNonQuery("DELETE FROM product_units WHERE id=@id", new() { ["@id"] = id }); }

    // ==================== 套装BOM ====================
    /// <summary>获取指定组合商品的子项列表</summary>
    public static List<BundleItem> GetBundleItems(int bundleProductId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery(@"SELECT bi.*,p.name as component_name,p.code as component_code,p.unit as component_unit
            FROM bundle_items bi JOIN products p ON bi.component_product_id=p.id WHERE bi.bundle_product_id=@bid", new() { ["@bid"] = bundleProductId })
            .Select(r => new BundleItem
            {
                Id = Convert.ToInt32(r["id"]), BundleProductId = Convert.ToInt32(r["bundle_product_id"]),
                ComponentProductId = Convert.ToInt32(r["component_product_id"]),
                ComponentName = r["component_name"]?.ToString() ?? "",
                ComponentCode = r["component_code"]?.ToString() ?? "",
                Unit = r["component_unit"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"])
            }).ToList();
    }

    public static void SaveBundleItem(BundleItem bi)
    {
        using var conn = GetConnection();
        if (bi.Id > 0)
            conn.ExecuteNonQuery("UPDATE bundle_items SET bundle_product_id=@bp,component_product_id=@cp,quantity=@q WHERE id=@id",
                new() { ["@bp"] = bi.BundleProductId, ["@cp"] = bi.ComponentProductId, ["@q"] = bi.Quantity, ["@id"] = bi.Id });
        else
            conn.ExecuteNonQuery("INSERT INTO bundle_items(bundle_product_id,component_product_id,quantity) VALUES(@bp,@cp,@q)",
                new() { ["@bp"] = bi.BundleProductId, ["@cp"] = bi.ComponentProductId, ["@q"] = bi.Quantity });
    }

    /// <summary>根据ID删除组合商品子项</summary>
    public static void DeleteBundleItem(int id) { using var conn = GetConnection(); conn.ExecuteNonQuery("DELETE FROM bundle_items WHERE id=@id", new() { ["@id"] = id }); }

    // ==================== 采购单 ====================
    /// <summary>获取所有采购订单列表</summary>
    public static List<PurchaseOrder> GetPurchaseOrders()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM purchase_orders ORDER BY id DESC").Select(MapPurchaseOrder).ToList();
        foreach (var o in orders) o.Details = GetPurchaseDetails(o.Id);
        return orders;
    }

    private static PurchaseOrder MapPurchaseOrder(Dictionary<string, object> r) => new()
    {
        Id = Convert.ToInt32(r["id"]), OrderNo = r["order_no"]?.ToString() ?? "",
        SupplierId = Convert.ToInt32(r["supplier_id"]), SupplierName = r["supplier_name"]?.ToString() ?? "",
        WarehouseId = Convert.ToInt32(r["warehouse_id"]), WarehouseName = r["warehouse_name"]?.ToString() ?? "",
        OrderDate = DateTime.Parse(r["order_date"]?.ToString() ?? ""), DueDate = SafeGetDateTime(r, "due_date"),
        TotalAmount = Convert.ToDecimal(r["total_amount"]),
        DiscountRate = SafeGetDecimal(r, "discount_rate", 100), Status = r["status"]?.ToString() ?? "draft",
        Remark = r["remark"]?.ToString(), CreatedBy = SafeGetInt(r, "created_by"),
        CreatedByName = r["created_by_name"]?.ToString() ?? "", CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
    };

    private static List<PurchaseDetail> GetPurchaseDetails(int orderId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM purchase_details WHERE order_id=@oid", new() { ["@oid"] = orderId }).Select(r => new PurchaseDetail
        {
            Id = Convert.ToInt32(r["id"]), OrderId = Convert.ToInt32(r["order_id"]),
            ProductId = Convert.ToInt32(r["product_id"]), ProductName = r["product_name"]?.ToString() ?? "",
            ProductCode = r["product_code"]?.ToString() ?? "", Unit = r["unit"]?.ToString() ?? "",
            Quantity = Convert.ToInt32(r["quantity"]), Price = Convert.ToDecimal(r["price"]),
            Amount = Convert.ToDecimal(r["amount"]), DiscountRate = SafeGetDecimal(r, "discount_rate", 100),
            BatchNo = r["batch_no"]?.ToString(), ProductionDate = SafeGetDateTime(r, "production_date"),
            ExpiryDate = SafeGetDateTime(r, "expiry_date")
        }).ToList();
    }

    public static int SavePurchaseOrder(PurchaseOrder o)
    {
        using var conn = GetConnection();
        if (o.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE purchase_orders SET order_no=@on,supplier_id=@si,supplier_name=@sn,warehouse_id=@wi,warehouse_name=@wn,
                order_date=@od,due_date=@dd,total_amount=@ta,discount_rate=@dr,status=@s,remark=@r WHERE id=@id",
                PurOrderParams(o, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO purchase_orders(order_no,supplier_id,supplier_name,warehouse_id,warehouse_name,
                order_date,due_date,total_amount,discount_rate,status,remark,created_by,created_by_name)
                VALUES(@on,@si,@sn,@wi,@wn,@od,@dd,@ta,@dr,@s,@r,@cb,@cbn)", PurOrderParams(o, false));
            o.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        // 保存明细
        conn.ExecuteNonQuery("DELETE FROM purchase_details WHERE order_id=@oid", new() { ["@oid"] = o.Id });
        foreach (var d in o.Details) { d.OrderId = o.Id; conn.ExecuteNonQuery(
            "INSERT INTO purchase_details(order_id,product_id,product_name,product_code,unit,quantity,price,amount,discount_rate,batch_no,production_date,expiry_date) VALUES(@oi,@pi,@pn,@pc,@u,@q,@p,@a,@dr,@bn,@pd,@ed)",
            new() { ["@oi"] = d.OrderId, ["@pi"] = d.ProductId, ["@pn"] = d.ProductName, ["@pc"] = d.ProductCode, ["@u"] = d.Unit,
                ["@q"] = d.Quantity, ["@p"] = d.Price, ["@a"] = d.Amount, ["@dr"] = d.DiscountRate,
                ["@bn"] = (object?)d.BatchNo ?? DBNull.Value, ["@pd"] = (object?)d.ProductionDate ?? DBNull.Value,
                ["@ed"] = (object?)d.ExpiryDate ?? DBNull.Value }); }
        return o.Id;
    }

    private static Dictionary<string, object> PurOrderParams(PurchaseOrder o, bool includeId)
    {
        var d = new Dictionary<string, object>
        {
            ["@on"] = o.OrderNo, ["@si"] = o.SupplierId, ["@sn"] = o.SupplierName, ["@wi"] = o.WarehouseId,
            ["@wn"] = o.WarehouseName, ["@od"] = o.OrderDate.ToString("yyyy-MM-dd HH:mm:ss"),
            ["@dd"] = o.DueDate.HasValue ? (object)o.DueDate.Value.ToString("yyyy-MM-dd") : DBNull.Value,
            ["@ta"] = o.TotalAmount, ["@dr"] = o.DiscountRate, ["@s"] = o.Status, ["@r"] = (object?)o.Remark ?? DBNull.Value,
            ["@cb"] = o.CreatedBy, ["@cbn"] = o.CreatedByName
        };
        if (includeId) d["@id"] = o.Id;
        return d;
    }

    // ==================== 销售单 ====================
    /// <summary>获取所有销售订单列表</summary>
    public static List<SalesOrder> GetSalesOrders()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM sales_orders ORDER BY id DESC").Select(MapSalesOrder).ToList();
        foreach (var o in orders) o.Details = GetSalesDetails(o.Id);
        return orders;
    }

    private static SalesOrder MapSalesOrder(Dictionary<string, object> r) => new()
    {
        Id = Convert.ToInt32(r["id"]), OrderNo = r["order_no"]?.ToString() ?? "",
        CustomerId = Convert.ToInt32(r["customer_id"]), CustomerName = r["customer_name"]?.ToString() ?? "",
        WarehouseId = Convert.ToInt32(r["warehouse_id"]), WarehouseName = r["warehouse_name"]?.ToString() ?? "",
        OrderDate = DateTime.Parse(r["order_date"]?.ToString() ?? ""), DueDate = SafeGetDateTime(r, "due_date"),
        TotalAmount = Convert.ToDecimal(r["total_amount"]),
        DiscountRate = SafeGetDecimal(r, "discount_rate", 100), Status = r["status"]?.ToString() ?? "draft",
        Remark = r["remark"]?.ToString(), CreatedBy = SafeGetInt(r, "created_by"),
        CreatedByName = r["created_by_name"]?.ToString() ?? "", CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
    };

    private static List<SalesDetail> GetSalesDetails(int orderId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM sales_details WHERE order_id=@oid", new() { ["@oid"] = orderId }).Select(r => new SalesDetail
        {
            Id = Convert.ToInt32(r["id"]), OrderId = orderId, ProductId = Convert.ToInt32(r["product_id"]),
            ProductName = r["product_name"]?.ToString() ?? "", ProductCode = r["product_code"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"]),
            Price = Convert.ToDecimal(r["price"]), Amount = Convert.ToDecimal(r["amount"]),
            DiscountRate = SafeGetDecimal(r, "discount_rate", 100), BatchNo = r["batch_no"]?.ToString(),
            CostPrice = SafeGetDecimal(r, "cost_price")
        }).ToList();
    }

    public static int SaveSalesOrder(SalesOrder o)
    {
        using var conn = GetConnection();
        if (o.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE sales_orders SET order_no=@on,customer_id=@ci,customer_name=@cn,warehouse_id=@wi,warehouse_name=@wn,
                order_date=@od,due_date=@dd,total_amount=@ta,discount_rate=@dr,status=@s,remark=@r WHERE id=@id",
                SalesOrderParams(o, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO sales_orders(order_no,customer_id,customer_name,warehouse_id,warehouse_name,
                order_date,due_date,total_amount,discount_rate,status,remark,created_by,created_by_name)
                VALUES(@on,@ci,@cn,@wi,@wn,@od,@dd,@ta,@dr,@s,@r,@cb,@cbn)", SalesOrderParams(o, false));
            o.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        conn.ExecuteNonQuery("DELETE FROM sales_details WHERE order_id=@oid", new() { ["@oid"] = o.Id });
        foreach (var d in o.Details) { d.OrderId = o.Id; conn.ExecuteNonQuery(
            "INSERT INTO sales_details(order_id,product_id,product_name,product_code,unit,quantity,price,amount,discount_rate,batch_no,cost_price) VALUES(@oi,@pi,@pn,@pc,@u,@q,@p,@a,@dr,@bn,@cp)",
            new() { ["@oi"] = d.OrderId, ["@pi"] = d.ProductId, ["@pn"] = d.ProductName, ["@pc"] = d.ProductCode, ["@u"] = d.Unit,
                ["@q"] = d.Quantity, ["@p"] = d.Price, ["@a"] = d.Amount, ["@dr"] = d.DiscountRate,
                ["@bn"] = (object?)d.BatchNo ?? DBNull.Value, ["@cp"] = d.CostPrice }); }
        return o.Id;
    }

    private static Dictionary<string, object> SalesOrderParams(SalesOrder o, bool includeId)
    {
        var d = new Dictionary<string, object>
        {
            ["@on"] = o.OrderNo, ["@ci"] = o.CustomerId, ["@cn"] = o.CustomerName, ["@wi"] = o.WarehouseId,
            ["@wn"] = o.WarehouseName, ["@od"] = o.OrderDate.ToString("yyyy-MM-dd HH:mm:ss"),
            ["@dd"] = o.DueDate.HasValue ? (object)o.DueDate.Value.ToString("yyyy-MM-dd") : DBNull.Value,
            ["@ta"] = o.TotalAmount, ["@dr"] = o.DiscountRate, ["@s"] = o.Status, ["@r"] = (object?)o.Remark ?? DBNull.Value,
            ["@cb"] = o.CreatedBy, ["@cbn"] = o.CreatedByName
        };
        if (includeId) d["@id"] = o.Id;
        return d;
    }

    // ==================== 库存 ====================
    public static List<Inventory> GetInventory(int? warehouseId = null)
    {
        using var conn = GetConnection();
        string sql = "SELECT * FROM inventory WHERE quantity != 0";
        var param = new Dictionary<string, object>();
        if (warehouseId.HasValue) { sql += " AND warehouse_id=@w"; param["@w"] = warehouseId.Value; }
        sql += " ORDER BY product_name";
        return conn.ExecuteQuery(sql, param).Select(r => new Inventory
        {
            Id = Convert.ToInt32(r["id"]), ProductId = Convert.ToInt32(r["product_id"]),
            ProductName = r["product_name"]?.ToString() ?? "", ProductCode = r["product_code"]?.ToString() ?? "",
            WarehouseId = Convert.ToInt32(r["warehouse_id"]), WarehouseName = r["warehouse_name"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"]),
            AvgCost = Convert.ToDecimal(r["avg_cost"]), TotalValue = Convert.ToDecimal(r["total_value"]),
            UpdatedAt = DateTime.Parse(r["updated_at"]?.ToString() ?? ""),
            BatchNo = r["batch_no"]?.ToString(), ProductionDate = SafeGetDateTime(r, "production_date"),
            ExpiryDate = SafeGetDateTime(r, "expiry_date")
        }).ToList();
    }

    public static void UpdateInventory(int productId, int warehouseId, int quantity, decimal avgCost)
    {
        using var conn = GetConnection();
        var rows = conn.ExecuteQuery("SELECT * FROM inventory WHERE product_id=@p AND warehouse_id=@w",
            new() { ["@p"] = productId, ["@w"] = warehouseId });
        if (rows.Count > 0)
        {
            conn.ExecuteNonQuery(@"UPDATE inventory SET quantity=quantity+@q,avg_cost=@ac,
                total_value=(quantity+@q)*@ac,updated_at=datetime('now','localtime')
                WHERE product_id=@p AND warehouse_id=@w",
                new() { ["@q"] = quantity, ["@ac"] = avgCost, ["@p"] = productId, ["@w"] = warehouseId });
        }
        else
        {
            var product = GetProducts().FirstOrDefault(p => p.Id == productId);
            var wh = GetWarehouses().FirstOrDefault(w => w.Id == warehouseId);
            conn.ExecuteNonQuery(@"INSERT INTO inventory(product_id,product_name,product_code,warehouse_id,warehouse_name,unit,quantity,avg_cost,total_value)
                VALUES(@p,@pn,@pc,@w,@wn,@u,@q,@ac,@tv)",
                new() { ["@p"] = productId, ["@pn"] = product?.Name ?? "", ["@pc"] = product?.Code ?? "",
                    ["@w"] = warehouseId, ["@wn"] = wh?.Name ?? "", ["@u"] = product?.Unit ?? "",
                    ["@q"] = quantity, ["@ac"] = avgCost, ["@tv"] = quantity * avgCost });
        }
    }

    /// <summary>添加库存变动日志记录</summary>
    public static void AddInventoryLog(InventoryLog log)
    {
        using var conn = GetConnection();
        conn.ExecuteNonQuery(@"INSERT INTO inventory_logs(product_id,product_name,warehouse_id,warehouse_name,type,change_quantity,before_quantity,after_quantity,ref_order_no,created_by)
            VALUES(@pi,@pn,@wi,@wn,@t,@cq,@bq,@aq,@rn,@cb)",
            new() { ["@pi"] = log.ProductId, ["@pn"] = log.ProductName, ["@wi"] = log.WarehouseId,
                ["@wn"] = log.WarehouseName, ["@t"] = log.Type, ["@cq"] = log.ChangeQuantity,
                ["@bq"] = log.BeforeQuantity, ["@aq"] = log.AfterQuantity,
                ["@rn"] = (object?)log.RefOrderNo ?? DBNull.Value, ["@cb"] = log.CreatedBy });
    }

    // ==================== 商城订单 ====================
    /// <summary>获取所有商城订单列表</summary>
    public static List<MallOrder> GetMallOrders()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM mall_orders ORDER BY id DESC").Select(r => new MallOrder
        {
            Id = Convert.ToInt32(r["id"]), OrderNo = r["order_no"]?.ToString() ?? "",
            CustomerName = r["customer_name"]?.ToString() ?? "", CustomerPhone = r["customer_phone"]?.ToString() ?? "",
            CustomerAddress = r["customer_address"]?.ToString(), TotalAmount = Convert.ToDecimal(r["total_amount"]),
            Status = r["status"]?.ToString() ?? "pending", Remark = r["remark"]?.ToString(),
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
        foreach (var o in orders) o.Details = GetMallOrderDetails(o.Id);
        return orders;
    }

    private static List<MallOrderDetail> GetMallOrderDetails(int orderId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery(@"SELECT md.*,p.name as product_name FROM mall_order_details md
            JOIN products p ON md.product_id=p.id WHERE md.order_id=@oid", new() { ["@oid"] = orderId })
            .Select(r => new MallOrderDetail
            {
                Id = Convert.ToInt32(r["id"]), OrderId = orderId, ProductId = Convert.ToInt32(r["product_id"]),
                ProductName = r["product_name"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"]),
                Price = Convert.ToDecimal(r["price"]), Amount = Convert.ToDecimal(r["amount"])
            }).ToList();
    }

    public static void UpdateMallOrderStatus(int orderId, string status)
    {
        using var conn = GetConnection();
        conn.ExecuteNonQuery("UPDATE mall_orders SET status=@s WHERE id=@id", new() { ["@s"] = status, ["@id"] = orderId });
    }

    // ==================== 组装拆卸 ====================
    /// <summary>获取所有组装拆卸单列表</summary>
    public static List<AssemblyOrder> GetAssemblyOrders()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM assembly_orders ORDER BY id DESC").Select(r => new AssemblyOrder
        {
            Id = Convert.ToInt32(r["id"]), OrderNo = r["order_no"]?.ToString() ?? "",
            OrderType = r["order_type"]?.ToString() ?? "assembly",
            WarehouseId = SafeGetInt(r, "warehouse_id"), WarehouseName = r["warehouse_name"]?.ToString() ?? "",
            ProductId = SafeGetInt(r, "product_id"), ProductName = r["product_name"]?.ToString() ?? "",
            Quantity = SafeGetInt(r, "quantity"), OrderDate = DateTime.Parse(r["order_date"]?.ToString() ?? ""),
            Status = r["status"]?.ToString() ?? "draft", Remark = r["remark"]?.ToString(),
            CreatedBy = SafeGetInt(r, "created_by"), CreatedByName = r["created_by_name"]?.ToString() ?? "",
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
        foreach (var o in orders) o.Details = GetAssemblyDetails(o.Id);
        return orders;
    }

    private static List<AssemblyDetail> GetAssemblyDetails(int orderId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM assembly_details WHERE order_id=@oid", new() { ["@oid"] = orderId }).Select(r => new AssemblyDetail
        {
            Id = Convert.ToInt32(r["id"]), OrderId = orderId, ProductId = Convert.ToInt32(r["product_id"]),
            ProductName = r["product_name"]?.ToString() ?? "", ProductCode = r["product_code"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"]),
            CostPrice = Convert.ToDecimal(r["cost_price"])
        }).ToList();
    }

    public static int SaveAssemblyOrder(AssemblyOrder o)
    {
        using var conn = GetConnection();
        if (o.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE assembly_orders SET order_no=@on,order_type=@ot,warehouse_id=@wi,warehouse_name=@wn,
                product_id=@pi,product_name=@pn,quantity=@q,order_date=@od,status=@s,remark=@r WHERE id=@id",
                AssParams(o, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO assembly_orders(order_no,order_type,warehouse_id,warehouse_name,product_id,product_name,quantity,order_date,status,remark,created_by,created_by_name)
                VALUES(@on,@ot,@wi,@wn,@pi,@pn,@q,@od,@s,@r,@cb,@cbn)", AssParams(o, false));
            o.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        conn.ExecuteNonQuery("DELETE FROM assembly_details WHERE order_id=@oid", new() { ["@oid"] = o.Id });
        foreach (var d in o.Details)
            conn.ExecuteNonQuery("INSERT INTO assembly_details(order_id,product_id,product_name,product_code,unit,quantity,cost_price) VALUES(@oi,@pi,@pn,@pc,@u,@q,@cp)",
                new() { ["@oi"] = o.Id, ["@pi"] = d.ProductId, ["@pn"] = d.ProductName, ["@pc"] = d.ProductCode, ["@u"] = d.Unit, ["@q"] = d.Quantity, ["@cp"] = d.CostPrice });
        return o.Id;
    }

    private static Dictionary<string, object> AssParams(AssemblyOrder o, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@on"] = o.OrderNo, ["@ot"] = o.OrderType, ["@wi"] = o.WarehouseId, ["@wn"] = o.WarehouseName,
            ["@pi"] = o.ProductId, ["@pn"] = o.ProductName, ["@q"] = o.Quantity,
            ["@od"] = o.OrderDate.ToString("yyyy-MM-dd HH:mm:ss"), ["@s"] = o.Status,
            ["@r"] = (object?)o.Remark ?? DBNull.Value, ["@cb"] = o.CreatedBy, ["@cbn"] = o.CreatedByName
        };
        if (incId) d["@id"] = o.Id;
        return d;
    }

    // ==================== 调拨单 ====================
    /// <summary>获取所有调拨单列表</summary>
    public static List<TransferOrder> GetTransferOrders()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM transfer_orders ORDER BY id DESC").Select(r => new TransferOrder
        {
            Id = Convert.ToInt32(r["id"]), OrderNo = r["order_no"]?.ToString() ?? "",
            FromWarehouseId = SafeGetInt(r, "from_warehouse_id"), FromWarehouseName = r["from_warehouse_name"]?.ToString() ?? "",
            ToWarehouseId = SafeGetInt(r, "to_warehouse_id"), ToWarehouseName = r["to_warehouse_name"]?.ToString() ?? "",
            OrderDate = DateTime.Parse(r["order_date"]?.ToString() ?? ""), Status = r["status"]?.ToString() ?? "draft",
            Remark = r["remark"]?.ToString(), CreatedBy = SafeGetInt(r, "created_by"),
            CreatedByName = r["created_by_name"]?.ToString() ?? "", CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
        foreach (var o in orders) o.Details = GetTransferDetails(o.Id);
        return orders;
    }

    private static List<TransferDetail> GetTransferDetails(int orderId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM transfer_details WHERE order_id=@oid", new() { ["@oid"] = orderId }).Select(r => new TransferDetail
        {
            Id = Convert.ToInt32(r["id"]), OrderId = orderId, ProductId = Convert.ToInt32(r["product_id"]),
            ProductName = r["product_name"]?.ToString() ?? "", ProductCode = r["product_code"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"])
        }).ToList();
    }

    public static int SaveTransferOrder(TransferOrder o)
    {
        using var conn = GetConnection();
        if (o.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE transfer_orders SET order_no=@on,from_warehouse_id=@fw,from_warehouse_name=@fwn,
                to_warehouse_id=@tw,to_warehouse_name=@twn,order_date=@od,status=@s,remark=@r WHERE id=@id",
                TrfParams(o, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO transfer_orders(order_no,from_warehouse_id,from_warehouse_name,to_warehouse_id,to_warehouse_name,order_date,status,remark,created_by,created_by_name)
                VALUES(@on,@fw,@fwn,@tw,@twn,@od,@s,@r,@cb,@cbn)", TrfParams(o, false));
            o.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        conn.ExecuteNonQuery("DELETE FROM transfer_details WHERE order_id=@oid", new() { ["@oid"] = o.Id });
        foreach (var d in o.Details)
            conn.ExecuteNonQuery("INSERT INTO transfer_details(order_id,product_id,product_name,product_code,unit,quantity) VALUES(@oi,@pi,@pn,@pc,@u,@q)",
                new() { ["@oi"] = o.Id, ["@pi"] = d.ProductId, ["@pn"] = d.ProductName, ["@pc"] = d.ProductCode, ["@u"] = d.Unit, ["@q"] = d.Quantity });
        return o.Id;
    }

    private static Dictionary<string, object> TrfParams(TransferOrder o, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@on"] = o.OrderNo, ["@fw"] = o.FromWarehouseId, ["@fwn"] = o.FromWarehouseName,
            ["@tw"] = o.ToWarehouseId, ["@twn"] = o.ToWarehouseName,
            ["@od"] = o.OrderDate.ToString("yyyy-MM-dd HH:mm:ss"), ["@s"] = o.Status,
            ["@r"] = (object?)o.Remark ?? DBNull.Value, ["@cb"] = o.CreatedBy, ["@cbn"] = o.CreatedByName
        };
        if (incId) d["@id"] = o.Id;
        return d;
    }

    // ==================== 报价单 ====================
    /// <summary>获取所有报价单列表</summary>
    public static List<Quotation> GetQuotations()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM quotations ORDER BY id DESC").Select(r => new Quotation
        {
            Id = Convert.ToInt32(r["id"]), QuotationNo = r["quotation_no"]?.ToString() ?? "",
            CustomerId = SafeGetInt(r, "customer_id"), CustomerName = r["customer_name"]?.ToString() ?? "",
            QuotationDate = DateTime.Parse(r["quotation_date"]?.ToString() ?? ""),
            ValidUntil = SafeGetDateTime(r, "valid_until"), TotalAmount = Convert.ToDecimal(r["total_amount"]),
            Status = r["status"]?.ToString() ?? "draft", Remark = r["remark"]?.ToString(),
            CreatedBy = SafeGetInt(r, "created_by"), CreatedByName = r["created_by_name"]?.ToString() ?? "",
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
        foreach (var o in orders) o.Details = GetQuotationDetails(o.Id);
        return orders;
    }

    private static List<QuotationDetail> GetQuotationDetails(int quotationId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM quotation_details WHERE quotation_id=@qid", new() { ["@qid"] = quotationId }).Select(r => new QuotationDetail
        {
            Id = Convert.ToInt32(r["id"]), QuotationId = quotationId, ProductId = Convert.ToInt32(r["product_id"]),
            ProductName = r["product_name"]?.ToString() ?? "", ProductCode = r["product_code"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"]),
            Price = Convert.ToDecimal(r["price"]), Amount = Convert.ToDecimal(r["amount"])
        }).ToList();
    }

    public static int SaveQuotation(Quotation q)
    {
        using var conn = GetConnection();
        if (q.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE quotations SET quotation_no=@qn,customer_id=@ci,customer_name=@cn,quotation_date=@qd,
                valid_until=@vu,total_amount=@ta,status=@s,remark=@r WHERE id=@id", QuoParams(q, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO quotations(quotation_no,customer_id,customer_name,quotation_date,valid_until,total_amount,status,remark,created_by,created_by_name)
                VALUES(@qn,@ci,@cn,@qd,@vu,@ta,@s,@r,@cb,@cbn)", QuoParams(q, false));
            q.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        conn.ExecuteNonQuery("DELETE FROM quotation_details WHERE quotation_id=@qid", new() { ["@qid"] = q.Id });
        foreach (var d in q.Details)
            conn.ExecuteNonQuery("INSERT INTO quotation_details(quotation_id,product_id,product_name,product_code,unit,quantity,price,amount) VALUES(@qi,@pi,@pn,@pc,@u,@q,@p,@a)",
                new() { ["@qi"] = q.Id, ["@pi"] = d.ProductId, ["@pn"] = d.ProductName, ["@pc"] = d.ProductCode, ["@u"] = d.Unit, ["@q"] = d.Quantity, ["@p"] = d.Price, ["@a"] = d.Amount });
        return q.Id;
    }

    private static Dictionary<string, object> QuoParams(Quotation q, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@qn"] = q.QuotationNo, ["@ci"] = q.CustomerId, ["@cn"] = q.CustomerName,
            ["@qd"] = q.QuotationDate.ToString("yyyy-MM-dd HH:mm:ss"),
            ["@vu"] = (object?)q.ValidUntil ?? DBNull.Value, ["@ta"] = q.TotalAmount,
            ["@s"] = q.Status, ["@r"] = (object?)q.Remark ?? DBNull.Value,
            ["@cb"] = q.CreatedBy, ["@cbn"] = q.CreatedByName
        };
        if (incId) d["@id"] = q.Id;
        return d;
    }

    // ==================== 采购退货 ====================
    public static List<PurchaseReturnOrder> GetPurchaseReturnOrders()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM purchase_return_orders ORDER BY id DESC").Select(MapPReturn).ToList();
        foreach (var o in orders) o.Details = GetPurchaseReturnDetails(o.Id);
        return orders;
    }

    private static PurchaseReturnOrder MapPReturn(Dictionary<string, object> r) => new()
    {
        Id = Convert.ToInt32(r["id"]), OrderNo = r["order_no"]?.ToString() ?? "",
        PurchaseOrderId = SafeGetInt(r, "purchase_order_id"), PurchaseOrderNo = r["purchase_order_no"]?.ToString() ?? "",
        SupplierId = SafeGetInt(r, "supplier_id"), SupplierName = r["supplier_name"]?.ToString() ?? "",
        WarehouseId = SafeGetInt(r, "warehouse_id"), WarehouseName = r["warehouse_name"]?.ToString() ?? "",
        OrderDate = DateTime.Parse(r["order_date"]?.ToString() ?? ""), TotalAmount = Convert.ToDecimal(r["total_amount"]),
        Status = r["status"]?.ToString() ?? "draft", Remark = r["remark"]?.ToString(),
        CreatedBy = SafeGetInt(r, "created_by"), CreatedByName = r["created_by_name"]?.ToString() ?? "",
        CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
    };

    private static List<PurchaseReturnDetail> GetPurchaseReturnDetails(int orderId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM purchase_return_details WHERE order_id=@oid", new() { ["@oid"] = orderId }).Select(r => new PurchaseReturnDetail
        {
            Id = Convert.ToInt32(r["id"]), OrderId = orderId, ProductId = Convert.ToInt32(r["product_id"]),
            ProductName = r["product_name"]?.ToString() ?? "", ProductCode = r["product_code"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"]),
            Price = Convert.ToDecimal(r["price"]), Amount = Convert.ToDecimal(r["amount"])
        }).ToList();
    }

    public static int SavePurchaseReturnOrder(PurchaseReturnOrder o)
    {
        using var conn = GetConnection();
        if (o.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE purchase_return_orders SET order_no=@on,purchase_order_id=@poi,purchase_order_no=@pon,
                supplier_id=@si,supplier_name=@sn,warehouse_id=@wi,warehouse_name=@wn,order_date=@od,total_amount=@ta,status=@s,remark=@r WHERE id=@id",
                PRParams(o, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO purchase_return_orders(order_no,purchase_order_id,purchase_order_no,supplier_id,supplier_name,warehouse_id,warehouse_name,order_date,total_amount,status,remark,created_by,created_by_name)
                VALUES(@on,@poi,@pon,@si,@sn,@wi,@wn,@od,@ta,@s,@r,@cb,@cbn)", PRParams(o, false));
            o.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        conn.ExecuteNonQuery("DELETE FROM purchase_return_details WHERE order_id=@oid", new() { ["@oid"] = o.Id });
        foreach (var d in o.Details)
            conn.ExecuteNonQuery("INSERT INTO purchase_return_details(order_id,product_id,product_name,product_code,unit,quantity,price,amount) VALUES(@oi,@pi,@pn,@pc,@u,@q,@p,@a)",
                new() { ["@oi"] = o.Id, ["@pi"] = d.ProductId, ["@pn"] = d.ProductName, ["@pc"] = d.ProductCode, ["@u"] = d.Unit, ["@q"] = d.Quantity, ["@p"] = d.Price, ["@a"] = d.Amount });
        return o.Id;
    }

    private static Dictionary<string, object> PRParams(PurchaseReturnOrder o, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@on"] = o.OrderNo, ["@poi"] = o.PurchaseOrderId, ["@pon"] = o.PurchaseOrderNo,
            ["@si"] = o.SupplierId, ["@sn"] = o.SupplierName, ["@wi"] = o.WarehouseId, ["@wn"] = o.WarehouseName,
            ["@od"] = o.OrderDate.ToString("yyyy-MM-dd HH:mm:ss"), ["@ta"] = o.TotalAmount, ["@s"] = o.Status,
            ["@r"] = (object?)o.Remark ?? DBNull.Value, ["@cb"] = o.CreatedBy, ["@cbn"] = o.CreatedByName
        };
        if (incId) d["@id"] = o.Id;
        return d;
    }

    // ==================== 销售退货 ====================
    public static List<SalesReturnOrder> GetSalesReturnOrders()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM sales_return_orders ORDER BY id DESC").Select(MapSReturn).ToList();
        foreach (var o in orders) o.Details = GetSalesReturnDetails(o.Id);
        return orders;
    }

    private static SalesReturnOrder MapSReturn(Dictionary<string, object> r) => new()
    {
        Id = Convert.ToInt32(r["id"]), OrderNo = r["order_no"]?.ToString() ?? "",
        SalesOrderId = SafeGetInt(r, "sales_order_id"), SalesOrderNo = r["sales_order_no"]?.ToString() ?? "",
        CustomerId = SafeGetInt(r, "customer_id"), CustomerName = r["customer_name"]?.ToString() ?? "",
        WarehouseId = SafeGetInt(r, "warehouse_id"), WarehouseName = r["warehouse_name"]?.ToString() ?? "",
        OrderDate = DateTime.Parse(r["order_date"]?.ToString() ?? ""), TotalAmount = Convert.ToDecimal(r["total_amount"]),
        Status = r["status"]?.ToString() ?? "draft", Remark = r["remark"]?.ToString(),
        CreatedBy = SafeGetInt(r, "created_by"), CreatedByName = r["created_by_name"]?.ToString() ?? "",
        CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
    };

    private static List<SalesReturnDetail> GetSalesReturnDetails(int orderId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM sales_return_details WHERE order_id=@oid", new() { ["@oid"] = orderId }).Select(r => new SalesReturnDetail
        {
            Id = Convert.ToInt32(r["id"]), OrderId = orderId, ProductId = Convert.ToInt32(r["product_id"]),
            ProductName = r["product_name"]?.ToString() ?? "", ProductCode = r["product_code"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"]),
            Price = Convert.ToDecimal(r["price"]), Amount = Convert.ToDecimal(r["amount"])
        }).ToList();
    }

    public static int SaveSalesReturnOrder(SalesReturnOrder o)
    {
        using var conn = GetConnection();
        if (o.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE sales_return_orders SET order_no=@on,sales_order_id=@soi,sales_order_no=@son,
                customer_id=@ci,customer_name=@cn,warehouse_id=@wi,warehouse_name=@wn,order_date=@od,total_amount=@ta,status=@s,remark=@r WHERE id=@id",
                SRParams(o, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO sales_return_orders(order_no,sales_order_id,sales_order_no,customer_id,customer_name,warehouse_id,warehouse_name,order_date,total_amount,status,remark,created_by,created_by_name)
                VALUES(@on,@soi,@son,@ci,@cn,@wi,@wn,@od,@ta,@s,@r,@cb,@cbn)", SRParams(o, false));
            o.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        conn.ExecuteNonQuery("DELETE FROM sales_return_details WHERE order_id=@oid", new() { ["@oid"] = o.Id });
        foreach (var d in o.Details)
            conn.ExecuteNonQuery("INSERT INTO sales_return_details(order_id,product_id,product_name,product_code,unit,quantity,price,amount) VALUES(@oi,@pi,@pn,@pc,@u,@q,@p,@a)",
                new() { ["@oi"] = o.Id, ["@pi"] = d.ProductId, ["@pn"] = d.ProductName, ["@pc"] = d.ProductCode, ["@u"] = d.Unit, ["@q"] = d.Quantity, ["@p"] = d.Price, ["@a"] = d.Amount });
        return o.Id;
    }

    private static Dictionary<string, object> SRParams(SalesReturnOrder o, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@on"] = o.OrderNo, ["@soi"] = o.SalesOrderId, ["@son"] = o.SalesOrderNo,
            ["@ci"] = o.CustomerId, ["@cn"] = o.CustomerName, ["@wi"] = o.WarehouseId, ["@wn"] = o.WarehouseName,
            ["@od"] = o.OrderDate.ToString("yyyy-MM-dd HH:mm:ss"), ["@ta"] = o.TotalAmount, ["@s"] = o.Status,
            ["@r"] = (object?)o.Remark ?? DBNull.Value, ["@cb"] = o.CreatedBy, ["@cbn"] = o.CreatedByName
        };
        if (incId) d["@id"] = o.Id;
        return d;
    }

    // ==================== 盘点 ====================
    /// <summary>获取所有盘点单列表</summary>
    public static List<InventoryCheck> GetInventoryChecks()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM inventory_checks ORDER BY id DESC").Select(r => new InventoryCheck
        {
            Id = Convert.ToInt32(r["id"]), OrderNo = r["order_no"]?.ToString() ?? "",
            WarehouseId = SafeGetInt(r, "warehouse_id"), WarehouseName = r["warehouse_name"]?.ToString() ?? "",
            CheckDate = DateTime.Parse(r["check_date"]?.ToString() ?? ""), Status = r["status"]?.ToString() ?? "draft",
            Remark = r["remark"]?.ToString(), CreatedBy = SafeGetInt(r, "created_by"),
            CreatedByName = r["created_by_name"]?.ToString() ?? "", CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
        foreach (var o in orders) o.Details = GetInventoryCheckDetails(o.Id);
        return orders;
    }

    private static List<InventoryCheckDetail> GetInventoryCheckDetails(int checkId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM inventory_check_details WHERE check_id=@cid", new() { ["@cid"] = checkId }).Select(r => new InventoryCheckDetail
        {
            Id = Convert.ToInt32(r["id"]), CheckId = checkId, ProductId = Convert.ToInt32(r["product_id"]),
            ProductName = r["product_name"]?.ToString() ?? "", ProductCode = r["product_code"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "", SysQuantity = Convert.ToInt32(r["sys_quantity"]),
            ActualQuantity = Convert.ToInt32(r["actual_quantity"]), DiffQuantity = Convert.ToInt32(r["diff_quantity"]),
            CostPrice = Convert.ToDecimal(r["cost_price"]), DiffAmount = Convert.ToDecimal(r["diff_amount"])
        }).ToList();
    }

    public static int SaveInventoryCheck(InventoryCheck c)
    {
        using var conn = GetConnection();
        if (c.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE inventory_checks SET order_no=@on,warehouse_id=@wi,warehouse_name=@wn,
                check_date=@cd,status=@s,remark=@r WHERE id=@id", ChkParams(c, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO inventory_checks(order_no,warehouse_id,warehouse_name,check_date,status,remark,created_by,created_by_name)
                VALUES(@on,@wi,@wn,@cd,@s,@r,@cb,@cbn)", ChkParams(c, false));
            c.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        conn.ExecuteNonQuery("DELETE FROM inventory_check_details WHERE check_id=@cid", new() { ["@cid"] = c.Id });
        foreach (var d in c.Details)
            conn.ExecuteNonQuery(@"INSERT INTO inventory_check_details(check_id,product_id,product_name,product_code,unit,sys_quantity,actual_quantity,diff_quantity,cost_price,diff_amount)
                VALUES(@ci,@pi,@pn,@pc,@u,@sq,@aq,@dq,@cp,@da)",
                new() { ["@ci"] = c.Id, ["@pi"] = d.ProductId, ["@pn"] = d.ProductName, ["@pc"] = d.ProductCode, ["@u"] = d.Unit,
                    ["@sq"] = d.SysQuantity, ["@aq"] = d.ActualQuantity, ["@dq"] = d.DiffQuantity, ["@cp"] = d.CostPrice, ["@da"] = d.DiffAmount });
        return c.Id;
    }

    private static Dictionary<string, object> ChkParams(InventoryCheck c, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@on"] = c.OrderNo, ["@wi"] = c.WarehouseId, ["@wn"] = c.WarehouseName,
            ["@cd"] = c.CheckDate.ToString("yyyy-MM-dd HH:mm:ss"), ["@s"] = c.Status,
            ["@r"] = (object?)c.Remark ?? DBNull.Value, ["@cb"] = c.CreatedBy, ["@cbn"] = c.CreatedByName
        };
        if (incId) d["@id"] = c.Id;
        return d;
    }

    // ==================== 收款单 ====================
    /// <summary>获取所有收款单列表</summary>
    public static List<Receipt> GetReceipts()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM receipts ORDER BY id DESC").Select(r => new Receipt
        {
            Id = Convert.ToInt32(r["id"]), ReceiptNo = r["receipt_no"]?.ToString() ?? "",
            CustomerId = SafeGetInt(r, "customer_id"), CustomerName = r["customer_name"]?.ToString() ?? "",
            SalesOrderId = r["sales_order_id"] == DBNull.Value ? null : Convert.ToInt32(r["sales_order_id"]),
            SalesOrderNo = r["sales_order_no"]?.ToString(), Amount = Convert.ToDecimal(r["amount"]),
            PayMethod = r["pay_method"]?.ToString() ?? "银行转账",
            ReceiptDate = DateTime.Parse(r["receipt_date"]?.ToString() ?? ""),
            Status = r["status"]?.ToString() ?? "draft", Remark = r["remark"]?.ToString(),
            CreatedBy = SafeGetInt(r, "created_by"), CreatedByName = r["created_by_name"]?.ToString() ?? "",
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? ""),
            AttachmentPath = r.ContainsKey("attachment_path") ? r["attachment_path"]?.ToString() : null
        }).ToList();
    }

    public static int SaveReceipt(Receipt r)
    {
        using var conn = GetConnection();
        if (r.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE receipts SET receipt_no=@rn,customer_id=@ci,customer_name=@cn,
                sales_order_id=@soi,sales_order_no=@son,amount=@a,pay_method=@pm,receipt_date=@rd,status=@s,remark=@rm,attachment_path=@ap WHERE id=@id",
                RecParams(r, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO receipts(receipt_no,customer_id,customer_name,sales_order_id,sales_order_no,amount,pay_method,receipt_date,status,remark,attachment_path,created_by,created_by_name)
                VALUES(@rn,@ci,@cn,@soi,@son,@a,@pm,@rd,@s,@rm,@ap,@cb,@cbn)", RecParams(r, false));
            r.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        return r.Id;
    }

    private static Dictionary<string, object> RecParams(Receipt r, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@rn"] = r.ReceiptNo, ["@ci"] = r.CustomerId, ["@cn"] = r.CustomerName,
            ["@soi"] = (object?)r.SalesOrderId ?? DBNull.Value, ["@son"] = (object?)r.SalesOrderNo ?? DBNull.Value,
            ["@a"] = r.Amount, ["@pm"] = r.PayMethod, ["@rd"] = r.ReceiptDate.ToString("yyyy-MM-dd HH:mm:ss"),
            ["@s"] = r.Status, ["@rm"] = (object?)r.Remark ?? DBNull.Value,
            ["@ap"] = (object?)r.AttachmentPath ?? DBNull.Value, ["@cb"] = r.CreatedBy, ["@cbn"] = r.CreatedByName
        };
        if (incId) d["@id"] = r.Id;
        return d;
    }

    // ==================== 付款单 ====================
    /// <summary>获取所有付款单列表</summary>
    public static List<Payment> GetPayments()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM payments ORDER BY id DESC").Select(r => new Payment
        {
            Id = Convert.ToInt32(r["id"]), PaymentNo = r["payment_no"]?.ToString() ?? "",
            SupplierId = SafeGetInt(r, "supplier_id"), SupplierName = r["supplier_name"]?.ToString() ?? "",
            PurchaseOrderId = r["purchase_order_id"] == DBNull.Value ? null : Convert.ToInt32(r["purchase_order_id"]),
            PurchaseOrderNo = r["purchase_order_no"]?.ToString(), Amount = Convert.ToDecimal(r["amount"]),
            PayMethod = r["pay_method"]?.ToString() ?? "银行转账",
            PaymentDate = DateTime.Parse(r["payment_date"]?.ToString() ?? ""),
            Status = r["status"]?.ToString() ?? "draft", Remark = r["remark"]?.ToString(),
            CreatedBy = SafeGetInt(r, "created_by"), CreatedByName = r["created_by_name"]?.ToString() ?? "",
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? ""),
            AttachmentPath = r.ContainsKey("attachment_path") ? r["attachment_path"]?.ToString() : null
        }).ToList();
    }

    public static int SavePayment(Payment p)
    {
        using var conn = GetConnection();
        if (p.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE payments SET payment_no=@pn,supplier_id=@si,supplier_name=@sn,
                purchase_order_id=@poi,purchase_order_no=@pon,amount=@a,pay_method=@pm,payment_date=@pd,status=@s,remark=@rm,attachment_path=@ap WHERE id=@id",
                PayParams(p, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO payments(payment_no,supplier_id,supplier_name,purchase_order_id,purchase_order_no,amount,pay_method,payment_date,status,remark,attachment_path,created_by,created_by_name)
                VALUES(@pn,@si,@sn,@poi,@pon,@a,@pm,@pd,@s,@rm,@ap,@cb,@cbn)", PayParams(p, false));
            p.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        return p.Id;
    }

    private static Dictionary<string, object> PayParams(Payment p, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@pn"] = p.PaymentNo, ["@si"] = p.SupplierId, ["@sn"] = p.SupplierName,
            ["@poi"] = (object?)p.PurchaseOrderId ?? DBNull.Value, ["@pon"] = (object?)p.PurchaseOrderNo ?? DBNull.Value,
            ["@a"] = p.Amount, ["@pm"] = p.PayMethod, ["@pd"] = p.PaymentDate.ToString("yyyy-MM-dd HH:mm:ss"),
            ["@s"] = p.Status, ["@rm"] = (object?)p.Remark ?? DBNull.Value,
            ["@ap"] = (object?)p.AttachmentPath ?? DBNull.Value, ["@cb"] = p.CreatedBy, ["@cbn"] = p.CreatedByName
        };
        if (incId) d["@id"] = p.Id;
        return d;
    }

    // ==================== 资金流水 ====================
    public static List<FinancialRecord> GetFinancialRecords(DateTime? start = null, DateTime? end = null)
    {
        using var conn = GetConnection();
        string sql = @"SELECT '收款' as record_type,receipt_no as record_no,customer_name as partner_name,
            sales_order_no as ref_order_no,amount,pay_method,receipt_date as record_date,status
            FROM receipts UNION ALL
            SELECT '付款' as record_type,payment_no as record_no,supplier_name as partner_name,
            purchase_order_no as ref_order_no,-amount as amount,pay_method,payment_date as record_date,status
            FROM payments WHERE 1=1";
        var param = new Dictionary<string, object>();
        if (start.HasValue) { sql += " AND record_date >= @s"; param["@s"] = start.Value.ToString("yyyy-MM-dd"); }
        if (end.HasValue) { sql += " AND record_date <= @e"; param["@e"] = end.Value.ToString("yyyy-MM-dd") + " 23:59:59"; }
        sql += " ORDER BY record_date DESC";
        return conn.ExecuteQuery(sql, param).Select(r => new FinancialRecord
        {
            RecordType = r["record_type"]?.ToString() ?? "", RecordNo = r["record_no"]?.ToString() ?? "",
            PartnerName = r["partner_name"]?.ToString() ?? "", RefOrderNo = r["ref_order_no"]?.ToString(),
            Amount = Convert.ToDecimal(r["amount"]), PayMethod = r["pay_method"]?.ToString() ?? "",
            RecordDate = DateTime.Parse(r["record_date"]?.ToString() ?? ""),
            Status = r["status"]?.ToString() ?? ""
        }).ToList();
    }

    // ==================== 应收应付汇总 ====================
    public static List<ArApSummary> GetArApSummary()
    {
        using var conn = GetConnection();
        // 应收：按客户汇总销售-收款
        var salesSum = conn.ExecuteQuery(@"SELECT c.name as partner_name,'客户' as partner_type,
            COALESCE(SUM(so.total_amount*(so.discount_rate/100)),0) as total_order_amount
            FROM customers c LEFT JOIN sales_orders so ON c.id=so.customer_id AND so.status='confirmed' GROUP BY c.id");
        var receiptsSum = conn.ExecuteQuery(@"SELECT customer_name,COALESCE(SUM(amount),0) as total_paid FROM receipts WHERE status='confirmed' GROUP BY customer_name");
        // 应付：按供应商汇总采购-付款
        var purchaseSum = conn.ExecuteQuery(@"SELECT s.name as partner_name,'供应商' as partner_type,
            COALESCE(SUM(po.total_amount*(po.discount_rate/100)),0) as total_order_amount
            FROM suppliers s LEFT JOIN purchase_orders po ON s.id=po.supplier_id AND po.status='confirmed' GROUP BY s.id");
        var paymentsSum = conn.ExecuteQuery(@"SELECT supplier_name,COALESCE(SUM(amount),0) as total_paid FROM payments WHERE status='confirmed' GROUP BY supplier_name");

        var result = new List<ArApSummary>();
        foreach (var r in salesSum)
        {
            var paid = receiptsSum.FirstOrDefault(p => p["customer_name"]?.ToString() == r["partner_name"]?.ToString());
            result.Add(new ArApSummary
            {
                PartnerName = r["partner_name"]?.ToString() ?? "", PartnerType = "客户",
                TotalOrderAmount = Convert.ToDecimal(r["total_order_amount"]),
                TotalPaidAmount = paid != null ? Convert.ToDecimal(paid["total_paid"]) : 0
            });
        }
        foreach (var r in purchaseSum)
        {
            var paid = paymentsSum.FirstOrDefault(p => p["supplier_name"]?.ToString() == r["partner_name"]?.ToString());
            result.Add(new ArApSummary
            {
                PartnerName = r["partner_name"]?.ToString() ?? "", PartnerType = "供应商",
                TotalOrderAmount = Convert.ToDecimal(r["total_order_amount"]),
                TotalPaidAmount = paid != null ? Convert.ToDecimal(paid["total_paid"]) : 0
            });
        }
        return result;
    }

    // ==================== 报表统计 ====================
    public static List<ReportData> GetSalesReport(DateTime? start = null, DateTime? end = null)
    {
        using var conn = GetConnection();
        string sql = @"SELECT p.code, p.name, p.unit, c.name as category_name,
            AVG(sd.cost_price) as avg_cost_price,
            AVG(sd.price*(sd.discount_rate/100)) as avg_sale_price,
            AVG(sd.price*(sd.discount_rate/100) - sd.cost_price) as gross_profit,
            CASE WHEN AVG(sd.price*(sd.discount_rate/100)) > 0 THEN ROUND((AVG(sd.price*(sd.discount_rate/100))-AVG(sd.cost_price))/AVG(sd.price*(sd.discount_rate/100))*100,2) ELSE 0 END as profit_rate,
            COALESCE(SUM(sd.quantity),0) as total_sold,
            COALESCE(SUM(sd.amount*(sd.discount_rate/100)),0) as total_revenue,
            COALESCE(SUM(sd.quantity * sd.cost_price),0) as total_cost
            FROM sales_details sd
            JOIN products p ON sd.product_id=p.id
            JOIN sales_orders so ON sd.order_id=so.id AND so.status='confirmed'
            LEFT JOIN categories c ON p.category_id=c.id
            WHERE 1=1";
        var param = new Dictionary<string, object>();
        if (start.HasValue) { sql += " AND so.order_date >= @s"; param["@s"] = start.Value.ToString("yyyy-MM-dd"); }
        if (end.HasValue) { sql += " AND so.order_date <= @e"; param["@e"] = end.Value.ToString("yyyy-MM-dd") + " 23:59:59"; }
        sql += " GROUP BY p.id ORDER BY total_revenue DESC";
        var rows = conn.ExecuteQuery(sql, param);
        return rows.Select(r => new ReportData
        {
            ProductCode = r["code"]?.ToString() ?? "", ProductName = r["name"]?.ToString() ?? "",
            CategoryName = r["category_name"]?.ToString(), Unit = r["unit"]?.ToString() ?? "",
            AvgCostPrice = Convert.ToDecimal(r["avg_cost_price"]), AvgSalePrice = Convert.ToDecimal(r["avg_sale_price"]),
            GrossProfit = Convert.ToDecimal(r["gross_profit"]), ProfitRate = Convert.ToDecimal(r["profit_rate"]),
            TotalSold = Convert.ToInt32(r["total_sold"]), TotalRevenue = Convert.ToDecimal(r["total_revenue"]),
            TotalCost = Convert.ToDecimal(r["total_cost"])
        }).ToList();
    }

    public static List<PurchaseReportData> GetPurchaseReport(DateTime? start = null, DateTime? end = null)
    {
        using var conn = GetConnection();
        string sql = @"SELECT p.code, p.name, p.unit, c.name as category_name, po.supplier_name,
            AVG(pd.price*(pd.discount_rate/100)) as avg_price,
            COALESCE(SUM(pd.quantity),0) as total_purchased,
            COALESCE(SUM(pd.amount*(pd.discount_rate/100)),0) as total_amount
            FROM purchase_details pd
            JOIN products p ON pd.product_id=p.id
            JOIN purchase_orders po ON pd.order_id=po.id AND po.status='confirmed'
            LEFT JOIN categories c ON p.category_id=c.id
            WHERE 1=1";
        var param = new Dictionary<string, object>();
        if (start.HasValue) { sql += " AND po.order_date >= @s"; param["@s"] = start.Value.ToString("yyyy-MM-dd"); }
        if (end.HasValue) { sql += " AND po.order_date <= @e"; param["@e"] = end.Value.ToString("yyyy-MM-dd") + " 23:59:59"; }
        sql += " GROUP BY p.id ORDER BY total_amount DESC";
        return conn.ExecuteQuery(sql, param).Select(r => new PurchaseReportData
        {
            ProductCode = r["code"]?.ToString() ?? "", ProductName = r["name"]?.ToString() ?? "",
            CategoryName = r["category_name"]?.ToString(), Unit = r["unit"]?.ToString() ?? "",
            AvgPrice = Convert.ToDecimal(r["avg_price"]), TotalPurchased = Convert.ToInt32(r["total_purchased"]),
            TotalAmount = Convert.ToDecimal(r["total_amount"]), SupplierName = r["supplier_name"]?.ToString()
        }).ToList();
    }

    public static ProfitSummary GetProfitSummary(DateTime? start = null, DateTime? end = null)
    {
        var saleParam = new Dictionary<string, object>();
        var purchParam = new Dictionary<string, object>();
        string saleFilter = "", purchFilter = "";
        if (start.HasValue) { saleFilter += " AND so.order_date >= @s"; saleParam["@s"] = start.Value.ToString("yyyy-MM-dd"); }
        if (end.HasValue) { saleFilter += " AND so.order_date <= @e"; saleParam["@e"] = end.Value.ToString("yyyy-MM-dd") + " 23:59:59"; }
        if (start.HasValue) { purchFilter += " AND po.order_date >= @s"; purchParam["@s"] = start.Value.ToString("yyyy-MM-dd"); }
        if (end.HasValue) { purchFilter += " AND po.order_date <= @e"; purchParam["@e"] = end.Value.ToString("yyyy-MM-dd") + " 23:59:59"; }

        using var conn = GetConnection();
        var summary = new ProfitSummary();
        var s = conn.ExecuteQuery($"SELECT COALESCE(SUM(total_amount*(discount_rate/100)),0) as rev,0 as cost FROM sales_orders WHERE status='confirmed'{saleFilter}", saleParam);
        if (s.Count > 0) summary.SalesRevenue = Convert.ToDecimal(s[0]["rev"]);
        s = conn.ExecuteQuery($"SELECT 0 as rev,COALESCE(SUM(sd.quantity*sd.cost_price),0) as cost FROM sales_details sd JOIN sales_orders so ON sd.order_id=so.id WHERE so.status='confirmed'{saleFilter}", saleParam);
        if (s.Count > 0) summary.SalesCost = Convert.ToDecimal(s[0]["cost"]);
        summary.GrossProfit = summary.SalesRevenue - summary.SalesCost;
        summary.ProfitRate = summary.SalesRevenue > 0 ? Math.Round(summary.GrossProfit / summary.SalesRevenue * 100, 2) : 0;
        var p = conn.ExecuteQuery($"SELECT COALESCE(SUM(total_amount*(discount_rate/100)),0) as amt FROM purchase_orders WHERE status='confirmed'{purchFilter}", purchParam);
        if (p.Count > 0) summary.PurchaseAmount = Convert.ToDecimal(p[0]["amt"]);
        summary.NetCashFlow = summary.SalesRevenue - summary.PurchaseAmount;
        var rc = conn.ExecuteQuery($"SELECT COALESCE(SUM(amount),0) as amt FROM receipts WHERE status='confirmed'{(start.HasValue ? " AND receipt_date>=@s" : "")}{(end.HasValue ? " AND receipt_date<=@e" : "")}", saleParam);
        summary.ReceivedAmount = rc.Count > 0 ? Convert.ToDecimal(rc[0]["amt"]) : 0;
        var py = conn.ExecuteQuery($"SELECT COALESCE(SUM(amount),0) as amt FROM payments WHERE status='confirmed'{(start.HasValue ? " AND payment_date>=@s" : "")}{(end.HasValue ? " AND payment_date<=@e" : "")}", purchParam);
        summary.PaidAmount = py.Count > 0 ? Convert.ToDecimal(py[0]["amt"]) : 0;
        var ar = GetArApSummary().Where(x => x.PartnerType == "客户").ToList();
        summary.ArBalance = ar.Sum(x => x.Balance);
        summary.ApBalance = GetArApSummary().Where(x => x.PartnerType == "供应商").ToList().Sum(x => x.Balance);
        return summary;
    }

    /// <summary>获取仪表盘关键数据摘要（销售额、采购额、应收应付等）</summary>
    public static Dictionary<string, decimal> GetDashboardSummary()
    {
        using var conn = GetConnection();
        return new Dictionary<string, decimal>
        {
            ["product_count"] = Convert.ToDecimal(conn.ExecuteScalar("SELECT COUNT(*) FROM products WHERE is_active=1") ?? 0),
            ["supplier_count"] = Convert.ToDecimal(conn.ExecuteScalar("SELECT COUNT(*) FROM suppliers") ?? 0),
            ["customer_count"] = Convert.ToDecimal(conn.ExecuteScalar("SELECT COUNT(*) FROM customers") ?? 0),
            ["total_inventory_value"] = Convert.ToDecimal(conn.ExecuteScalar("SELECT COALESCE(SUM(quantity*avg_cost),0) FROM inventory") ?? 0),
            ["today_sales"] = Convert.ToDecimal(conn.ExecuteScalar("SELECT COALESCE(SUM(total_amount*(discount_rate/100)),0) FROM sales_orders WHERE status='confirmed' AND date(order_date)=date('now','localtime')") ?? 0),
            ["today_purchase"] = Convert.ToDecimal(conn.ExecuteScalar("SELECT COALESCE(SUM(total_amount*(discount_rate/100)),0) FROM purchase_orders WHERE status='confirmed' AND date(order_date)=date('now','localtime')") ?? 0),
            ["today_received"] = Convert.ToDecimal(conn.ExecuteScalar("SELECT COALESCE(SUM(amount),0) FROM receipts WHERE status='confirmed' AND date(receipt_date)=date('now','localtime')") ?? 0),
            ["today_paid"] = Convert.ToDecimal(conn.ExecuteScalar("SELECT COALESCE(SUM(amount),0) FROM payments WHERE status='confirmed' AND date(payment_date)=date('now','localtime')") ?? 0),
        };
    }

    // ==================== 系统日志 ====================
    /// <summary>添加系统操作日志</summary>
    public static void AddLog(int userId, string username, string action, string? detail = null)
    {
        using var conn = GetConnection();
        conn.ExecuteNonQuery("INSERT INTO system_logs(user_id,username,action,detail) VALUES(@uid,@u,@a,@d)",
            new() { ["@uid"] = userId, ["@u"] = username, ["@a"] = action, ["@d"] = (object?)detail ?? DBNull.Value });
    }

    public static List<SystemLog> GetLogs(int limit = 100)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM system_logs ORDER BY id DESC LIMIT @l", new() { ["@l"] = limit }).Select(r => new SystemLog
        {
            Id = Convert.ToInt32(r["id"]), UserId = Convert.ToInt32(r["user_id"]),
            Username = r["username"]?.ToString() ?? "", Action = r["action"]?.ToString() ?? "",
            Detail = r["detail"]?.ToString(), CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
    }

    // ==================== 其他收支 ====================
    /// <summary>获取所有其他收支记录</summary>
    public static List<OtherTransaction> GetOtherTransactions()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM other_transactions ORDER BY id DESC").Select(r => new OtherTransaction
        {
            Id = Convert.ToInt32(r["id"]),
            TransactionNo = r["transaction_no"]?.ToString() ?? "",
            Direction = r["direction"]?.ToString() ?? "收入",
            Category = r["category"]?.ToString() ?? "",
            Amount = Convert.ToDecimal(r["amount"]),
            PartnerName = r["partner_name"]?.ToString(),
            PayMethod = r["pay_method"]?.ToString() ?? "银行转账",
            TransactionDate = DateTime.Parse(r["transaction_date"]?.ToString() ?? ""),
            Status = r["status"]?.ToString() ?? "confirmed",
            Remark = r["remark"]?.ToString(),
            CreatedBy = SafeGetInt(r, "created_by"),
            CreatedByName = r["created_by_name"]?.ToString() ?? "",
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
    }

    public static int SaveOtherTransaction(OtherTransaction t)
    {
        using var conn = GetConnection();
        if (t.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE other_transactions SET transaction_no=@tn,direction=@d,category=@c,amount=@a,
                partner_name=@pn,pay_method=@pm,transaction_date=@td,status=@s,remark=@r WHERE id=@id",
                OthParams(t, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO other_transactions(transaction_no,direction,category,amount,partner_name,pay_method,transaction_date,status,remark,created_by,created_by_name)
                VALUES(@tn,@d,@c,@a,@pn,@pm,@td,@s,@r,@cb,@cbn)", OthParams(t, false));
            t.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        return t.Id;
    }

    private static Dictionary<string, object> OthParams(OtherTransaction t, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@tn"] = t.TransactionNo, ["@d"] = t.Direction, ["@c"] = t.Category, ["@a"] = t.Amount,
            ["@pn"] = (object?)t.PartnerName ?? DBNull.Value, ["@pm"] = t.PayMethod,
            ["@td"] = t.TransactionDate.ToString("yyyy-MM-dd HH:mm:ss"), ["@s"] = t.Status,
            ["@r"] = (object?)t.Remark ?? DBNull.Value, ["@cb"] = t.CreatedBy, ["@cbn"] = t.CreatedByName
        };
        if (incId) d["@id"] = t.Id;
        return d;
    }

        // ==================== 资金账户 ====================
        /// <summary>获取所有结算账户列表</summary>
        public static List<Account> GetAccounts()
        {
            using var conn = GetConnection();
            return conn.ExecuteQuery("SELECT * FROM accounts ORDER BY id").Select(r => new Account
            {
                Id = Convert.ToInt32(r["id"]), Name = r["name"]?.ToString() ?? "",
                AccountNo = r["account_no"]?.ToString() ?? "",
                AccountType = r["account_type"]?.ToString() ?? "",
                Balance = Convert.ToDecimal(r["balance"]),
                Remark = r["remark"]?.ToString()
            }).ToList();
        }

        /// <summary>保存结算账户（新增或更新）</summary>
        public static void SaveAccount(Account a)
        {
            using var conn = GetConnection();
            if (a.Id > 0)
                conn.ExecuteNonQuery("UPDATE accounts SET name=@n,account_no=@an,account_type=@at,balance=@b,remark=@r WHERE id=@id",
                    new() { ["@n"] = a.Name, ["@an"] = a.AccountNo, ["@at"] = a.AccountType, ["@b"] = a.Balance, ["@r"] = (object?)a.Remark ?? DBNull.Value, ["@id"] = a.Id });
            else
                conn.ExecuteNonQuery("INSERT INTO accounts(name,account_no,account_type,balance,remark) VALUES(@n,@an,@at,@b,@r)",
                    new() { ["@n"] = a.Name, ["@an"] = a.AccountNo, ["@at"] = a.AccountType, ["@b"] = a.Balance, ["@r"] = (object?)a.Remark ?? DBNull.Value });
        }

        // ==================== 账户流水（统一） ====================
        public static List<AccountFlow> GetAccountFlows(DateTime? start = null, DateTime? end = null)
    {
        using var conn = GetConnection();
        var param = new Dictionary<string, object>();
        string dateWhere = "";
        if (start.HasValue) { dateWhere += " AND flow_date>=@s"; param["@s"] = start.Value.ToString("yyyy-MM-dd"); }
        if (end.HasValue) { dateWhere += " AND flow_date<=@e"; param["@e"] = end.Value.ToString("yyyy-MM-dd") + " 23:59:59"; }
        string sql = $@"SELECT '收款' as flow_type,receipt_no as flow_no,customer_name as partner_name,
            amount,pay_method,receipt_date as flow_date,status,remark FROM receipts WHERE status='confirmed'{dateWhere}
            UNION ALL
            SELECT '付款',payment_no,supplier_name,-amount,pay_method,payment_date,status,remark FROM payments WHERE status='confirmed'{dateWhere}
            UNION ALL
            SELECT '其他收入',transaction_no,IFNULL(partner_name,''),amount,pay_method,transaction_date,status,remark FROM other_transactions WHERE direction='收入' AND status='confirmed'{dateWhere}
            UNION ALL
            SELECT '其他支出',transaction_no,IFNULL(partner_name,''),-amount,pay_method,transaction_date,status,remark FROM other_transactions WHERE direction='支出' AND status='confirmed'{dateWhere}
            ORDER BY flow_date DESC";
        return conn.ExecuteQuery(sql, param).Select(r => new AccountFlow
        {
            FlowType = r["flow_type"]?.ToString() ?? "",
            FlowNo = r["flow_no"]?.ToString() ?? "",
            PartnerName = r["partner_name"]?.ToString() ?? "",
            Amount = Convert.ToDecimal(r["amount"]),
            PayMethod = r["pay_method"]?.ToString() ?? "",
            FlowDate = DateTime.Parse(r["flow_date"]?.ToString() ?? ""),
            Status = r["status"]?.ToString() ?? "",
            Remark = r["remark"]?.ToString()
        }).ToList();
    }

    public static int SaveAccountFlow(AccountFlow af)
    {
        using var conn = GetConnection();
        if (af.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE account_flows SET account_id=@ai,account_name=@an,flow_type=@ft,flow_no=@fn,
                direction=@d,partner_name=@pn,amount=@a,balance=@b,pay_method=@pm,ref_order_no=@ro,
                flow_date=@fd,status=@s,remark=@r WHERE id=@id",
                AfParams(af, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO account_flows(account_id,account_name,flow_type,flow_no,direction,partner_name,amount,balance,pay_method,ref_order_no,flow_date,status,remark,created_by,created_by_name)
                VALUES(@ai,@an,@ft,@fn,@d,@pn,@a,@b,@pm,@ro,@fd,@s,@r,@cb,@cbn)", AfParams(af, false));
            af.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        return af.Id;
    }

    private static Dictionary<string, object> AfParams(AccountFlow af, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@ai"] = af.AccountId, ["@an"] = af.AccountName, ["@ft"] = af.FlowType,
            ["@fn"] = af.FlowNo, ["@d"] = af.Direction, ["@pn"] = af.PartnerName,
            ["@a"] = af.Amount, ["@b"] = af.Balance, ["@pm"] = af.PayMethod,
            ["@ro"] = (object?)af.RefOrderNo ?? DBNull.Value,
            ["@fd"] = af.FlowDate.ToString("yyyy-MM-dd HH:mm:ss"),
            ["@s"] = af.Status, ["@r"] = (object?)af.Remark ?? DBNull.Value,
            ["@cb"] = af.CreatedBy, ["@cbn"] = af.CreatedByName
        };
        if (incId) d["@id"] = af.Id;
        return d;
    }

    // ==================== 往来对账 ====================
    public static List<ReconciliationItem> GetReconciliation()
    {
        using var conn = GetConnection();
        var result = new List<ReconciliationItem>();
        // 客户对账
        var custSales = conn.ExecuteQuery(@"SELECT c.name,COALESCE(SUM(so.total_amount*(so.discount_rate/100)),0) as sales FROM customers c
            LEFT JOIN sales_orders so ON c.id=so.customer_id AND so.status='confirmed' GROUP BY c.id,c.name");
        var custRecv = conn.ExecuteQuery(@"SELECT customer_name,COALESCE(SUM(amount),0) as received FROM receipts WHERE status='confirmed' GROUP BY customer_name");
        foreach (var s in custSales)
        {
            var nm = s["name"]?.ToString() ?? "";
            var rc = custRecv.FirstOrDefault(r => r["customer_name"]?.ToString() == nm);
            result.Add(new ReconciliationItem { PartnerName = nm, PartnerType = "客户", CurrentSales = Convert.ToDecimal(s["sales"]), CurrentReceived = rc != null ? Convert.ToDecimal(rc["received"]) : 0 });
        }
        // 供应商对账
        var suppPurch = conn.ExecuteQuery(@"SELECT s.name,COALESCE(SUM(po.total_amount*(po.discount_rate/100)),0) as purchases FROM suppliers s
            LEFT JOIN purchase_orders po ON s.id=po.supplier_id AND po.status='confirmed' GROUP BY s.id,s.name");
        var suppPay = conn.ExecuteQuery(@"SELECT supplier_name,COALESCE(SUM(amount),0) as paid FROM payments WHERE status='confirmed' GROUP BY supplier_name");
        foreach (var p in suppPurch)
        {
            var nm = p["name"]?.ToString() ?? "";
            var py = suppPay.FirstOrDefault(r => r["supplier_name"]?.ToString() == nm);
            result.Add(new ReconciliationItem { PartnerName = nm, PartnerType = "供应商", CurrentSales = Convert.ToDecimal(p["purchases"]), CurrentReceived = py != null ? Convert.ToDecimal(py["paid"]) : 0 });
        }
        foreach (var item in result) item.ClosingBalance = item.CurrentSales - item.CurrentReceived;
        return result;
    }

    /// <summary>获取所有往来对账记录</summary>
    public static List<Reconciliation> GetReconciliations()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM reconciliations ORDER BY id DESC").Select(r => new Reconciliation
        {
            Id = Convert.ToInt32(r["id"]),
            OrderNo = r["order_no"]?.ToString() ?? "",
            PartnerName = r["partner_name"]?.ToString() ?? "",
            PartnerType = r["partner_type"]?.ToString() ?? "",
            OpeningBalance = Convert.ToDecimal(r["opening_balance"]),
            PeriodAmount = Convert.ToDecimal(r["period_amount"]),
            ClosingBalance = Convert.ToDecimal(r["closing_balance"]),
            ReconciliationDate = DateTime.Parse(r["reconciliation_date"]?.ToString() ?? ""),
            Status = r["status"]?.ToString() ?? "draft",
            Remark = r["remark"]?.ToString(),
            CreatedBy = SafeGetInt(r, "created_by"),
            CreatedByName = r["created_by_name"]?.ToString() ?? "",
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
    }

    public static int SaveReconciliation(Reconciliation rc)
    {
        using var conn = GetConnection();
        if (rc.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE reconciliations SET order_no=@on,partner_name=@pn,partner_type=@pt,
                opening_balance=@ob,period_amount=@pa,closing_balance=@cb,reconciliation_date=@rd,status=@s,remark=@r WHERE id=@id",
                RecnParams(rc, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO reconciliations(order_no,partner_name,partner_type,opening_balance,period_amount,closing_balance,reconciliation_date,status,remark,created_by,created_by_name)
                VALUES(@on,@pn,@pt,@ob,@pa,@cb,@rd,@s,@r,@cby,@cbn)", RecnParams(rc, false));
            rc.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        return rc.Id;
    }

    private static Dictionary<string, object> RecnParams(Reconciliation rc, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@on"] = rc.OrderNo, ["@pn"] = rc.PartnerName, ["@pt"] = rc.PartnerType,
            ["@ob"] = rc.OpeningBalance, ["@pa"] = rc.PeriodAmount, ["@cb"] = rc.ClosingBalance,
            ["@rd"] = rc.ReconciliationDate.ToString("yyyy-MM-dd HH:mm:ss"), ["@s"] = rc.Status,
            ["@r"] = (object?)rc.Remark ?? DBNull.Value, ["@cby"] = rc.CreatedBy, ["@cbn"] = rc.CreatedByName
        };
        if (incId) d["@id"] = rc.Id;
        return d;
    }

    // ==================== 报损单 ====================
    /// <summary>获取所有报损单列表</summary>
    public static List<LossOrder> GetLossOrders()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM loss_orders ORDER BY id DESC").Select(r => new LossOrder
        {
            Id = Convert.ToInt32(r["id"]), OrderNo = r["order_no"]?.ToString() ?? "",
            WarehouseId = SafeGetInt(r, "warehouse_id"), WarehouseName = r["warehouse_name"]?.ToString() ?? "",
            OrderDate = DateTime.Parse(r["order_date"]?.ToString() ?? ""), TotalAmount = Convert.ToDecimal(r["total_amount"]),
            Status = r["status"]?.ToString() ?? "draft", Remark = r["remark"]?.ToString(),
            CreatedBy = SafeGetInt(r, "created_by"), CreatedByName = r["created_by_name"]?.ToString() ?? "",
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
        foreach (var o in orders) o.Details = GetLossDetails(o.Id);
        return orders;
    }

    private static List<LossDetail> GetLossDetails(int orderId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM loss_details WHERE order_id=@oid", new() { ["@oid"] = orderId }).Select(r => new LossDetail
        {
            Id = Convert.ToInt32(r["id"]), OrderId = orderId, ProductId = Convert.ToInt32(r["product_id"]),
            ProductName = r["product_name"]?.ToString() ?? "", ProductCode = r["product_code"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"]),
            CostPrice = Convert.ToDecimal(r["cost_price"]), Amount = Convert.ToDecimal(r["amount"])
        }).ToList();
    }

    public static int SaveLossOrder(LossOrder o)
    {
        using var conn = GetConnection();
        if (o.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE loss_orders SET order_no=@on,warehouse_id=@wi,warehouse_name=@wn,
                order_date=@od,total_amount=@ta,status=@s,remark=@r WHERE id=@id", LossParams(o, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO loss_orders(order_no,warehouse_id,warehouse_name,order_date,total_amount,status,remark,created_by,created_by_name)
                VALUES(@on,@wi,@wn,@od,@ta,@s,@r,@cb,@cbn)", LossParams(o, false));
            o.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        conn.ExecuteNonQuery("DELETE FROM loss_details WHERE order_id=@oid", new() { ["@oid"] = o.Id });
        foreach (var d in o.Details)
            conn.ExecuteNonQuery("INSERT INTO loss_details(order_id,product_id,product_name,product_code,unit,quantity,cost_price,amount) VALUES(@oi,@pi,@pn,@pc,@u,@q,@cp,@a)",
                new() { ["@oi"] = o.Id, ["@pi"] = d.ProductId, ["@pn"] = d.ProductName, ["@pc"] = d.ProductCode, ["@u"] = d.Unit, ["@q"] = d.Quantity, ["@cp"] = d.CostPrice, ["@a"] = d.Amount });
        return o.Id;
    }

    private static Dictionary<string, object> LossParams(LossOrder o, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@on"] = o.OrderNo, ["@wi"] = o.WarehouseId, ["@wn"] = o.WarehouseName,
            ["@od"] = o.OrderDate.ToString("yyyy-MM-dd HH:mm:ss"), ["@ta"] = o.TotalAmount,
            ["@s"] = o.Status, ["@r"] = (object?)o.Remark ?? DBNull.Value, ["@cb"] = o.CreatedBy, ["@cbn"] = o.CreatedByName
        };
        if (incId) d["@id"] = o.Id;
        return d;
    }

    // ==================== 报溢单 ====================
    /// <summary>获取所有报溢单列表</summary>
    public static List<GainOrder> GetGainOrders()
    {
        using var conn = GetConnection();
        var orders = conn.ExecuteQuery("SELECT * FROM gain_orders ORDER BY id DESC").Select(r => new GainOrder
        {
            Id = Convert.ToInt32(r["id"]), OrderNo = r["order_no"]?.ToString() ?? "",
            WarehouseId = SafeGetInt(r, "warehouse_id"), WarehouseName = r["warehouse_name"]?.ToString() ?? "",
            OrderDate = DateTime.Parse(r["order_date"]?.ToString() ?? ""), TotalAmount = Convert.ToDecimal(r["total_amount"]),
            Status = r["status"]?.ToString() ?? "draft", Remark = r["remark"]?.ToString(),
            CreatedBy = SafeGetInt(r, "created_by"), CreatedByName = r["created_by_name"]?.ToString() ?? "",
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
        foreach (var o in orders) o.Details = GetGainDetails(o.Id);
        return orders;
    }

    private static List<GainDetail> GetGainDetails(int orderId)
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM gain_details WHERE order_id=@oid", new() { ["@oid"] = orderId }).Select(r => new GainDetail
        {
            Id = Convert.ToInt32(r["id"]), OrderId = orderId, ProductId = Convert.ToInt32(r["product_id"]),
            ProductName = r["product_name"]?.ToString() ?? "", ProductCode = r["product_code"]?.ToString() ?? "",
            Unit = r["unit"]?.ToString() ?? "", Quantity = Convert.ToInt32(r["quantity"]),
            CostPrice = Convert.ToDecimal(r["cost_price"]), Amount = Convert.ToDecimal(r["amount"])
        }).ToList();
    }

    public static int SaveGainOrder(GainOrder o)
    {
        using var conn = GetConnection();
        if (o.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE gain_orders SET order_no=@on,warehouse_id=@wi,warehouse_name=@wn,
                order_date=@od,total_amount=@ta,status=@s,remark=@r WHERE id=@id", GainParams(o, true));
        else
        {
            conn.ExecuteNonQuery(@"INSERT INTO gain_orders(order_no,warehouse_id,warehouse_name,order_date,total_amount,status,remark,created_by,created_by_name)
                VALUES(@on,@wi,@wn,@od,@ta,@s,@r,@cb,@cbn)", GainParams(o, false));
            o.Id = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()") ?? 0);
        }
        conn.ExecuteNonQuery("DELETE FROM gain_details WHERE order_id=@oid", new() { ["@oid"] = o.Id });
        foreach (var d in o.Details)
            conn.ExecuteNonQuery("INSERT INTO gain_details(order_id,product_id,product_name,product_code,unit,quantity,cost_price,amount) VALUES(@oi,@pi,@pn,@pc,@u,@q,@cp,@a)",
                new() { ["@oi"] = o.Id, ["@pi"] = d.ProductId, ["@pn"] = d.ProductName, ["@pc"] = d.ProductCode, ["@u"] = d.Unit, ["@q"] = d.Quantity, ["@cp"] = d.CostPrice, ["@a"] = d.Amount });
        return o.Id;
    }

    private static Dictionary<string, object> GainParams(GainOrder o, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@on"] = o.OrderNo, ["@wi"] = o.WarehouseId, ["@wn"] = o.WarehouseName,
            ["@od"] = o.OrderDate.ToString("yyyy-MM-dd HH:mm:ss"), ["@ta"] = o.TotalAmount,
            ["@s"] = o.Status, ["@r"] = (object?)o.Remark ?? DBNull.Value, ["@cb"] = o.CreatedBy, ["@cbn"] = o.CreatedByName
        };
        if (incId) d["@id"] = o.Id;
        return d;
    }

    // ==================== 部门 ====================
    /// <summary>获取所有部门列表</summary>
    public static List<Department> GetDepartments()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery("SELECT * FROM departments ORDER BY id").Select(r => new Department
        {
            Id = Convert.ToInt32(r["id"]), Name = r["name"]?.ToString() ?? "",
            Remark = r["remark"]?.ToString(), CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
    }

    /// <summary>保存部门（新增或更新）</summary>
    public static void SaveDepartment(Department d)
    {
        using var conn = GetConnection();
        if (d.Id > 0)
            conn.ExecuteNonQuery("UPDATE departments SET name=@n,remark=@r WHERE id=@id",
                new() { ["@n"] = d.Name, ["@r"] = (object?)d.Remark ?? DBNull.Value, ["@id"] = d.Id });
        else
            conn.ExecuteNonQuery("INSERT INTO departments(name,remark) VALUES(@n,@r)",
                new() { ["@n"] = d.Name, ["@r"] = (object?)d.Remark ?? DBNull.Value });
    }

    /// <summary>根据ID删除部门</summary>
    public static void DeleteDepartment(int id) { using var conn = GetConnection(); conn.ExecuteNonQuery("DELETE FROM departments WHERE id=@id", new() { ["@id"] = id }); }

    // ==================== 员工 ====================
    /// <summary>获取所有员工列表</summary>
    public static List<Employee> GetEmployees()
    {
        using var conn = GetConnection();
        return conn.ExecuteQuery(@"SELECT e.*,d.name as department_name FROM employees e
            LEFT JOIN departments d ON e.department_id=d.id ORDER BY e.id").Select(r => new Employee
        {
            Id = Convert.ToInt32(r["id"]), Code = r["code"]?.ToString() ?? "",
            Name = r["name"]?.ToString() ?? "", DepartmentId = SafeGetInt(r, "department_id"),
            DepartmentName = r["department_name"]?.ToString() ?? "",
            Phone = r["phone"]?.ToString(), Position = r["position"]?.ToString(),
            IsActive = Convert.ToBoolean(Convert.ToInt32(r["is_active"])),
            CreatedAt = DateTime.Parse(r["created_at"]?.ToString() ?? "")
        }).ToList();
    }

    /// <summary>保存员工（新增或更新）</summary>
    public static void SaveEmployee(Employee e)
    {
        using var conn = GetConnection();
        if (e.Id > 0)
            conn.ExecuteNonQuery(@"UPDATE employees SET code=@c,name=@n,department_id=@di,department_name=@dn,
                phone=@p,position=@po,is_active=@ia WHERE id=@id",
                EmpParams(e, true));
        else
            conn.ExecuteNonQuery(@"INSERT INTO employees(code,name,department_id,department_name,phone,position,is_active)
                VALUES(@c,@n,@di,@dn,@p,@po,@ia)", EmpParams(e, false));
    }

    private static Dictionary<string, object> EmpParams(Employee e, bool incId)
    {
        var d = new Dictionary<string, object>
        {
            ["@c"] = e.Code, ["@n"] = e.Name, ["@di"] = e.DepartmentId, ["@dn"] = e.DepartmentName,
            ["@p"] = (object?)e.Phone ?? DBNull.Value, ["@po"] = (object?)e.Position ?? DBNull.Value, ["@ia"] = e.IsActive ? 1 : 0
        };
        if (incId) d["@id"] = e.Id;
        return d;
    }

    /// <summary>根据ID删除员工</summary>
    public static void DeleteEmployee(int id) { using var conn = GetConnection(); conn.ExecuteNonQuery("DELETE FROM employees WHERE id=@id", new() { ["@id"] = id }); }

    // ==================== 辅助方法 ====================
    private static int SafeGetInt(Dictionary<string, object> r, string key)
    {
        if (!r.ContainsKey(key)) return 0;
        return r[key] == DBNull.Value ? 0 : Convert.ToInt32(r[key]);
    }

    private static int SafeGetInt(Dictionary<string, object> r, string key, int defaultValue)
    {
        if (!r.ContainsKey(key)) return defaultValue;
        return r[key] == DBNull.Value ? defaultValue : Convert.ToInt32(r[key]);
    }

    private static decimal SafeGetDecimal(Dictionary<string, object> r, string key, decimal def = 0)
    {
        if (!r.ContainsKey(key)) return def;
        return r[key] == DBNull.Value ? def : Convert.ToDecimal(r[key]);
    }

    private static DateTime? SafeGetDateTime(Dictionary<string, object> r, string key)
    {
        if (!r.ContainsKey(key)) return null;
        return r[key] == DBNull.Value ? null : DateTime.Parse(r[key]?.ToString() ?? "");
    }
}

// ==================== SqliteConnection 扩展方法 ====================
public static class SqliteExtensions
{
    public static List<Dictionary<string, object>> ExecuteQuery(this SqliteConnection conn, string sql, Dictionary<string, object>? param = null)
    {
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParams(cmd, param);
        using var reader = cmd.ExecuteReader();
        var result = new List<Dictionary<string, object>>();
        while (reader.Read())
        {
            var row = new Dictionary<string, object>();
            for (int i = 0; i < reader.FieldCount; i++)
                row[reader.GetName(i)] = reader.GetValue(i);
            result.Add(row);
        }
        return result;
    }

    public static int ExecuteNonQuery(this SqliteConnection conn, string sql, Dictionary<string, object>? param = null)
    {
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParams(cmd, param);
        return cmd.ExecuteNonQuery();
    }

    public static object? ExecuteScalar(this SqliteConnection conn, string sql, Dictionary<string, object>? param = null)
    {
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParams(cmd, param);
        return cmd.ExecuteScalar();
    }

    private static void AddParams(SqliteCommand cmd, Dictionary<string, object>? param)
    {
        if (param != null)
            foreach (var kv in param)
                cmd.Parameters.AddWithValue(kv.Key, kv.Value ?? DBNull.Value);
    }
}
