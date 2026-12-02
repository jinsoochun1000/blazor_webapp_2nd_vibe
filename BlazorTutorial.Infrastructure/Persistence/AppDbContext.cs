using BlazorTutorial.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BlazorTutorial.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<SysUser> SysUsers => Set<SysUser>();
    public DbSet<SysRole> SysRoles => Set<SysRole>();
    public DbSet<SysUserRole> SysUserRoles => Set<SysUserRole>();
    public DbSet<SysDepartment> SysDepartments => Set<SysDepartment>();
    public DbSet<AssetCategory> AssetCategories => Set<AssetCategory>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<SparePart> SpareParts => Set<SparePart>();
    public DbSet<SensorTelemetry> SensorTelemetries => Set<SensorTelemetry>();
    public DbSet<RealtimeNotification> RealtimeNotifications => Set<RealtimeNotification>();
    public DbSet<SysAuditLog> SysAuditLogs => Set<SysAuditLog>();
    public DbSet<SysCode> SysCodes => Set<SysCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<SysUser>(entity =>
        {
            entity.ToTable("SYS_USERS");
            entity.HasKey(e => e.UserId);
            entity.Property(e => e.UserId).HasColumnName("USER_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.LoginId).HasColumnName("LOGIN_ID").HasMaxLength(50).IsRequired();
            entity.Property(e => e.UserName).HasColumnName("USER_NAME").HasMaxLength(50).IsRequired();
            entity.Property(e => e.Email).HasColumnName("EMAIL").HasMaxLength(100).IsRequired();
            entity.Property(e => e.PhoneNumber).HasColumnName("PHONE_NUMBER").HasMaxLength(30);
            entity.Property(e => e.PasswordHash).HasColumnName("PASSWORD_HASH").HasMaxLength(256).IsRequired();
            entity.Property(e => e.DeptId).HasColumnName("DEPT_ID");
            entity.Property(e => e.Position).HasColumnName("POSITION").HasMaxLength(50);
            entity.Property(e => e.IsActive).HasColumnName("IS_ACTIVE").HasMaxLength(1).IsRequired();
            entity.Property(e => e.LastLoginAt).HasColumnName("LAST_LOGIN_AT");
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
        });

        modelBuilder.Entity<SysRole>(entity =>
        {
            entity.ToTable("SYS_ROLES");
            entity.HasKey(e => e.RoleId);
            entity.Property(e => e.RoleId).HasColumnName("ROLE_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.RoleCode).HasColumnName("ROLE_CODE").HasMaxLength(50).IsRequired();
            entity.Property(e => e.RoleName).HasColumnName("ROLE_NAME").HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasColumnName("DESCRIPTION").HasMaxLength(255);
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
        });

        modelBuilder.Entity<SysUserRole>(entity =>
        {
            entity.ToTable("SYS_USER_ROLES");
            entity.HasKey(e => new { e.UserId, e.RoleId });
            entity.Property(e => e.UserId).HasColumnName("USER_ID");
            entity.Property(e => e.RoleId).HasColumnName("ROLE_ID");
            entity.Property(e => e.AssignedAt).HasColumnName("ASSIGNED_AT");
        });

        modelBuilder.Entity<SysDepartment>(entity =>
        {
            entity.ToTable("SYS_DEPARTMENTS");
            entity.HasKey(e => e.DeptId);
            entity.Property(e => e.DeptId).HasColumnName("DEPT_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.DeptCode).HasColumnName("DEPT_CODE").HasMaxLength(20).IsRequired();
            entity.Property(e => e.DeptName).HasColumnName("DEPT_NAME").HasMaxLength(100).IsRequired();
            entity.Property(e => e.ParentDeptId).HasColumnName("PARENT_DEPT_ID");
            entity.Property(e => e.SortOrder).HasColumnName("SORT_ORDER");
            entity.Property(e => e.IsActive).HasColumnName("IS_ACTIVE").HasMaxLength(1).IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
        });

        modelBuilder.Entity<AssetCategory>(entity =>
        {
            entity.ToTable("ASSET_CATEGORIES");
            entity.HasKey(e => e.CategoryId);
            entity.Property(e => e.CategoryId).HasColumnName("CATEGORY_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.CategoryCode).HasColumnName("CATEGORY_CODE").HasMaxLength(30).IsRequired();
            entity.Property(e => e.CategoryName).HasColumnName("CATEGORY_NAME").HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasColumnName("DESCRIPTION").HasMaxLength(255);
            entity.Property(e => e.IsActive).HasColumnName("IS_ACTIVE").HasMaxLength(1).IsRequired();
        });

        modelBuilder.Entity<Asset>(entity =>
        {
            entity.ToTable("ASSETS");
            entity.HasKey(e => e.AssetId);
            entity.Property(e => e.AssetId).HasColumnName("ASSET_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.AssetCode).HasColumnName("ASSET_CODE").HasMaxLength(30).IsRequired();
            entity.Property(e => e.AssetName).HasColumnName("ASSET_NAME").HasMaxLength(150).IsRequired();
            entity.Property(e => e.CategoryId).HasColumnName("CATEGORY_ID");
            entity.Property(e => e.ModelName).HasColumnName("MODEL_NAME").HasMaxLength(100);
            entity.Property(e => e.Manufacturer).HasColumnName("MANUFACTURER").HasMaxLength(100);
            entity.Property(e => e.SerialNumber).HasColumnName("SERIAL_NUMBER").HasMaxLength(100);
            entity.Property(e => e.Location).HasColumnName("LOCATION").HasMaxLength(100).IsRequired();
            entity.Property(e => e.PurchaseDate).HasColumnName("PURCHASE_DATE");
            entity.Property(e => e.PurchaseCost).HasColumnName("PURCHASE_COST");
            entity.Property(e => e.Status).HasColumnName("STATUS").HasMaxLength(20).IsRequired();
            entity.Property(e => e.ManagerUserId).HasColumnName("MANAGER_USER_ID");
            entity.Property(e => e.Description).HasColumnName("DESCRIPTION").HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
            entity.Property(e => e.UpdatedAt).HasColumnName("UPDATED_AT");
        });

        modelBuilder.Entity<WorkOrder>(entity =>
        {
            entity.ToTable("WORK_ORDERS");
            entity.HasKey(e => e.WorkOrderId);
            entity.Property(e => e.WorkOrderId).HasColumnName("WORK_ORDER_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.WorkOrderNo).HasColumnName("WORK_ORDER_NO").HasMaxLength(30).IsRequired();
            entity.Property(e => e.AssetId).HasColumnName("ASSET_ID");
            entity.Property(e => e.OrderType).HasColumnName("ORDER_TYPE").HasMaxLength(30).IsRequired();
            entity.Property(e => e.Priority).HasColumnName("PRIORITY").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Title).HasColumnName("TITLE").HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasColumnName("DESCRIPTION");
            entity.Property(e => e.Status).HasColumnName("STATUS").HasMaxLength(30).IsRequired();
            entity.Property(e => e.RequestedBy).HasColumnName("REQUESTED_BY");
            entity.Property(e => e.AssignedTo).HasColumnName("ASSIGNED_TO");
            entity.Property(e => e.ScheduledStart).HasColumnName("SCHEDULED_START");
            entity.Property(e => e.ScheduledEnd).HasColumnName("SCHEDULED_END");
            entity.Property(e => e.ActualStart).HasColumnName("ACTUAL_START");
            entity.Property(e => e.ActualEnd).HasColumnName("ACTUAL_END");
            entity.Property(e => e.LaborHours).HasColumnName("LABOR_HOURS");
            entity.Property(e => e.TotalCost).HasColumnName("TOTAL_COST");
            entity.Property(e => e.CompletionNotes).HasColumnName("COMPLETION_NOTES").HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
            entity.Property(e => e.UpdatedAt).HasColumnName("UPDATED_AT");
        });

        modelBuilder.Entity<SparePart>(entity =>
        {
            entity.ToTable("SPARE_PARTS");
            entity.HasKey(e => e.PartId);
            entity.Property(e => e.PartId).HasColumnName("PART_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.PartCode).HasColumnName("PART_CODE").HasMaxLength(50).IsRequired();
            entity.Property(e => e.PartName).HasColumnName("PART_NAME").HasMaxLength(150).IsRequired();
            entity.Property(e => e.Specification).HasColumnName("SPECIFICATION").HasMaxLength(150);
            entity.Property(e => e.Unit).HasColumnName("UNIT").HasMaxLength(20).IsRequired();
            entity.Property(e => e.UnitPrice).HasColumnName("UNIT_PRICE");
            entity.Property(e => e.StockQty).HasColumnName("STOCK_QTY");
            entity.Property(e => e.SafetyQty).HasColumnName("SAFETY_QTY");
            entity.Property(e => e.StorageLocation).HasColumnName("STORAGE_LOCATION").HasMaxLength(100);
            entity.Property(e => e.IsActive).HasColumnName("IS_ACTIVE").HasMaxLength(1).IsRequired();
        });

        modelBuilder.Entity<SensorTelemetry>(entity =>
        {
            entity.ToTable("SENSOR_TELEMETRIES");
            entity.HasKey(e => e.TelemetryId);
            entity.Property(e => e.TelemetryId).HasColumnName("TELEMETRY_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.AssetId).HasColumnName("ASSET_ID");
            entity.Property(e => e.SensorType).HasColumnName("SENSOR_TYPE").HasMaxLength(30).IsRequired();
            entity.Property(e => e.MetricValue).HasColumnName("METRIC_VALUE");
            entity.Property(e => e.Unit).HasColumnName("UNIT").HasMaxLength(20).IsRequired();
            entity.Property(e => e.WarningThreshold).HasColumnName("WARNING_THRESHOLD");
            entity.Property(e => e.CriticalThreshold).HasColumnName("CRITICAL_THRESHOLD");
            entity.Property(e => e.Status).HasColumnName("STATUS").HasMaxLength(20).IsRequired();
            entity.Property(e => e.RecordedAt).HasColumnName("RECORDED_AT");
        });

        modelBuilder.Entity<RealtimeNotification>(entity =>
        {
            entity.ToTable("REALTIME_NOTIFICATIONS");
            entity.HasKey(e => e.NotificationId);
            entity.Property(e => e.NotificationId).HasColumnName("NOTIFICATION_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.UserId).HasColumnName("USER_ID");
            entity.Property(e => e.NotificationType).HasColumnName("NOTIFICATION_TYPE").HasMaxLength(30).IsRequired();
            entity.Property(e => e.Title).HasColumnName("TITLE").HasMaxLength(200).IsRequired();
            entity.Property(e => e.Message).HasColumnName("MESSAGE").HasMaxLength(1000).IsRequired();
            entity.Property(e => e.TargetUrl).HasColumnName("TARGET_URL").HasMaxLength(255);
            entity.Property(e => e.IsRead).HasColumnName("IS_READ").HasMaxLength(1).IsRequired();
            entity.Property(e => e.ReadAt).HasColumnName("READ_AT");
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
        });

        modelBuilder.Entity<SysAuditLog>(entity =>
        {
            entity.ToTable("SYS_AUDIT_LOGS");
            entity.HasKey(e => e.LogId);
            entity.Property(e => e.LogId).HasColumnName("LOG_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.UserId).HasColumnName("USER_ID");
            entity.Property(e => e.UserName).HasColumnName("USER_NAME").HasMaxLength(50);
            entity.Property(e => e.Action).HasColumnName("ACTION").HasMaxLength(50).IsRequired();
            entity.Property(e => e.EntityName).HasColumnName("ENTITY_NAME").HasMaxLength(50);
            entity.Property(e => e.EntityId).HasColumnName("ENTITY_ID").HasMaxLength(50);
            entity.Property(e => e.IpAddress).HasColumnName("IP_ADDRESS").HasMaxLength(50);
            entity.Property(e => e.Details).HasColumnName("DETAILS").HasMaxLength(2000);
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
        });

        modelBuilder.Entity<SysCode>(entity =>
        {
            entity.ToTable("SYS_CODES");
            entity.HasKey(e => new { e.GroupCode, e.Code });
            entity.Property(e => e.GroupCode).HasColumnName("GROUP_CODE").HasMaxLength(30);
            entity.Property(e => e.Code).HasColumnName("CODE").HasMaxLength(30);
            entity.Property(e => e.CodeName).HasColumnName("CODE_NAME").HasMaxLength(100).IsRequired();
            entity.Property(e => e.SortOrder).HasColumnName("SORT_ORDER");
            entity.Property(e => e.ExtraValue1).HasColumnName("EXTRA_VALUE1").HasMaxLength(100);
            entity.Property(e => e.ExtraValue2).HasColumnName("EXTRA_VALUE2").HasMaxLength(100);
            entity.Property(e => e.IsActive).HasColumnName("IS_ACTIVE").HasMaxLength(1).IsRequired();
        });
    }
}
