using ApiEscala.Enum;
using ApiEscala.Modules.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ApiEscala.Modules.Users;

[ApiController]
[Route("api/user")]
[EnableRateLimiting("unauthenticatedIp")]
public class UserController(UserService service) : ControllerBase
{
    // Cadastro de usuário só por admin (convite). O primeiro admin nasce via variáveis Admin__*.
    [HttpPost]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> Create(CreateUserDto dto)
    {
        UserModel created = await service.Create(dto);
        return Created($"/api/user/{created.Id}", new { created.Id });
    }

    [HttpPut]
    [AuthRequired]
    public async Task<IActionResult> Edit(EditUserDto user)
    {
        await service.Edit(user, User.ToAuthModel());
        return Ok(new { message = "Usuário editado." });
    }

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginBodyModelDto login)
    {
        string token = await service.GetTokenAsync(login);
        return Ok(new LoginResponse { Token = token });
    }

    [HttpDelete("{id:guid}/inactive")]
    [AuthRequired]
    public async Task<IActionResult> Inactive(Guid id)
    {
        await service.Inactivate(id, User.ToAuthModel());
        return Ok(new { message = "Usuário inativado." });
    }

    [HttpGet("me")]
    [AuthRequired]
    public IActionResult Me() => Ok(User.ToAuthModel());
}
