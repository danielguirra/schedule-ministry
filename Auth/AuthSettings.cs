namespace ApiEscala.Modules.Auth;

/// <summary>Configuração JWT vinda de configuração/ambiente (Jwt__Secret etc.). Nenhum segredo fica no código.</summary>
public class AuthSettings
{
    public string Secret { get; set; } = "";
    public string Issuer { get; set; } = "schedule-ministry";
    public string Audience { get; set; } = "schedule-ministry";
    public double ExpirationHours { get; set; } = 12;
}
