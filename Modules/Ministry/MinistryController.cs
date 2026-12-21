namespace ApiEscala.Modules.Ministry;

using ApiEscala.Enum;
using ApiEscala.Modules.Auth;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("/ministry")]
[AuthRequired]
public class MinistryController(MinistryService service) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id) => Ok(await service.Ministry(id));

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var (items, total) = await service.List(page, pageSize);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpPost]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> Save([FromBody] SaveMinistryDto dto)
    {
        var created = await service.Create(dto);
        return Created($"/ministry/{created.Id}", created);
    }

    [HttpPut]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> Edit([FromBody] EditMinistryDto dto)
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
