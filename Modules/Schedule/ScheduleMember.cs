using System.ComponentModel.DataAnnotations;
using ApiEscala.Database;
using ApiEscala.Modules.Member;

namespace ApiEscala.Modules.Schedule;

public class ScheduleMember : BaseModel
{
    public required Guid ScheduleId { get; set; }
    public ScheduleModel Schedule { get; set; } = null!;
    public required Guid MemberId { get; set; }
    public MemberModel Member { get; set; } = null!;

    [MaxLength(30)]
    public required string Function { get; set; }

    [MaxLength(255)]
    public string? Observation { get; set; }

    public bool Confirmed { get; set; }
}
