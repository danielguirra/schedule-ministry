namespace ApiEscala.Modules.Member;

using ApiEscala.Enum;
using ApiEscala.Modules.Auth;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("/member")]
[AuthRequired]
public class MemberController(MemberService service) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id) => Ok(await service.Member(id));

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var (items, total) = await service.List(page, pageSize);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpPost]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> Save([FromBody] SaveMemberDto dto)
    {
        var created = await service.Create(dto);
        return Created($"/member/{created.Id}", created);
    }

    [HttpPut]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> Edit([FromBody] EditMemberDto dto)
    {
        await service.Edit(dto);
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> Inactive(Guid id)
    {
        await service.Inactive(id);
        return Ok();
    }

    [HttpDelete("delete/{id:guid}")]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await service.Remove(id);
        return Ok();
    }
}
