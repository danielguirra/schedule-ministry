using ApiEscala.Database;
using ApiEscala.Enum;
using ApiEscala.Modules.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ApiEscala.Modules.Users;

public class UserService(AppDbContext context, TokenService tokenService) : BaseService(context)
{
    private readonly PasswordHasher<UserModel> _hasher = new();

    public async Task<UserModel> Create(CreateUserDto dto)
    {
        if (!Roles.IsValid(dto.Role))
            throw new PermissionForbiddenUserExcepion();
        if (await context.Users.AnyAsync(u => u.UserName == dto.UserName || u.Name == dto.Name))
            throw new UserConflictException($"{dto.UserName} / {dto.Name}");
        if (dto.MemberId is Guid memberId && !await context.Members.AnyAsync(m => m.Id == memberId && m.Active))
            throw new UserNotFoundException(memberId);
        var user = new UserModel
        {
            Name = dto.Name,
            UserName = dto.UserName,
            Password = "",
            Role = Roles.Normalize(dto.Role),
            MemberId = dto.MemberId,
        };
        user.Password = _hasher.HashPassword(user, dto.Password);
        context.Users.Add(user);
        await SaveAsync();
        return user;
    }

    private async Task<UserModel?> GetByUserName(string userName) =>
        await context.Users.FirstOrDefaultAsync(u => u.UserName == userName);

    private async Task<UserModel> GetByIdOrThrow(Guid id) =>
        await context.Users.FirstOrDefaultAsync(u => u.Id == id)
        ?? throw new UserNotFoundException(id);

    public async Task<string> GetTokenAsync(LoginBodyModelDto login)
    {
        UserModel user = await GetByUserName(login.UserName) ?? throw new InvalidUserCredentialsException();
        if (!user.Active)
            throw new InvalidUserCredentialsException();
        if (_hasher.VerifyHashedPassword(user, user.Password, login.Password) == PasswordVerificationResult.Failed)
            throw new InvalidUserCredentialsException();
        return tokenService.GetToken(user);
    }

    public async Task<AuthModel> Me(string token)
    {
        AuthModel auth = tokenService.ValidateToken(token) ?? throw new InvalidUserTokenException();
        UserModel user = await context.Users.FirstOrDefaultAsync(u => u.Id == auth.Id)
            ?? throw new UserNotFoundException(auth.Id);
        if (!user.Active)
            throw new InvalidUserTokenException();
        // Papel/vínculo atuais do banco, não só os do token.
        auth.Role = Roles.Normalize(user.Role);
        auth.MemberId = user.MemberId;
        auth.Name = user.Name;
        return auth;
    }

    public async Task Edit(EditUserDto dto, AuthModel auth)
    {
        bool isAdmin = auth.Role == Roles.Admin;
        if (!isAdmin && dto.Id != auth.Id)
            throw new PermissionForbiddenUserExcepion();
        UserModel user = await GetByIdOrThrow(dto.Id);

        if (dto.Role != null && Roles.Normalize(dto.Role) != Roles.Normalize(user.Role))
        {
            if (!isAdmin || !Roles.IsValid(dto.Role))
                throw new PermissionForbiddenUserExcepion();
            user.Role = Roles.Normalize(dto.Role);
        }
        if (dto.MemberId != null)
        {
            if (!isAdmin)
                throw new PermissionForbiddenUserExcepion();
            user.MemberId = dto.MemberId;
        }
        if (!string.IsNullOrWhiteSpace(dto.NewPassword))
        {
            if (!isAdmin || dto.Id == auth.Id)
            {
                if (string.IsNullOrWhiteSpace(dto.Password) ||
                    _hasher.VerifyHashedPassword(user, user.Password, dto.Password) == PasswordVerificationResult.Failed)
                    throw new InvalidUserCredentialsException();
            }
            user.Password = _hasher.HashPassword(user, dto.NewPassword);
        }
        if (!string.IsNullOrWhiteSpace(dto.UserName)) user.UserName = dto.UserName;
        if (!string.IsNullOrWhiteSpace(dto.Name)) user.Name = dto.Name;
        user.UpdatedAt = DateTime.UtcNow;
        await SaveAsync();
    }

    public async Task Inactivate(Guid id, AuthModel auth)
    {
        if (auth.Role != Roles.Admin && id != auth.Id)
            throw new PermissionForbiddenUserExcepion();
        UserModel user = await GetByIdOrThrow(id);
        user.Active = false;
        user.UpdatedAt = DateTime.UtcNow;
        await SaveAsync();
    }
}
