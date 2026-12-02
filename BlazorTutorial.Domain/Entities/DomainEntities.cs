namespace BlazorTutorial.Domain.Entities;

public class SysUser
{
    public long UserId { get; set; }
    public string LoginId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public long? DeptId { get; set; }
    public string? Position { get; set; }
    public string IsActive { get; set; } = "Y";
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class SysRole
{
    public long RoleId { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class SysUserRole
{
    public long UserId { get; set; }
    public long RoleId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.Now;
}

public class SysDepartment
{
    public long DeptId { get; set; }
    public string DeptCode { get; set; } = string.Empty;
    public string DeptName { get; set; } = string.Empty;
    public long? ParentDeptId { get; set; }
    public int SortOrder { get; set; }
    public string IsActive { get; set; } = "Y";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class AssetCategory
{
    public long CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string IsActive { get; set; } = "Y";
}

public class Asset
{
    public long AssetId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public long CategoryId { get; set; }
    public string? ModelName { get; set; }
    public string? Manufacturer { get; set; }
    public string? SerialNumber { get; set; }
    public string Location { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; } = DateTime.Today;
    public decimal PurchaseCost { get; set; }
    public string Status { get; set; } = "RUNNING";
    public long? ManagerUserId { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
}

public class WorkOrder
{
    public long WorkOrderId { get; set; }
    public string WorkOrderNo { get; set; } = string.Empty;
    public long AssetId { get; set; }
    public string OrderType { get; set; } = "PREVENTIVE";
    public string Priority { get; set; } = "MEDIUM";
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "REQUESTED";
    public long RequestedBy { get; set; }
    public long? AssignedTo { get; set; }
    public DateTime? ScheduledStart { get; set; }
    public DateTime? ScheduledEnd { get; set; }
    public DateTime? ActualStart { get; set; }
    public DateTime? ActualEnd { get; set; }
    public decimal? LaborHours { get; set; }
    public decimal TotalCost { get; set; }
    public string? CompletionNotes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
}

public class SparePart
{
    public long PartId { get; set; }
    public string PartCode { get; set; } = string.Empty;
    public string PartName { get; set; } = string.Empty;
    public string? Specification { get; set; }
    public string Unit { get; set; } = "EA";
    public decimal UnitPrice { get; set; }
    public int StockQty { get; set; }
    public int SafetyQty { get; set; }
    public string? StorageLocation { get; set; }
    public string IsActive { get; set; } = "Y";
}

public class SensorTelemetry
{
    public long TelemetryId { get; set; }
    public long AssetId { get; set; }
    public string SensorType { get; set; } = "TEMPERATURE";
    public decimal MetricValue { get; set; }
    public string Unit { get; set; } = "°C";
    public decimal? WarningThreshold { get; set; }
    public decimal? CriticalThreshold { get; set; }
    public string Status { get; set; } = "NORMAL";
    public DateTime RecordedAt { get; set; } = DateTime.Now;
}

public class RealtimeNotification
{
    public long NotificationId { get; set; }
    public long? UserId { get; set; }
    public string NotificationType { get; set; } = "INFO";
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? TargetUrl { get; set; }
    public string IsRead { get; set; } = "N";
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class SysAuditLog
{
    public long LogId { get; set; }
    public long? UserId { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? IpAddress { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class SysCode
{
    public string GroupCode { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string CodeName { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public string? ExtraValue1 { get; set; }
    public string? ExtraValue2 { get; set; }
    public string IsActive { get; set; } = "Y";
}
