using System.Data;
using BlazorTutorial.Application.DTOs;

namespace BlazorTutorial.Application.Interfaces;

/// <summary>
/// Dapper 쿼리를 위한 격리된 DB Connection 팩토리 인터페이스.
/// Blazor Server Circuit 간 멀티스레딩 충돌을 방지하기 위해 매 호출 시 새로운 연결을 생성합니다.
/// </summary>
public interface IDbConnectionFactory
{
    Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task<(bool Success, string Message, UserSessionDto? User)> AuthenticateAsync(string loginId, string password, string? ipAddress = null);
    Task LogLogoutAsync(long? userId, string? userName, string? ipAddress = null);
    IReadOnlyList<DemoAccountCardDto> GetDemoAccounts();
}

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditLogItemDto>> GetRecentAuditLogsAsync(int count = 30, CancellationToken cancellationToken = default);
}

public interface IAssetService
{
    Task<IReadOnlyList<AssetListItemDto>> GetAssetsAsync(string? searchKeyword = null, long? categoryId = null, string? status = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserLookupDto>> GetUsersLookupAsync(CancellationToken cancellationToken = default);
    Task<long> SaveAssetAsync(AssetUpsertDto dto, string actorUserName, long? actorUserId);
    Task DeleteAssetAsync(long assetId, string actorUserName, long? actorUserId);
}

public interface IWorkOrderService
{
    Task<IReadOnlyList<WorkOrderListItemDto>> GetWorkOrdersAsync(string? statusFilter = null, string? priorityFilter = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SparePartDto>> GetSparePartsAsync(CancellationToken cancellationToken = default);
    Task<long> SaveWorkOrderAsync(WorkOrderUpsertDto dto, string actorUserName, long? actorUserId);
    Task UpdateWorkOrderStatusAsync(long workOrderId, string newStatus, string? completionNotes, string actorUserName, long? actorUserId);
}

public interface ITelemetryService
{
    Task<IReadOnlyList<TelemetryItemDto>> GetRecentTelemetriesAsync(int limit = 40, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationItemDto>> GetRecentNotificationsAsync(int limit = 20, CancellationToken cancellationToken = default);
    Task<(TelemetryItemDto Telemetry, NotificationItemDto? AlertNotification)> RecordSimulatedTelemetryAsync(
        long assetId,
        string sensorType,
        decimal metricValue,
        string actorUserName,
        long? actorUserId);
    Task MarkNotificationReadAsync(long notificationId);
}
