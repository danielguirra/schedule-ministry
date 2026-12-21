using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ApiEscala.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"escala-test-{Guid.NewGuid():N}.db");
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_db}");
        builder.UseSetting("Jwt:Secret", "segredo-de-teste-com-mais-de-32-bytes!!");
        builder.UseSetting("Admin:UserName", "admin");
        builder.UseSetting("Admin:Password", "admin12345");
        builder.UseSetting("Admin:Name", "Admin Teste");
    }
}

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> Login(string user, string password)
    {
        var resp = await _client.PostAsJsonAsync("/api/user/login", new { UserName = user, Password = password });
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("token").GetString()!;
    }

    private HttpClient Authed(string token)
    {
        var c = factory.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task FluxoCompleto_AdminCadastraEscala_MembroVeEConfirma()
    {
        string adminToken = await Login("admin", "admin12345");
        var admin = Authed(adminToken);

        // cadastro de membro com DateOfBirth (regressão)
        var memberResp = await admin.PostAsJsonAsync("/member", new { Name = "Maria", DateOfBirth = "1990-05-01T00:00:00Z" });
        Assert.Equal(HttpStatusCode.Created, memberResp.StatusCode);
        var member = await memberResp.Content.ReadFromJsonAsync<JsonElement>();
        Guid memberId = member.GetProperty("id").GetGuid();
        Assert.Contains("1990", member.GetProperty("dateOfBirth").GetString());

        // duplicidade -> 409
        var dup = await admin.PostAsJsonAsync("/member", new { Name = "Maria" });
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);

        // rota {id} funciona e inexistente -> 404
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/member/{memberId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/member/{Guid.NewGuid()}")).StatusCode);

        // ministério + edição de coordenadores sem exceção/duplicação
        var minResp = await admin.PostAsJsonAsync("/ministry", new { Name = "Louvor", CoordinatorId = new[] { memberId } });
        Assert.Equal(HttpStatusCode.Created, minResp.StatusCode);
        Guid ministryId = (await minResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var editMin = await admin.PutAsJsonAsync("/ministry", new { Id = ministryId, CoordinatorsId = new[] { memberId, memberId } });
        Assert.Equal(HttpStatusCode.OK, editMin.StatusCode);

        // escala + membro na escala; duplicidade -> 409
        var date = DateTime.UtcNow.Date.AddDays(7).AddHours(19);
        var schedResp = await admin.PostAsJsonAsync("/schedule", new { Date = date, EventName = "Culto", MinistryId = ministryId });
        Assert.Equal(HttpStatusCode.Created, schedResp.StatusCode);
        Guid scheduleId = (await schedResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var addResp = await admin.PostAsJsonAsync("/schedule/member", new { ScheduleId = scheduleId, MembersId = new[] { memberId }, Function = "Vocal" });
        Assert.Equal(HttpStatusCode.Created, addResp.StatusCode);
        var addDup = await admin.PostAsJsonAsync("/schedule/member", new { ScheduleId = scheduleId, MembersId = new[] { memberId }, Function = "Vocal" });
        Assert.Equal(HttpStatusCode.Conflict, addDup.StatusCode);

        // EditScheduleMember pelo par escala+membro (regressão)
        var editSm = await admin.PutAsJsonAsync("/schedule/member", new { ScheduleId = scheduleId, MemberId = memberId, Function = "Teclado" });
        Assert.Equal(HttpStatusCode.OK, editSm.StatusCode);

        // usuário membro vinculado
        var userResp = await admin.PostAsJsonAsync("/api/user", new { Name = "Maria Login", UserName = "maria", Password = "maria12345", Role = "member", MemberId = memberId });
        Assert.Equal(HttpStatusCode.Created, userResp.StatusCode);

        string memberToken = await Login("maria", "maria12345");
        var memberClient = Authed(memberToken);

        // membro vê a própria escala e confirma
        var mine = await memberClient.GetFromJsonAsync<JsonElement>("/schedule/mine");
        Assert.Equal(1, mine.GetArrayLength());
        var confirm = await memberClient.PutAsync($"/schedule/member/confirm?scheduleId={scheduleId}&confirmed=true", null);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        var mine2 = await memberClient.GetFromJsonAsync<JsonElement>("/schedule/mine");
        Assert.True(mine2[0].GetProperty("members")[0].GetProperty("confirmed").GetBoolean());

        // membro não escreve como admin -> 403; sem token -> 401
        var forbidden = await memberClient.PostAsJsonAsync("/member", new { Name = "Outro" });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        var anon = await _client.PostAsJsonAsync("/member", new { Name = "Anon" });
        Assert.Equal(HttpStatusCode.Unauthorized, anon.StatusCode);
        var anonUser = await _client.PostAsJsonAsync("/api/user", new { Name = "X", UserName = "x", Password = "x12345678" });
        Assert.Equal(HttpStatusCode.Unauthorized, anonUser.StatusCode);
    }

    [Fact]
    public async Task UsuarioInativo_NaoLogaNemUsaToken()
    {
        string adminToken = await Login("admin", "admin12345");
        var admin = Authed(adminToken);
        var resp = await admin.PostAsJsonAsync("/api/user", new { Name = "Temp", UserName = "temp", Password = "temp12345", Role = "member" });
        Guid id = (await resp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        string token = await Login("temp", "temp12345");
        await admin.DeleteAsync($"/api/user/{id}/inactive");
        var login2 = await _client.PostAsJsonAsync("/api/user/login", new { UserName = "temp", Password = "temp12345" });
        Assert.Equal(HttpStatusCode.Unauthorized, login2.StatusCode);
        var me = await Authed(token).GetAsync("/api/user/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }
}
