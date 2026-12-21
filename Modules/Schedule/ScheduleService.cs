using ApiEscala.Database;
using Microsoft.EntityFrameworkCore;

namespace ApiEscala.Modules.Schedule;

public class ScheduleService(AppDbContext context) : BaseService(context)
{
    public async Task<ScheduleModel> CreateSchedule(SaveScheduleDto dto, Guid authorId)
    {
        if (!await context.Ministries.AnyAsync(m => m.Id == dto.MinistryId && m.Active))
            throw new ScheduleNotFoundException("Ministério não encontrado.");
        ScheduleModel model = dto.ToModel(authorId);
        context.Schedules.Add(model);
        await SaveAsync();
        return model;
    }

    public async Task CreateScheduleMember(SaveScheduleMemberDto dto)
    {
        ScheduleModel schedule = await context.Schedules.FirstOrDefaultAsync(s => s.Id == dto.ScheduleId && s.Active)
            ?? throw new ScheduleNotFoundException("Escala não encontrada.");
        var memberIds = dto.MembersId.Distinct().ToList();
        var existing = await context.Members.Where(m => memberIds.Contains(m.Id) && m.Active).Select(m => m.Id).ToListAsync();
        if (existing.Count != memberIds.Count)
            throw new ScheduleNotFoundException("Um ou mais membros não foram encontrados.");
        if (await context.ScheduleMember.AnyAsync(sm => sm.ScheduleId == dto.ScheduleId && memberIds.Contains(sm.MemberId) && sm.Function == dto.Function))
            throw new ScheduleConflictException("Membro já escalado nesta escala com esta função.");
        // Conflito: mesmo membro em outra escala no mesmo instante.
        if (await context.ScheduleMember.AnyAsync(sm => memberIds.Contains(sm.MemberId)
                && sm.ScheduleId != dto.ScheduleId && sm.Schedule.Active && sm.Schedule.Date == schedule.Date))
            throw new ScheduleConflictException("Membro já escalado em outra escala neste horário.");
        context.ScheduleMember.AddRange(memberIds.Select(dto.ToModel));
        await SaveAsync();
    }

    private IQueryable<ScheduleModel> Query() => context.Schedules
        .Include(s => s.Ministry)
        .Include(s => s.Members).ThenInclude(m => m.Member)
        .Where(s => s.Active);

    public async Task<List<ScheduleReadDto>> GetScheduleOnDate(DateTime date) =>
        (await Query().Where(s => s.Date.Date == date.Date).OrderBy(s => s.Date).ToListAsync())
        .Select(ScheduleReadDto.FromModel).ToList();

    public async Task<List<ScheduleReadDto>> GetSchedules(DateTime from, DateTime to) =>
        (await Query().Where(s => s.Date >= from && s.Date <= to).OrderBy(s => s.Date).ToListAsync())
        .Select(ScheduleReadDto.FromModel).ToList();

    public async Task<List<ScheduleReadDto>> GetMine(Guid memberId, DateTime from, DateTime to) =>
        (await Query().Where(s => s.Date >= from && s.Date <= to && s.Members.Any(m => m.MemberId == memberId))
            .OrderBy(s => s.Date).ToListAsync()).Select(ScheduleReadDto.FromModel).ToList();

    public async Task ConfirmPresence(Guid scheduleId, Guid memberId, bool confirmed)
    {
        ScheduleMember sm = await context.ScheduleMember
            .FirstOrDefaultAsync(s => s.ScheduleId == scheduleId && s.MemberId == memberId)
            ?? throw new ScheduleNotFoundException("Membro não está nesta escala.");
        sm.Confirmed = confirmed;
        sm.UpdatedAt = DateTime.UtcNow;
        await SaveAsync();
    }

    public async Task RemoveScheduleMember(Guid scheduleId, Guid memberId)
    {
        ScheduleMember sm = await context.ScheduleMember
            .FirstOrDefaultAsync(s => s.ScheduleId == scheduleId && s.MemberId == memberId)
            ?? throw new ScheduleNotFoundException("Membro não está nesta escala.");
        context.ScheduleMember.Remove(sm);
        await SaveAsync();
    }

    private async Task<ScheduleModel> GetOrThrow(Guid id) =>
        await context.Schedules.FirstOrDefaultAsync(s => s.Id == id && s.Active)
        ?? throw new ScheduleNotFoundException("Escala não encontrada.");

    public async Task InactiveSchedule(Guid scheduleId)
    {
        ScheduleModel model = await GetOrThrow(scheduleId);
        model.Active = false;
        model.UpdatedAt = DateTime.UtcNow;
        await SaveAsync();
    }

    public async Task RemoveSchedule(Guid scheduleId)
    {
        context.Schedules.Remove(await GetOrThrow(scheduleId));
        await SaveAsync();
    }

    public async Task EditSchedule(EditScheduleDto dto)
    {
        ScheduleModel model = await GetOrThrow(dto.ScheduleId);
        dto.ApplyTo(model);
        await SaveAsync();
    }

    public async Task EditScheduleMember(EditScheduleMemberDto dto)
    {
        ScheduleMember sm = await context.ScheduleMember
            .FirstOrDefaultAsync(s => s.ScheduleId == dto.ScheduleId && s.MemberId == dto.MemberId)
            ?? throw new ScheduleNotFoundException("Membro não está nesta escala.");
        dto.ApplyTo(sm);
        await SaveAsync();
    }
}
