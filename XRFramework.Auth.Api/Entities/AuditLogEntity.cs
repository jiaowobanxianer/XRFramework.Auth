namespace XRFramework.Auth.Api.Entities;

public class AuditLogEntity
{
    public int Id { get; set; }
    public string OperatorName { get; set; } = string.Empty;
    public string TargetName { get; set; } = string.Empty;
    public long OldPermissions { get; set; }
    public long NewPermissions { get; set; }
    public string ChangeDetail { get; set; } = string.Empty; // 存储如 "新增: ControlDevice"
    public DateTime CreateTime { get; set; } = DateTime.Now;
    public string? IpAddress { get; set; }
}