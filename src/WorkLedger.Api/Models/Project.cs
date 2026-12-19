namespace WorkLedger.Api.Models;

public enum ProjectStatus { Planned, Active, OnHold, Completed, Cancelled }

public sealed class Project
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Planned;
    public DateOnly? StartDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public Client Client { get; set; } = null!;
    public ICollection<WorkTask> Tasks { get; set; } = new List<WorkTask>();
}
