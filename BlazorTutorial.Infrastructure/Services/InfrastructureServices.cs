using System.Security.Cryptography;
using System.Text;
using BlazorTutorial.Application.DTOs;
using BlazorTutorial.Application.Interfaces;
using BlazorTutorial.Domain.Entities;
using BlazorTutorial.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BlazorTutorial.Infrastructure.Services;

public sealed class AuthService(
    IDbConnectionFactory connectionFactory,
    IDbContextFactory<AppDbContext> dbContextFactory,
    IConfiguration configuration,
    ILogger<AuthService> logger) : IAuthService
{
    private const string DefaultDemoSeedHash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";

    // 데모 비밀번호 우회는 appsettings.Development.json 에서만 켜집니다. (운영 환경 기본값: false)
    private readonly bool _demoPasswordBypassEnabled =
        bool.TryParse(configuration["Authentication:EnableDemoPasswordBypass"], out var enabled) && enabled;

    public async Task<(bool Success, string Message, UserSessionDto? User)> AuthenticateAsync(
        string loginId,
        string password,
        string? ipAddress = null)
    {
        try
        {
            UserAuthRow? userRow;
            List<RoleRow> roles;

            using (var conn = await connectionFactory.CreateOpenConnectionAsync())
            {
                const string userSql = """
                    SELECT u.USER_ID AS UserId,
                           u.LOGIN_ID AS LoginId,
                           u.USER_NAME AS UserName,
                           u.EMAIL AS Email,
                           u.PASSWORD_HASH AS PasswordHash,
                           u.POSITION AS Position,
                           u.IS_ACTIVE AS IsActive,
                           d.DEPT_NAME AS DepartmentName
                    FROM SYS_USERS u
                    LEFT JOIN SYS_DEPARTMENTS d ON u.DEPT_ID = d.DEPT_ID
                    WHERE LOWER(u.LOGIN_ID) = LOWER(:LoginId)
                    """;

                userRow = await conn.QueryFirstOrDefaultAsync<UserAuthRow>(userSql, new { LoginId = loginId.Trim() });
                if (userRow is null)
                {
                    logger.LogWarning("로그인 실패: 존재하지 않는 계정 {LoginId}", loginId);
                    return (false, "존재하지 않는 사용자 계정입니다.", null);
                }

                if (userRow.IsActive != "Y")
                {
                    logger.LogWarning("로그인 실패: 비활성화된 계정 {LoginId}", loginId);
                    return (false, "비활성화된 계정입니다. 관리자에게 문의하세요.", null);
                }

                var inputHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(password ?? string.Empty)));
                var isPasswordValid = string.Equals(inputHash, userRow.PasswordHash, StringComparison.OrdinalIgnoreCase)
                    || (_demoPasswordBypassEnabled
                        && string.Equals(userRow.PasswordHash, DefaultDemoSeedHash, StringComparison.OrdinalIgnoreCase)
                        && password == "1234");

                if (!isPasswordValid)
                {
                    logger.LogWarning("로그인 실패: 비밀번호 불일치 {LoginId}", loginId);
                    return (false, _demoPasswordBypassEnabled
                        ? "비밀번호가 올바르지 않습니다. (데모 비밀번호: 1234)"
                        : "비밀번호가 올바르지 않습니다.", null);
                }

                const string rolesSql = """
                    SELECT r.ROLE_CODE AS RoleCode,
                           r.ROLE_NAME AS RoleName
                    FROM SYS_USER_ROLES ur
                    INNER JOIN SYS_ROLES r ON ur.ROLE_ID = r.ROLE_ID
                    WHERE ur.USER_ID = :UserId
                    ORDER BY r.ROLE_ID
                    """;

                roles = (await conn.QueryAsync<RoleRow>(rolesSql, new { userRow.UserId })).ToList();
            }

            await using var db = await dbContextFactory.CreateDbContextAsync();
            var trackedUser = await db.SysUsers.FirstOrDefaultAsync(u => u.UserId == userRow.UserId);
            if (trackedUser is not null)
            {
                trackedUser.LastLoginAt = DateTime.Now;
            }

            db.SysAuditLogs.Add(new SysAuditLog
            {
                UserId = userRow.UserId,
                UserName = userRow.UserName,
                Action = "LOGIN",
                EntityName = "SYS_USERS",
                EntityId = userRow.LoginId,
                IpAddress = ipAddress ?? "127.0.0.1",
                Details = $"{userRow.UserName} ({userRow.LoginId}) 시스템 로그인 성공",
                CreatedAt = DateTime.Now
            });
            await db.SaveChangesAsync();

            var session = new UserSessionDto
            {
                UserId = userRow.UserId,
                LoginId = userRow.LoginId,
                UserName = userRow.UserName,
                Email = userRow.Email,
                DepartmentName = userRow.DepartmentName,
                Position = userRow.Position,
                Roles = roles.Select(r => r.RoleCode).ToList(),
                RoleNames = roles.Select(r => r.RoleName).ToList()
            };

            logger.LogInformation("로그인 성공: {LoginId} ({UserName})", session.LoginId, session.UserName);
            return (true, "로그인에 성공했습니다.", session);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "인증 처리 중 예외 발생: {LoginId}", loginId);
            return (false, $"DB 인증 처리 중 오류가 발생했습니다: {ex.Message}", null);
        }
    }

    public async Task LogLogoutAsync(long? userId, string? userName, string? ipAddress = null)
    {
        try
        {
            await using var db = await dbContextFactory.CreateDbContextAsync();
            db.SysAuditLogs.Add(new SysAuditLog
            {
                UserId = userId,
                UserName = userName,
                Action = "LOGOUT",
                EntityName = "SYS_USERS",
                EntityId = userId?.ToString(),
                IpAddress = ipAddress ?? "127.0.0.1",
                Details = $"{userName} 시스템 로그아웃",
                CreatedAt = DateTime.Now
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "로그아웃 감사 로그 기록 실패");
        }
    }

    public IReadOnlyList<DemoAccountCardDto> GetDemoAccounts() =>
    [
        new("admin", "김철수 관리자", "시스템총괄이사", "스마트제조총괄본부", "ROLE_ADMIN", "전체 설비·작업오더 제어 및 시스템 관리 권한"),
        new("kwon_jm", "권진명 팀장", "설비보전팀장", "설비보전기술팀", "ROLE_MAINTENANCE", "설비 점검/보수 오더 승인 및 상태 변경 권한"),
        new("choi_wh", "최원호 반장", "생산1라인직장", "생산운영팀", "ROLE_OPERATOR", "현장 설비 가동 모니터링 및 정비 오더 요청 권한"),
        new("yoon_sy", "윤서연 과장", "품질검사파트장", "스마트품질보증팀", "ROLE_AUDITOR", "센서 텔레메트리 이력 및 감사 로그 열람 권한"),
        new("viewer_guest", "게스트 관람자", "방문객/뷰어", "스마트제조총괄본부", "ROLE_VIEWER", "대시보드 및 설비 현황 읽기 전용 데모 계정")
    ];

    private sealed class UserAuthRow
    {
        public long UserId { get; set; }
        public string LoginId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string? Position { get; set; }
        public string IsActive { get; set; } = "Y";
        public string? DepartmentName { get; set; }
    }

    private sealed class RoleRow
    {
        public string RoleCode { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
    }
}

public sealed class DashboardService(
    IDbConnectionFactory connectionFactory,
    ILogger<DashboardService> logger) : IDashboardService
{
    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

            const string kpiSql = """
                SELECT
                    (SELECT COUNT(*) FROM ASSETS) AS TotalAssets,
                    (SELECT COUNT(*) FROM ASSETS WHERE STATUS = 'RUNNING') AS RunningAssets,
                    (SELECT COUNT(*) FROM ASSETS WHERE STATUS = 'MAINTENANCE') AS MaintenanceAssets,
                    (SELECT COUNT(*) FROM ASSETS WHERE STATUS IN ('FAULT', 'STOPPED')) AS FaultAssets,
                    (SELECT COUNT(*) FROM WORK_ORDERS WHERE STATUS IN ('REQUESTED', 'ASSIGNED', 'IN_PROGRESS')) AS ActiveWorkOrders,
                    (SELECT COUNT(*) FROM WORK_ORDERS WHERE STATUS = 'COMPLETED') AS CompletedWorkOrders,
                    (SELECT COUNT(*) FROM REALTIME_NOTIFICATIONS WHERE IS_READ = 'N') AS UnreadNotifications,
                    (SELECT COUNT(*) FROM SPARE_PARTS WHERE STOCK_QTY <= SAFETY_QTY AND IS_ACTIVE = 'Y') AS LowStockPartsCount
                FROM DUAL
                """;

            var summary = await conn.QueryFirstAsync<DashboardSummaryDto>(kpiSql);

            const string categorySql = """
                SELECT c.CATEGORY_NAME AS CategoryName,
                       COUNT(a.ASSET_ID) AS AssetCount,
                       SUM(CASE WHEN a.STATUS = 'RUNNING' THEN 1 ELSE 0 END) AS RunningCount
                FROM ASSET_CATEGORIES c
                LEFT JOIN ASSETS a ON c.CATEGORY_ID = a.CATEGORY_ID
                WHERE c.IS_ACTIVE = 'Y'
                GROUP BY c.CATEGORY_ID, c.CATEGORY_NAME
                ORDER BY c.CATEGORY_ID
                """;
            summary.CategoryBreakdown = (await conn.QueryAsync<CategoryCountDto>(categorySql)).ToList();

            const string recentAssetsSql = """
                SELECT a.ASSET_ID AS AssetId,
                       a.ASSET_CODE AS AssetCode,
                       a.ASSET_NAME AS AssetName,
                       a.CATEGORY_ID AS CategoryId,
                       c.CATEGORY_NAME AS CategoryName,
                       a.MODEL_NAME AS ModelName,
                       a.MANUFACTURER AS Manufacturer,
                       a.SERIAL_NUMBER AS SerialNumber,
                       a.LOCATION AS Location,
                       a.PURCHASE_DATE AS PurchaseDate,
                       a.PURCHASE_COST AS PurchaseCost,
                       a.STATUS AS Status,
                       a.MANAGER_USER_ID AS ManagerUserId,
                       u.USER_NAME AS ManagerName,
                       a.DESCRIPTION AS Description,
                       a.CREATED_AT AS CreatedAt
                FROM ASSETS a
                INNER JOIN ASSET_CATEGORIES c ON a.CATEGORY_ID = c.CATEGORY_ID
                LEFT JOIN SYS_USERS u ON a.MANAGER_USER_ID = u.USER_ID
                ORDER BY a.ASSET_ID
                FETCH FIRST 8 ROWS ONLY
                """;
            summary.RecentAssets = (await conn.QueryAsync<AssetListItemDto>(recentAssetsSql)).ToList();

            const string activeWoSql = """
                SELECT w.WORK_ORDER_ID AS WorkOrderId,
                       w.WORK_ORDER_NO AS WorkOrderNo,
                       w.ASSET_ID AS AssetId,
                       a.ASSET_CODE AS AssetCode,
                       a.ASSET_NAME AS AssetName,
                       w.ORDER_TYPE AS OrderType,
                       w.PRIORITY AS Priority,
                       w.TITLE AS Title,
                       w.STATUS AS Status,
                       w.REQUESTED_BY AS RequestedBy,
                       req.USER_NAME AS RequestedByName,
                       w.ASSIGNED_TO AS AssignedTo,
                       asg.USER_NAME AS AssignedToName,
                       w.SCHEDULED_START AS ScheduledStart,
                       w.SCHEDULED_END AS ScheduledEnd,
                       w.TOTAL_COST AS TotalCost,
                       w.CREATED_AT AS CreatedAt
                FROM WORK_ORDERS w
                INNER JOIN ASSETS a ON w.ASSET_ID = a.ASSET_ID
                INNER JOIN SYS_USERS req ON w.REQUESTED_BY = req.USER_ID
                LEFT JOIN SYS_USERS asg ON w.ASSIGNED_TO = asg.USER_ID
                ORDER BY CASE w.STATUS WHEN 'IN_PROGRESS' THEN 1 WHEN 'ASSIGNED' THEN 2 WHEN 'REQUESTED' THEN 3 ELSE 4 END,
                         w.WORK_ORDER_ID DESC
                FETCH FIRST 6 ROWS ONLY
                """;
            summary.ActiveWorkOrderList = (await conn.QueryAsync<WorkOrderListItemDto>(activeWoSql)).ToList();

            const string notifSql = """
                SELECT NOTIFICATION_ID AS NotificationId,
                       NOTIFICATION_TYPE AS NotificationType,
                       TITLE AS Title,
                       MESSAGE AS Message,
                       TARGET_URL AS TargetUrl,
                       IS_READ AS IsRead,
                       CREATED_AT AS CreatedAt
                FROM REALTIME_NOTIFICATIONS
                ORDER BY CREATED_AT DESC
                FETCH FIRST 6 ROWS ONLY
                """;
            summary.RecentNotifications = (await conn.QueryAsync<NotificationItemDto>(notifSql)).ToList();

            return summary;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "대시보드 집계 데이터 조회 중 오류 발생");
            throw;
        }
    }

    public async Task<IReadOnlyList<AuditLogItemDto>> GetRecentAuditLogsAsync(int count = 30, CancellationToken cancellationToken = default)
    {
        using var conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        const string sql = """
            SELECT LOG_ID AS LogId,
                   USER_ID AS UserId,
                   USER_NAME AS UserName,
                   ACTION AS Action,
                   ENTITY_NAME AS EntityName,
                   ENTITY_ID AS EntityId,
                   IP_ADDRESS AS IpAddress,
                   DETAILS AS Details,
                   CREATED_AT AS CreatedAt
            FROM SYS_AUDIT_LOGS
            ORDER BY LOG_ID DESC
            FETCH FIRST :Count ROWS ONLY
            """;
        var rows = await conn.QueryAsync<AuditLogItemDto>(sql, new { Count = count });
        return rows.ToList();
    }
}

public sealed class AssetService(
    IDbConnectionFactory connectionFactory,
    IDbContextFactory<AppDbContext> dbContextFactory,
    ILogger<AssetService> logger) : IAssetService
{
    public async Task<IReadOnlyList<AssetListItemDto>> GetAssetsAsync(
        string? searchKeyword = null,
        long? categoryId = null,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        using var conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var sql = new StringBuilder("""
            SELECT a.ASSET_ID AS AssetId,
                   a.ASSET_CODE AS AssetCode,
                   a.ASSET_NAME AS AssetName,
                   a.CATEGORY_ID AS CategoryId,
                   c.CATEGORY_NAME AS CategoryName,
                   a.MODEL_NAME AS ModelName,
                   a.MANUFACTURER AS Manufacturer,
                   a.SERIAL_NUMBER AS SerialNumber,
                   a.LOCATION AS Location,
                   a.PURCHASE_DATE AS PurchaseDate,
                   a.PURCHASE_COST AS PurchaseCost,
                   a.STATUS AS Status,
                   a.MANAGER_USER_ID AS ManagerUserId,
                   u.USER_NAME AS ManagerName,
                   a.DESCRIPTION AS Description,
                   a.CREATED_AT AS CreatedAt
            FROM ASSETS a
            INNER JOIN ASSET_CATEGORIES c ON a.CATEGORY_ID = c.CATEGORY_ID
            LEFT JOIN SYS_USERS u ON a.MANAGER_USER_ID = u.USER_ID
            WHERE 1 = 1
            """);

        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(searchKeyword))
        {
            sql.Append(" AND (UPPER(a.ASSET_CODE) LIKE :Keyword OR UPPER(a.ASSET_NAME) LIKE :Keyword OR UPPER(a.LOCATION) LIKE :Keyword)");
            parameters.Add("Keyword", $"%{searchKeyword.Trim().ToUpperInvariant()}%");
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            sql.Append(" AND a.CATEGORY_ID = :CategoryId");
            parameters.Add("CategoryId", categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            sql.Append(" AND a.STATUS = :Status");
            parameters.Add("Status", status);
        }

        sql.Append(" ORDER BY a.ASSET_ID DESC");

        var list = await conn.QueryAsync<AssetListItemDto>(sql.ToString(), parameters);
        return list.ToList();
    }

    public async Task<IReadOnlyList<AssetCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        using var conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        const string sql = """
            SELECT CATEGORY_ID AS CategoryId,
                   CATEGORY_CODE AS CategoryCode,
                   CATEGORY_NAME AS CategoryName,
                   DESCRIPTION AS Description
            FROM ASSET_CATEGORIES
            WHERE IS_ACTIVE = 'Y'
            ORDER BY CATEGORY_ID
            """;
        var rows = await conn.QueryAsync<AssetCategoryDto>(sql);
        return rows.ToList();
    }

    public async Task<IReadOnlyList<UserLookupDto>> GetUsersLookupAsync(CancellationToken cancellationToken = default)
    {
        using var conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        const string sql = """
            SELECT USER_ID AS UserId,
                   LOGIN_ID AS LoginId,
                   USER_NAME AS UserName,
                   POSITION AS Position
            FROM SYS_USERS
            WHERE IS_ACTIVE = 'Y'
            ORDER BY USER_ID
            """;
        var rows = await conn.QueryAsync<UserLookupDto>(sql);
        return rows.ToList();
    }

    public async Task<long> SaveAssetAsync(AssetUpsertDto dto, string actorUserName, long? actorUserId)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync();

        if (dto.AssetId is > 0)
        {
            var entity = await db.Assets.FirstOrDefaultAsync(a => a.AssetId == dto.AssetId.Value)
                ?? throw new InvalidOperationException($"설비 ID({dto.AssetId})를 찾을 수 없습니다.");

            entity.AssetCode = dto.AssetCode.Trim();
            entity.AssetName = dto.AssetName.Trim();
            entity.CategoryId = dto.CategoryId;
            entity.ModelName = dto.ModelName?.Trim();
            entity.Manufacturer = dto.Manufacturer?.Trim();
            entity.SerialNumber = dto.SerialNumber?.Trim();
            entity.Location = dto.Location.Trim();
            entity.PurchaseDate = dto.PurchaseDate;
            entity.PurchaseCost = dto.PurchaseCost;
            entity.Status = dto.Status;
            entity.ManagerUserId = dto.ManagerUserId;
            entity.Description = dto.Description?.Trim();
            entity.UpdatedAt = DateTime.Now;

            db.SysAuditLogs.Add(new SysAuditLog
            {
                UserId = actorUserId,
                UserName = actorUserName,
                Action = "UPDATE",
                EntityName = "ASSETS",
                EntityId = entity.AssetCode,
                IpAddress = "127.0.0.1",
                Details = $"설비 [{entity.AssetCode}] {entity.AssetName} 정보 수정 (상태: {entity.Status})",
                CreatedAt = DateTime.Now
            });

            await db.SaveChangesAsync();
            logger.LogInformation("설비 수정 완료: {AssetCode} by {Actor}", entity.AssetCode, actorUserName);
            return entity.AssetId;
        }
        else
        {
            var entity = new Asset
            {
                AssetCode = dto.AssetCode.Trim(),
                AssetName = dto.AssetName.Trim(),
                CategoryId = dto.CategoryId,
                ModelName = dto.ModelName?.Trim(),
                Manufacturer = dto.Manufacturer?.Trim(),
                SerialNumber = dto.SerialNumber?.Trim(),
                Location = dto.Location.Trim(),
                PurchaseDate = dto.PurchaseDate,
                PurchaseCost = dto.PurchaseCost,
                Status = dto.Status,
                ManagerUserId = dto.ManagerUserId,
                Description = dto.Description?.Trim(),
                CreatedAt = DateTime.Now
            };

            db.Assets.Add(entity);
            db.SysAuditLogs.Add(new SysAuditLog
            {
                UserId = actorUserId,
                UserName = actorUserName,
                Action = "CREATE",
                EntityName = "ASSETS",
                EntityId = entity.AssetCode,
                IpAddress = "127.0.0.1",
                Details = $"신규 설비 [{entity.AssetCode}] {entity.AssetName} 등록",
                CreatedAt = DateTime.Now
            });

            await db.SaveChangesAsync();
            logger.LogInformation("신규 설비 등록 완료: {AssetCode} (ID: {AssetId})", entity.AssetCode, entity.AssetId);
            return entity.AssetId;
        }
    }

    public async Task DeleteAssetAsync(long assetId, string actorUserName, long? actorUserId)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync();
        var entity = await db.Assets.FirstOrDefaultAsync(a => a.AssetId == assetId)
            ?? throw new InvalidOperationException($"설비 ID({assetId})를 찾을 수 없습니다.");

        var hasWorkOrders = await db.WorkOrders.AnyAsync(w => w.AssetId == assetId);
        if (hasWorkOrders)
        {
            throw new InvalidOperationException("해당 설비에 연결된 작업 오더 이력이 존재하여 삭제할 수 없습니다. 상태를 '대기/정지(STOPPED)'로 변경해 주세요.");
        }

        var hasTelemetries = await db.SensorTelemetries.Where(t => t.AssetId == assetId).ToListAsync();
        if (hasTelemetries.Count > 0)
        {
            db.SensorTelemetries.RemoveRange(hasTelemetries);
        }

        db.Assets.Remove(entity);
        db.SysAuditLogs.Add(new SysAuditLog
        {
            UserId = actorUserId,
            UserName = actorUserName,
            Action = "DELETE",
            EntityName = "ASSETS",
            EntityId = entity.AssetCode,
            IpAddress = "127.0.0.1",
            Details = $"설비 [{entity.AssetCode}] {entity.AssetName} 삭제 처리",
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync();
        logger.LogInformation("설비 삭제 완료: {AssetCode} by {Actor}", entity.AssetCode, actorUserName);
    }
}

public sealed class WorkOrderService(
    IDbConnectionFactory connectionFactory,
    IDbContextFactory<AppDbContext> dbContextFactory,
    ILogger<WorkOrderService> logger) : IWorkOrderService
{
    public async Task<IReadOnlyList<WorkOrderListItemDto>> GetWorkOrdersAsync(
        string? statusFilter = null,
        string? priorityFilter = null,
        CancellationToken cancellationToken = default)
    {
        using var conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var sql = new StringBuilder("""
            SELECT w.WORK_ORDER_ID AS WorkOrderId,
                   w.WORK_ORDER_NO AS WorkOrderNo,
                   w.ASSET_ID AS AssetId,
                   a.ASSET_CODE AS AssetCode,
                   a.ASSET_NAME AS AssetName,
                   w.ORDER_TYPE AS OrderType,
                   w.PRIORITY AS Priority,
                   w.TITLE AS Title,
                   DBMS_LOB.SUBSTR(w.DESCRIPTION, 1000, 1) AS Description,
                   w.STATUS AS Status,
                   w.REQUESTED_BY AS RequestedBy,
                   req.USER_NAME AS RequestedByName,
                   w.ASSIGNED_TO AS AssignedTo,
                   asg.USER_NAME AS AssignedToName,
                   w.SCHEDULED_START AS ScheduledStart,
                   w.SCHEDULED_END AS ScheduledEnd,
                   w.LABOR_HOURS AS LaborHours,
                   w.TOTAL_COST AS TotalCost,
                   w.COMPLETION_NOTES AS CompletionNotes,
                   w.CREATED_AT AS CreatedAt
            FROM WORK_ORDERS w
            INNER JOIN ASSETS a ON w.ASSET_ID = a.ASSET_ID
            INNER JOIN SYS_USERS req ON w.REQUESTED_BY = req.USER_ID
            LEFT JOIN SYS_USERS asg ON w.ASSIGNED_TO = asg.USER_ID
            WHERE 1 = 1
            """);

        var parameters = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(statusFilter))
        {
            sql.Append(" AND w.STATUS = :Status");
            parameters.Add("Status", statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(priorityFilter))
        {
            sql.Append(" AND w.PRIORITY = :Priority");
            parameters.Add("Priority", priorityFilter);
        }

        sql.Append(" ORDER BY w.WORK_ORDER_ID DESC");

        var list = await conn.QueryAsync<WorkOrderListItemDto>(sql.ToString(), parameters);
        return list.ToList();
    }

    public async Task<IReadOnlyList<SparePartDto>> GetSparePartsAsync(CancellationToken cancellationToken = default)
    {
        using var conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        const string sql = """
            SELECT PART_ID AS PartId,
                   PART_CODE AS PartCode,
                   PART_NAME AS PartName,
                   SPECIFICATION AS Specification,
                   UNIT AS Unit,
                   UNIT_PRICE AS UnitPrice,
                   STOCK_QTY AS StockQty,
                   SAFETY_QTY AS SafetyQty,
                   STORAGE_LOCATION AS StorageLocation
            FROM SPARE_PARTS
            WHERE IS_ACTIVE = 'Y'
            ORDER BY PART_ID
            """;
        var rows = await conn.QueryAsync<SparePartDto>(sql);
        return rows.ToList();
    }

    public async Task<long> SaveWorkOrderAsync(WorkOrderUpsertDto dto, string actorUserName, long? actorUserId)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync();

        if (dto.WorkOrderId is > 0)
        {
            var entity = await db.WorkOrders.FirstOrDefaultAsync(w => w.WorkOrderId == dto.WorkOrderId.Value)
                ?? throw new InvalidOperationException("작업 오더를 찾을 수 없습니다.");

            entity.AssetId = dto.AssetId;
            entity.OrderType = dto.OrderType;
            entity.Priority = dto.Priority;
            entity.Title = dto.Title.Trim();
            entity.Description = dto.Description?.Trim();
            entity.Status = dto.Status;
            entity.AssignedTo = dto.AssignedTo;
            entity.ScheduledStart = dto.ScheduledStart;
            entity.ScheduledEnd = dto.ScheduledEnd;
            entity.LaborHours = dto.LaborHours;
            entity.TotalCost = dto.TotalCost;
            entity.CompletionNotes = dto.CompletionNotes?.Trim();
            entity.UpdatedAt = DateTime.Now;

            db.SysAuditLogs.Add(new SysAuditLog
            {
                UserId = actorUserId,
                UserName = actorUserName,
                Action = "UPDATE",
                EntityName = "WORK_ORDERS",
                EntityId = entity.WorkOrderNo,
                IpAddress = "127.0.0.1",
                Details = $"작업 오더 [{entity.WorkOrderNo}] 수정 (상태: {entity.Status})",
                CreatedAt = DateTime.Now
            });

            await db.SaveChangesAsync();
            return entity.WorkOrderId;
        }
        else
        {
            var nextNo = string.IsNullOrWhiteSpace(dto.WorkOrderNo)
                ? $"WO-{DateTime.Now:yyyy-MMdd}-{Random.Shared.Next(100, 999)}"
                : dto.WorkOrderNo.Trim();

            var entity = new WorkOrder
            {
                WorkOrderNo = nextNo,
                AssetId = dto.AssetId,
                OrderType = dto.OrderType,
                Priority = dto.Priority,
                Title = dto.Title.Trim(),
                Description = dto.Description?.Trim(),
                Status = dto.Status,
                RequestedBy = actorUserId ?? dto.RequestedBy,
                AssignedTo = dto.AssignedTo,
                ScheduledStart = dto.ScheduledStart,
                ScheduledEnd = dto.ScheduledEnd,
                LaborHours = dto.LaborHours,
                TotalCost = dto.TotalCost,
                CompletionNotes = dto.CompletionNotes?.Trim(),
                CreatedAt = DateTime.Now
            };

            db.WorkOrders.Add(entity);
            db.SysAuditLogs.Add(new SysAuditLog
            {
                UserId = actorUserId,
                UserName = actorUserName,
                Action = "CREATE",
                EntityName = "WORK_ORDERS",
                EntityId = entity.WorkOrderNo,
                IpAddress = "127.0.0.1",
                Details = $"신규 작업 오더 [{entity.WorkOrderNo}] {entity.Title} 발행",
                CreatedAt = DateTime.Now
            });

            await db.SaveChangesAsync();
            logger.LogInformation("신규 작업 오더 생성: {WorkOrderNo} by {Actor}", entity.WorkOrderNo, actorUserName);
            return entity.WorkOrderId;
        }
    }

    public async Task UpdateWorkOrderStatusAsync(
        long workOrderId,
        string newStatus,
        string? completionNotes,
        string actorUserName,
        long? actorUserId)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync();
        var entity = await db.WorkOrders.FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId)
            ?? throw new InvalidOperationException("작업 오더를 찾을 수 없습니다.");

        entity.Status = newStatus;
        if (newStatus == "IN_PROGRESS" && entity.ActualStart is null)
        {
            entity.ActualStart = DateTime.Now;
        }
        else if (newStatus == "COMPLETED")
        {
            entity.ActualEnd = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(completionNotes))
            {
                entity.CompletionNotes = completionNotes.Trim();
            }
        }
        entity.UpdatedAt = DateTime.Now;

        db.SysAuditLogs.Add(new SysAuditLog
        {
            UserId = actorUserId,
            UserName = actorUserName,
            Action = "UPDATE",
            EntityName = "WORK_ORDERS",
            EntityId = entity.WorkOrderNo,
            IpAddress = "127.0.0.1",
            Details = $"작업 오더 [{entity.WorkOrderNo}] 상태 변경 -> {newStatus}",
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync();
    }
}

public sealed class TelemetryService(
    IDbConnectionFactory connectionFactory,
    IDbContextFactory<AppDbContext> dbContextFactory,
    ILogger<TelemetryService> logger) : ITelemetryService
{
    public async Task<IReadOnlyList<TelemetryItemDto>> GetRecentTelemetriesAsync(int limit = 40, CancellationToken cancellationToken = default)
    {
        using var conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        const string sql = """
            SELECT t.TELEMETRY_ID AS TelemetryId,
                   t.ASSET_ID AS AssetId,
                   a.ASSET_CODE AS AssetCode,
                   a.ASSET_NAME AS AssetName,
                   t.SENSOR_TYPE AS SensorType,
                   t.METRIC_VALUE AS MetricValue,
                   t.UNIT AS Unit,
                   t.WARNING_THRESHOLD AS WarningThreshold,
                   t.CRITICAL_THRESHOLD AS CriticalThreshold,
                   t.STATUS AS Status,
                   t.RECORDED_AT AS RecordedAt
            FROM SENSOR_TELEMETRIES t
            INNER JOIN ASSETS a ON t.ASSET_ID = a.ASSET_ID
            ORDER BY t.TELEMETRY_ID DESC
            FETCH FIRST :Limit ROWS ONLY
            """;
        var rows = await conn.QueryAsync<TelemetryItemDto>(sql, new { Limit = limit });
        return rows.ToList();
    }

    public async Task<IReadOnlyList<NotificationItemDto>> GetRecentNotificationsAsync(int limit = 20, CancellationToken cancellationToken = default)
    {
        using var conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        const string sql = """
            SELECT NOTIFICATION_ID AS NotificationId,
                   NOTIFICATION_TYPE AS NotificationType,
                   TITLE AS Title,
                   MESSAGE AS Message,
                   TARGET_URL AS TargetUrl,
                   IS_READ AS IsRead,
                   CREATED_AT AS CreatedAt
            FROM REALTIME_NOTIFICATIONS
            ORDER BY NOTIFICATION_ID DESC
            FETCH FIRST :Limit ROWS ONLY
            """;
        var rows = await conn.QueryAsync<NotificationItemDto>(sql, new { Limit = limit });
        return rows.ToList();
    }

    public async Task<(TelemetryItemDto Telemetry, NotificationItemDto? AlertNotification)> RecordSimulatedTelemetryAsync(
        long assetId,
        string sensorType,
        decimal metricValue,
        string actorUserName,
        long? actorUserId)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync();
        var asset = await db.Assets.FirstOrDefaultAsync(a => a.AssetId == assetId)
            ?? throw new InvalidOperationException("설비 정보를 찾을 수 없습니다.");

        var (unit, warn, crit) = sensorType switch
        {
            "TEMPERATURE" => ("°C", 65.0m, 75.0m),
            "VIBRATION" => ("mm/s", 3.5m, 5.0m),
            "PRESSURE" => ("bar", 7.5m, 9.0m),
            "CURRENT" => ("A", 42.0m, 50.0m),
            _ => ("RPM", 8500m, 10000m)
        };

        var status = metricValue >= crit ? "CRITICAL"
                   : metricValue >= warn ? "WARNING"
                   : "NORMAL";

        var telemetry = new SensorTelemetry
        {
            AssetId = assetId,
            SensorType = sensorType,
            MetricValue = Math.Round(metricValue, 2),
            Unit = unit,
            WarningThreshold = warn,
            CriticalThreshold = crit,
            Status = status,
            RecordedAt = DateTime.Now
        };

        db.SensorTelemetries.Add(telemetry);

        RealtimeNotification? alertEntity = null;
        if (status is "CRITICAL" or "WARNING")
        {
            alertEntity = new RealtimeNotification
            {
                UserId = actorUserId,
                NotificationType = status == "CRITICAL" ? "ALERT" : "WARNING",
                Title = $"[{status}] {asset.AssetName} {sensorType} 임계치 초과 감지",
                Message = $"설비({asset.AssetCode}) 실시간 측정값 {telemetry.MetricValue}{unit} (임계치: {warn}/{crit}{unit}) — 즉각 점검이 필요합니다.",
                TargetUrl = "/telemetry",
                IsRead = "N",
                CreatedAt = DateTime.Now
            };
            db.RealtimeNotifications.Add(alertEntity);
        }

        await db.SaveChangesAsync();
        logger.LogInformation("센서 텔레메트리 기록: {AssetCode} {SensorType}={Value}{Unit} ({Status})",
            asset.AssetCode, sensorType, telemetry.MetricValue, unit, status);

        var telemetryDto = new TelemetryItemDto
        {
            TelemetryId = telemetry.TelemetryId,
            AssetId = asset.AssetId,
            AssetCode = asset.AssetCode,
            AssetName = asset.AssetName,
            SensorType = telemetry.SensorType,
            MetricValue = telemetry.MetricValue,
            Unit = telemetry.Unit,
            WarningThreshold = telemetry.WarningThreshold,
            CriticalThreshold = telemetry.CriticalThreshold,
            Status = telemetry.Status,
            RecordedAt = telemetry.RecordedAt
        };

        NotificationItemDto? notifDto = alertEntity is null ? null : new NotificationItemDto
        {
            NotificationId = alertEntity.NotificationId,
            NotificationType = alertEntity.NotificationType,
            Title = alertEntity.Title,
            Message = alertEntity.Message,
            TargetUrl = alertEntity.TargetUrl,
            IsRead = alertEntity.IsRead,
            CreatedAt = alertEntity.CreatedAt
        };

        return (telemetryDto, notifDto);
    }

    public async Task MarkNotificationReadAsync(long notificationId)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync();
        var notif = await db.RealtimeNotifications.FirstOrDefaultAsync(n => n.NotificationId == notificationId);
        if (notif is not null && notif.IsRead != "Y")
        {
            notif.IsRead = "Y";
            notif.ReadAt = DateTime.Now;
            await db.SaveChangesAsync();
        }
    }
}
