using System.ComponentModel.DataAnnotations;
using ApiEscala.Database;
using ApiEscala.Modules.Ministry;
using ApiEscala.Modules.Users;

namespace ApiEscala.Modules.Schedule;

public class ScheduleModel : BaseModel
{
    public required DateTime Date { get; set; }

    [MaxLength(30)]
    public required string EventName { get; set; } = "Culto";
    public required Guid MinistryID { get; set; }
    public MinistryModel Ministry { get; set; } = null!;

    /// <summary>Usuário (admin) que criou a escala.</summary>
    public required Guid AuthorID { get; set; }
    public UserModel CreatedBy { get; set; } = null!;

    [MaxLength(255)]
    public string? Notes { get; set; }

    public ICollection<ScheduleMember> Members { get; set; } = [];
}
