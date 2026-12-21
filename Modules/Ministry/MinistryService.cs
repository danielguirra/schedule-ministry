using ApiEscala.Database;
using Microsoft.EntityFrameworkCore;

namespace ApiEscala.Modules.Ministry;

public class MinistryService(AppDbContext context) : BaseService(context)
{
    public async Task<MinistryModel> Create(SaveMinistryDto dto)
    {
        if (await context.Ministries.AnyAsync(m => m.Name == dto.Name && m.Active))
            throw new MinistryConflictException(dto.Name);
        MinistryModel model = dto.ToModel();
        model.CoordinatorsId = model.CoordinatorsId.Distinct().ToList();
        context.Ministries.Add(model);
        await SaveAsync();
        return model;
    }

    public async Task<MinistryModel> Ministry(Guid id) =>
        await context.Ministries.FirstOrDefaultAsync(m => m.Id == id && m.Active)
        ?? throw new MinistryNotFoundException(id);

    public async Task<(List<MinistryModel> Items, int Total)> List(int page, int pageSize)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = context.Ministries.Where(m => m.Active).OrderBy(m => m.Name);
        int total = await query.CountAsync();
        return (await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(), total);
    }

    public async Task Edit(EditMinistryDto dto)
    {
        MinistryModel ministry = await Ministry(dto.Id);
        dto.ApplyTo(ministry);
        await SaveAsync();
    }

    public async Task Inactive(Guid id)
    {
        MinistryModel ministry = await Ministry(id);
        ministry.Active = false;
        ministry.UpdatedAt = DateTime.UtcNow;
        await SaveAsync();
    }

    public async Task Remove(Guid id)
    {
        MinistryModel ministry = await Ministry(id);
        context.Remove(ministry);
        await SaveAsync();
    }
}
