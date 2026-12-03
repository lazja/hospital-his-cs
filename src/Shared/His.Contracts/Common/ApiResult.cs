// ============================================================================
// 文件职责：全系统统一 API 响应包装模型（位于共享契约层 His.Contracts）
// 作用说明：前后端共用这个泛型结构，保证服务端每个接口返回的 JSON 格式完全一致，
//          客户端只需统一判断 Success 就能知道请求是否成功，不需要猜每个接口的返回格式。
// ============================================================================
namespace His.Contracts.Common;

/// <summary>
/// 统一接口返回对象
/// </summary>
/// <typeparam name="T">实际业务数据的类型（如登录结果、科室列表等）</typeparam>
/// <param name="Success">本次请求是否业务成功（true=成功，false=失败）</param>
/// <param name="Message">给前端展示的提示信息或错误原因</param>
/// <param name="Data">成功时携带的业务数据，失败时通常为 null</param>
/// <param name="Code">业务状态码（如 "200"、"401"、"403"）</param>
public record ApiResult<T>(bool Success, string Message, T? Data = default, string? Code = null)
{
    /// <summary>快捷构造“成功”响应</summary>
    public static ApiResult<T> Ok(T data, string message = "OK") => new(true, message, data, "200");

    /// <summary>快捷构造“失败”响应</summary>
    public static ApiResult<T> Fail(string message, string code = "400") => new(false, message, default, code);
}
