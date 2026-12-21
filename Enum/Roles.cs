namespace ApiEscala.Enum;

public static class Roles
{
    public const string Admin = "admin";
    public const string Member = "member";

    // Papéis legados: "boss" vira admin e "user" vira member.
    public static string Normalize(string? role) => role?.ToLowerInvariant() switch
    {
        Admin or "boss" => Admin,
        _ => Member,
    };

    public static bool IsValid(string? role) =>
        role?.ToLowerInvariant() is Admin or Member or "boss" or "user";

    public static int GetLevel(string role) => Normalize(role) == Admin ? 2 : 1;
}
