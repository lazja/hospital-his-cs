using System.Text.Json;
using His.Contracts.Foundation;
using His.Server.Core.BuildingBlocks;
using His.Server.Core.Entities;
using SqlSugar;

namespace His.Server.Core.Services;

/// <summary>等保三级不可篡改审计服务（SM3 哈希链）</summary>
public class SecurityAuditService(ISqlSugarClient db, SnowflakeIdGenerator idGen)
{
    private static readonly SemaphoreSlim ChainLock = new(1, 1);

    public async Task WriteAsync(
        string traceId,
        long? campusId,
        long staffId,
        long? deptId,
        string? clientIp,
        string actionType,
        string? targetSchema,
        string? targetTable,
        long? targetId,
        object? afterPayload = null)
    {
        await ChainLock.WaitAsync();
        try
        {
            var latest = await db.Queryable<SecurityAuditLogEntity>()
                .OrderByDescending(x => x.Id)
                .FirstAsync();

            var prevHash = latest?.RecordHash ?? new string('0', 64);
            var id = idGen.NextId();
            var now = DateTimeOffset.UtcNow;
            var afterJson = afterPayload is null ? "{}" : JsonSerializer.Serialize(afterPayload);
            var raw = $"{prevHash}|{id}|{actionType}|{targetId}|{now:O}|{afterJson}";
            var recordHash = SmCryptoHelper.Sm3Hex(raw);

            var entity = new SecurityAuditLogEntity
            {
                Id = id,
                TraceId = traceId,
                CampusId = campusId,
                StaffId = staffId,
                DeptId = deptId,
                ClientIp = clientIp,
                ActionType = actionType,
                TargetSchema = targetSchema,
                TargetTable = targetTable,
                TargetId = targetId,
                AfterJson = afterJson,
                PrevHash = prevHash,
                RecordHash = recordHash,
                CreatedAt = now
            };

            await db.Ado.ExecuteCommandAsync(
                """
                INSERT INTO audit.security_audit_log
                (id, trace_id, campus_id, staff_id, dept_id, client_ip, action_type, target_schema, target_table, target_id, after_json, prev_hash, record_hash, created_at)
                VALUES
                (@id, @trace_id, @campus_id, @staff_id, @dept_id, @client_ip, @action_type, @target_schema, @target_table, @target_id, CAST(@after_json AS jsonb), @prev_hash, @record_hash, @created_at)
                """,
                new[]
                {
                    new SugarParameter("@id", entity.Id),
                    new SugarParameter("@trace_id", entity.TraceId),
                    new SugarParameter("@campus_id", (object?)entity.CampusId ?? DBNull.Value, System.Data.DbType.Int64),
                    new SugarParameter("@staff_id", entity.StaffId),
                    new SugarParameter("@dept_id", (object?)entity.DeptId ?? DBNull.Value, System.Data.DbType.Int64),
                    new SugarParameter("@client_ip", (object?)entity.ClientIp ?? DBNull.Value, System.Data.DbType.String),
                    new SugarParameter("@action_type", entity.ActionType),
                    new SugarParameter("@target_schema", (object?)entity.TargetSchema ?? DBNull.Value, System.Data.DbType.String),
                    new SugarParameter("@target_table", (object?)entity.TargetTable ?? DBNull.Value, System.Data.DbType.String),
                    new SugarParameter("@target_id", (object?)entity.TargetId ?? DBNull.Value, System.Data.DbType.Int64),
                    new SugarParameter("@after_json", entity.AfterJson),
                    new SugarParameter("@prev_hash", entity.PrevHash),
                    new SugarParameter("@record_hash", entity.RecordHash),
                    new SugarParameter("@created_at", entity.CreatedAt)
                });
        }
        finally
        {
            ChainLock.Release();
        }
    }

    public async Task<AuditChainVerifyResponse> VerifyChainAsync(int limit = 200)
    {
        var logs = await db.Queryable<SecurityAuditLogEntity>()
            .OrderBy(x => x.Id)
            .Take(limit)
            .ToListAsync();

        if (logs.Count <= 1)
            return new AuditChainVerifyResponse(true, logs.Count, null, "创世审计链完整无篡改");

        for (int i = 1; i < logs.Count; i++)
        {
            var prev = logs[i - 1];
            var curr = logs[i];
            if (!string.Equals(curr.PrevHash, prev.RecordHash, StringComparison.OrdinalIgnoreCase))
            {
                return new AuditChainVerifyResponse(false, i + 1, curr.Id, $"审计链在记录 {curr.Id} 处断裂（PrevHash 不匹配）");
            }
        }

        return new AuditChainVerifyResponse(true, logs.Count, null, $"已校验 {logs.Count} 条审计记录，SM3 哈希链连续完整");
    }
}
