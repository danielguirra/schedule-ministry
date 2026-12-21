namespace ApiEscala.Database;

public abstract class BaseService(AppDbContext context)
{
    protected readonly AppDbContext context = context;
    protected async Task SaveAsync() => await context.SaveChangesAsync();
}
