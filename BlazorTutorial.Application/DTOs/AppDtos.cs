namespace BlazorTutorial.Application.DTOs;

public class UserSessionDto
{
    public long UserId { get; set; }
    public string LoginId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string? Position { get; set; }
    public List<string> Roles { get; set; } = [];
    public List<string> RoleNames { get; set; } = [];
}

public record DemoAccountCardDto(
    string LoginId,
    string UserName,
    string Position,
    string DepartmentName,
    string RoleBadge,
    string Description
);

public class DashboardSummaryDto
{
    public int TotalAssets { get; set; }
    public int RunningAssets { get; set; }
    public int MaintenanceAssets { get; set; }
    public int FaultAssets { get; set; }
    public int ActiveWorkOrders { get; set; }
    public int CompletedWorkOrders { get; set; }
    public int UnreadNotifications { get; set; }
    public int LowStockPartsCount { get; set; }
    public List<CategoryCountDto> CategoryBreakdown { get; set; } = [];
    public List<AssetListItemDto> RecentAssets { get; set; } = [];
    public List<WorkOrderListItemDto> ActiveWorkOrderList { get; set; } = [];
    public List<NotificationItemDto> RecentNotifications { get; set; } = [];
}

public class CategoryCountDto
{
    public string CategoryName { get; set; } = string.Empty;
    public int AssetCount { get; set; }
    public int RunningCount { get; set; }
}

public class AssetListItemDto
{
    public long AssetId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public long CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? ModelName { get; set; }
    public string? Manufacturer { get; set; }
    public string? SerialNumber { get; set; }
    public string Location { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; }
    public decimal PurchaseCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public long? ManagerUserId { get; set; }
    public string? ManagerName { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AssetUpsertDto
{
    public long? AssetId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public long CategoryId { get; set; } = 1;
    public string? ModelName { get; set; }
    public string? Manufacturer { get; set; }
    public string? SerialNumber { get; set; }
    public string Location { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; } = DateTime.Today;
    public decimal PurchaseCost { get; set; }
    public string Status { get; set; } = "RUNNING";
    public long? ManagerUserId { get; set; }
    public string? Description { get; set; }
}

public class AssetCategoryDto
{
    public long CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class WorkOrderListItemDto
{
    public long WorkOrderId { get; set; }
    public string WorkOrderNo { get; set; } = string.Empty;
    public long AssetId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string OrderType { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public long RequestedBy { get; set; }
    public string RequestedByName { get; set; } = string.Empty;
    public long? AssignedTo { get; set; }
    public string? AssignedToName { get; set; }
    public DateTime? ScheduledStart { get; set; }
    public DateTime? ScheduledEnd { get; set; }
    public decimal? LaborHours { get; set; }
    public decimal TotalCost { get; set; }
    public string? CompletionNotes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class WorkOrderUpsertDto
{
    public long? WorkOrderId { get; set; }
    public string WorkOrderNo { get; set; } = string.Empty;
    public long AssetId { get; set; }
    public string OrderType { get; set; } = "PREVENTIVE";
    public string Priority { get; set; } = "MEDIUM";
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "REQUESTED";
    public long RequestedBy { get; set; } = 1;
    public long? AssignedTo { get; set; }
    public DateTime? ScheduledStart { get; set; } = DateTime.Today;
    public DateTime? ScheduledEnd { get; set; } = DateTime.Today.AddDays(3);
    public decimal? LaborHours { get; set; }
    public decimal TotalCost { get; set; }
    public string? CompletionNotes { get; set; }
}

public class SparePartDto
{
    public long PartId { get; set; }
    public string PartCode { get; set; } = string.Empty;
    public string PartName { get; set; } = string.Empty;
    public string? Specification { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int StockQty { get; set; }
    public int SafetyQty { get; set; }
    public string? StorageLocation { get; set; }
    public bool IsLowStock => StockQty <= SafetyQty;
}

public class TelemetryItemDto
{
    public long TelemetryId { get; set; }
    public long AssetId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string SensorType { get; set; } = string.Empty;
    public decimal MetricValue { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal? WarningThreshold { get; set; }
    public decimal? CriticalThreshold { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; }
}

public class NotificationItemDto
{
    public long NotificationId { get; set; }
    public string NotificationType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? TargetUrl { get; set; }
    public string IsRead { get; set; } = "N";
    public DateTime CreatedAt { get; set; }
}

public class AuditLogItemDto
{
    public long LogId { get; set; }
    public long? UserId { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? IpAddress { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserLookupDto
{
    public long UserId { get; set; }
    public string LoginId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? Position { get; set; }
}
