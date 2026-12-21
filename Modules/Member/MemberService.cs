using ApiEscala.Database;
using Microsoft.EntityFrameworkCore;

namespace ApiEscala.Modules.Member;

public class MemberService(AppDbContext context) : BaseService(context)
{
    public async Task<MemberModel> Create(SaveMemberDto dto)
    {
        if (await context.Members.AnyAsync(m => m.Name == dto.Name && m.Active))
            throw new MemberConflictException(dto.Name);
        MemberModel model = dto.ToModel();
        context.Members.Add(model);
        await SaveAsync();
        return model;
    }

    public async Task<MemberModel> Member(Guid id) =>
        await context.Members.FirstOrDefaultAsync(m => m.Id == id && m.Active)
        ?? throw new MemberNotFoundException(id);

    public async Task<(List<MemberModel> Items, int Total)> List(int page, int pageSize)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = context.Members.Where(m => m.Active).OrderBy(m => m.Name);
        int total = await query.CountAsync();
        return (await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(), total);
    }

    public async Task Edit(EditMemberDto dto)
    {
        MemberModel member = await Member(dto.Id);
        dto.ApplyTo(member);
        await SaveAsync();
    }

    public async Task Inactive(Guid id)
    {
        MemberModel member = await Member(id);
        member.Active = false;
        member.UpdatedAt = DateTime.UtcNow;
        await SaveAsync();
    }

    public async Task Remove(Guid id)
    {
        MemberModel member = await Member(id);
        context.Remove(member);
        await SaveAsync();
    }
}
