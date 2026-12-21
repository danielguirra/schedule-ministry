using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ApiEscala.Modules.Auth;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AuthRequiredAttribute(params string[] roles) : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        AuthService? authService = context.HttpContext.RequestServices.GetService<AuthService>();
        AuthModel? auth = authService == null ? null : await authService.GetAuthUser();

        if (auth == null)
        {
            context.Result = new UnauthorizedObjectResult(
                new { message = "Token não fornecido e/ou inválido." }
            );
            return;
        }

        List<Claim>? claims =
        [
            new Claim(ClaimTypes.NameIdentifier, auth.Id.ToString()),
            new Claim(ClaimTypes.Name, auth.Name),
            new Claim(ClaimTypes.Role, auth.Role),
            new Claim("memberId", auth.MemberId?.ToString() ?? ""),
        ];
        ClaimsIdentity userIdentity = new(claims, "AuthModel"); //
        context.HttpContext.User = new ClaimsPrincipal(userIdentity);

        if (auth.Role == ApiEscala.Enum.Roles.Admin)
            return;

        if (roles.Length > 0 && !roles.Contains(auth.Role))
        {
            context.Result = new ObjectResult(
                new { message = "Você não tem permissão para acessar este recurso." }
            )
            {
                StatusCode = StatusCodes.Status403Forbidden,
            };
        }
    }
}
