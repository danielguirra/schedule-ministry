using System.ComponentModel.DataAnnotations;

namespace ApiEscala.Modules.Users;

public class CreateUserDto
{
    [Required][MaxLength(255)] public required string Name { get; set; }
    [Required][MaxLength(100)] public required string UserName { get; set; }
    [Required][MinLength(8)] public required string Password { get; set; }
    public string Role { get; set; } = "member";
    public Guid? MemberId { get; set; }
}

public class EditUserDto
{
    public string? Name { get; set; }
    public string? Role { get; set; }
    public string? UserName { get; set; }
    public required Guid Id { get; set; }
    public string? Password { get; set; }
    public string? NewPassword { get; set; }
    public Guid? MemberId { get; set; }
}

public class LoginBodyModelDto
{
    [Required] public string UserName { get; set; } = null!;
    [Required] public string Password { get; set; } = null!;
}

public class LoginResponse
{
    public required string Token { get; set; }
}
