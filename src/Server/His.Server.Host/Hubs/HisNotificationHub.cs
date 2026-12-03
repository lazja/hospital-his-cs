// ============================================================================
// 文件职责：SignalR 实时消息推送中心 (WebSocket Hub)
// 作用说明：用于临床实时通知场景，例如：
//          1. 医生下达新医嘱 -> 推送到对应病区护士站弹出提醒
//          2. 检验科 LIS 回传危急值 -> 强弹窗推送给主管医生与责任护士
//          3. 门诊叫号 -> 推送给候诊大屏
// ============================================================================
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace His.Server.Host.Hubs;

[Authorize] // 必须携带有效 JWT 令牌才能建立 WebSocket 长连接
public class HisNotificationHub : Hub
{
    /// <summary>客户端登录或切换科室后，加入当前科室的广播分组</summary>
    public Task JoinDeptGroup(long deptId)
        => Groups.AddToGroupAsync(Context.ConnectionId, $"dept:{deptId}");

    /// <summary>客户端离开科室时，退出原科室广播分组</summary>
    public Task LeaveDeptGroup(long deptId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, $"dept:{deptId}");
}
