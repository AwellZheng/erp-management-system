using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Linq;
using ErpWpf.Models;

namespace ErpWpf.Services;

/// <summary>
/// 商城/云店 HTTP 服务
/// 使用 HttpListener 实现轻量级 Web 服务，无需额外依赖
/// 提供商品查询和在线下单 API，供外部客户访问
/// </summary>
public class MallServer
{
    /// <summary>HTTP 监听器（监听指定端口的所有传入请求）</summary>
    private HttpListener? _listener;
    /// <summary>服务运行状态标志</summary>
    private bool _running;
    /// <summary>监听端口号（默认8080）</summary>
    private int _port = 8080;

    /// <summary>当前监听端口</summary>
    public int Port => _port;
    /// <summary>服务是否正在运行</summary>
    public bool IsRunning => _running;

    /// <summary>
    /// 启动商城 HTTP 服务
    /// 监听 http://+:{port} 前缀，允许外部访问
    /// </summary>
    /// <param name="port">监听端口号</param>
    public void Start(int port)
    {
        if (_running) return; // 防止重复启动
        _port = port;
        _listener = new HttpListener();
        // "+" 表示监听所有网络接口，允许局域网和外部访问
        _listener.Prefixes.Add($"http://+:{_port}/");
        _listener.Start();
        _running = true;
        // 在后台线程中持续监听请求，不阻塞UI线程
        Task.Run(ListenLoop);
    }

    /// <summary>
    /// 停止商城 HTTP 服务
    /// </summary>
    public void Stop()
    {
        _running = false;
        try { _listener?.Stop(); _listener?.Close(); } catch { /* 忽略关闭时的异常 */ }
    }

    /// <summary>
    /// 请求监听循环
    /// 持续等待HTTP请求，每个请求交给独立线程处理
    /// </summary>
    private async Task ListenLoop()
    {
        while (_running)
        {
            try
            {
                // 异步等待HTTP请求
                var ctx = await _listener!.GetContextAsync();
                // 为每个请求启动独立任务处理（不阻塞监听循环）
                _ = Task.Run(() => HandleRequest(ctx));
            }
            catch (HttpListenerException) { break; } // 服务已停止
            catch { /* 忽略其他异常 */ }
        }
    }

    /// <summary>
    /// 处理HTTP请求 - 路由分发
    /// 支持 CORS 跨域请求（允许前端页面调用API）
    /// </summary>
    private void HandleRequest(HttpListenerContext ctx)
    {
        var resp = ctx.Response;
        try
        {
            // 设置 CORS 跨域头，允许前端页面跨域调用
            resp.Headers.Add("Access-Control-Allow-Origin", "*");
            resp.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            resp.Headers.Add("Access-Control-Allow-Headers", "Content-Type");
            resp.ContentType = "application/json; charset=utf-8";

            // 处理浏览器的 OPTIONS 预检请求
            if (ctx.Request.HttpMethod == "OPTIONS")
            {
                resp.StatusCode = 200;
                resp.Close();
                return;
            }

            // 路由匹配：根据URL路径分发到不同处理逻辑
            var path = ctx.Request.Url!.AbsolutePath.ToLower();
            string json;

            switch (path)
            {
                // ===== 获取商城商品列表 =====
                // GET /api/products
                // 返回所有已上架的商品信息（含库存量）
                case "/api/products":
                    json = JsonSerializer.Serialize(DatabaseService.GetProducts().Where(p => p.IsActive && p.IsMall).Select(p => new
                    {
                        p.Id,           // 商品ID
                        p.Code,         // 商品编码
                        p.Name,         // 商品名称
                        p.Unit,         // 计量单位
                        p.Spec,         // 规格型号
                        p.SalePrice,    // 销售单价
                        p.ImageUrl,     // 商品图片URL
                        p.MallDesc,     // 商品描述
                        // 实时计算各仓库总库存
                        stock = DatabaseService.GetInventory().Where(i => i.ProductId == p.Id).Sum(i => i.Quantity)
                    }));
                    break;

                // ===== 在线下单 =====
                // POST /api/order
                // 请求体JSON格式：{"customerName":"张三","customerPhone":"13800138000","customerAddress":"xxx","items":[{"productId":1,"quantity":2,"price":99.9}]}
                case "/api/order":
                    if (ctx.Request.HttpMethod == "POST")
                    {
                        // 读取POST请求体
                        using var reader = new StreamReader(ctx.Request.InputStream, Encoding.UTF8);
                        var body = reader.ReadToEnd();
                        var data = JsonSerializer.Deserialize<JsonElement>(body);
                        // 自动生成订单编号（ML + 时间戳）
                        var orderNo = "ML" + DateTime.Now.ToString("yyyyMMddHHmmss");
                        // 提取客户信息
                        var customerName = data.GetProperty("customerName").GetString() ?? "";
                        var customerPhone = data.GetProperty("customerPhone").GetString() ?? "";
                        var customerAddress = data.TryGetProperty("customerAddress", out var addr) ? addr.GetString() : null;
                        var items = data.GetProperty("items").EnumerateArray();

                        using var conn = DatabaseService.GetConnection();
                        using var txn = conn.BeginTransaction(); // 事务保证订单和明细一起写入
                        try
                        {
                            // 插入商城订单主表
                            conn.ExecuteNonQuery("INSERT INTO mall_orders(order_no,customer_name,customer_phone,customer_address,total_amount,status) VALUES(@on,@cn,@cp,@ca,0,'pending')",
                                new() { ["@on"] = orderNo, ["@cn"] = customerName, ["@cp"] = customerPhone, ["@ca"] = (object?)customerAddress ?? DBNull.Value });
                            var orderId = Convert.ToInt32(conn.ExecuteScalar("SELECT last_insert_rowid()"));
                            decimal total = 0;
                            // 逐条插入订单明细
                            foreach (var item in items)
                            {
                                int pid = item.GetProperty("productId").GetInt32();
                                int qty = item.GetProperty("quantity").GetInt32();
                                decimal price = item.GetProperty("price").GetDecimal();
                                decimal amt = qty * price; // 明细金额 = 数量 × 单价
                                total += amt;
                                conn.ExecuteNonQuery("INSERT INTO mall_order_details(order_id,product_id,quantity,price,amount) VALUES(@oid,@pid,@q,@p,@a)",
                                    new() { ["@oid"] = orderId, ["@pid"] = pid, ["@q"] = qty, ["@p"] = price, ["@a"] = amt });
                            }
                            // 更新订单总金额
                            conn.ExecuteNonQuery("UPDATE mall_orders SET total_amount=@ta WHERE id=@id",
                                new() { ["@ta"] = total, ["@id"] = orderId });
                            txn.Commit(); // 提交事务
                            json = $"{{\"success\":true,\"orderNo\":\"{orderNo}\"}}";
                        }
                        catch { txn.Rollback(); json = "{\"success\":false,\"msg\":\"下单失败\"}"; }
                    }
                    else { json = "{\"error\":\"POST only\"}"; resp.StatusCode = 405; } // 只接受POST
                    break;

                // ===== 404 未找到 =====
                default:
                    json = "{\"error\":\"Not found\"}";
                    resp.StatusCode = 404;
                    break;
            }

            // 将JSON字符串写入响应体
            var buffer = Encoding.UTF8.GetBytes(json);
            resp.ContentLength64 = buffer.Length;
            resp.OutputStream.Write(buffer, 0, buffer.Length);
        }
        catch (Exception ex)
        {
            try
            {
                // 返回500错误信息
                var err = Encoding.UTF8.GetBytes($"{{\"error\":\"{ex.Message}\"}}");
                resp.StatusCode = 500;
                resp.ContentLength64 = err.Length;
                resp.OutputStream.Write(err, 0, err.Length);
            }
            catch { /* 忽略响应写入失败 */ }
        }
        finally { resp.Close(); /* 确保响应流关闭 */ }
    }
}

/// <summary>
/// IDbConnection 扩展方法
/// 为 SQLite 连接添加 ExecuteNonQuery 和 ExecuteScalar 的便捷写法
/// 支持命名参数绑定（防止SQL注入）
/// </summary>
public static class DbExtensions
{
    /// <summary>
    /// 执行非查询SQL（INSERT/UPDATE/DELETE），返回影响行数
    /// </summary>
    /// <param name="conn">数据库连接</param>
    /// <param name="sql">要执行的SQL语句</param>
    /// <param name="parameters">参数键值对（键为参数名如@name，值为参数值）</param>
    public static int ExecuteNonQuery(this System.Data.IDbConnection conn, string sql, Dictionary<string, object>? parameters = null)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        // 绑定参数，null值转为DBNull
        if (parameters != null)
            foreach (var p in parameters)
            {
                var param = cmd.CreateParameter();
                param.ParameterName = p.Key;
                param.Value = p.Value ?? DBNull.Value;
                cmd.Parameters.Add(param);
            }
        return cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// 执行查询并返回第一行第一列的值
    /// 通常用于获取 COUNT、SUM 或 last_insert_rowid()
    /// </summary>
    public static object? ExecuteScalar(this System.Data.IDbConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }
}