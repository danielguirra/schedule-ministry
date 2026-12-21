using ApiEscala.Enum;
using ApiEscala.Modules.Auth;
using Microsoft.AspNetCore.Mvc;

namespace ApiEscala.Modules.Schedule;

[ApiController]
[Route("schedule")]
[AuthRequired]
public class ScheduleController(ScheduleService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] DateTime? date, [FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        if (from is DateTime f && to is DateTime t)
            return Ok(await service.GetSchedules(f, t));
        return Ok(await service.GetScheduleOnDate(date ?? DateTime.UtcNow));
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        AuthModel auth = User.ToAuthModel();
        if (auth.MemberId is not Guid memberId)
            return Ok(new List<ScheduleReadDto>());
        return Ok(await service.GetMine(memberId, from ?? DateTime.UtcNow.Date, to ?? DateTime.UtcNow.AddDays(90)));
    }

    [HttpPost]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> PostSchedule([FromBody] SaveScheduleDto dto)
    {
        ScheduleModel created = await service.CreateSchedule(dto, User.ToAuthModel().Id);
        return Created($"/schedule/{created.Id}", new { created.Id });
    }

    [HttpPost("member")]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> PostScheduleMember([FromBody] SaveScheduleMemberDto dto)
    {
        await service.CreateScheduleMember(dto);
        return Created();
    }

    [HttpPut("member/confirm")]
    public async Task<IActionResult> Confirm([FromQuery] Guid scheduleId, [FromQuery] bool confirmed = true)
    {
        AuthModel auth = User.ToAuthModel();
        if (auth.MemberId is not Guid memberId)
            return Forbid();
        await service.ConfirmPresence(scheduleId, memberId, confirmed);
        return Ok();
    }

    [HttpDelete("member")]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> DeleteScheduleMember([FromQuery] Guid scheduleId, [FromQuery] Guid memberId)
    {
        await service.RemoveScheduleMember(scheduleId, memberId);
        return Ok();
    }

    [HttpDelete]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> InactiveSchedule([FromQuery] Guid scheduleId)
    {
        await service.InactiveSchedule(scheduleId);
        return Ok();
    }

    [HttpPut]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> EditSchedule([FromBody] EditScheduleDto dto)
    {
        await service.EditSchedule(dto);
        return Ok();
    }

    [HttpPut("member")]
    [AuthRequired(Roles.Admin)]
    public async Task<IActionResult> EditScheduleMember([FromBody] EditScheduleMemberDto dto)
    {
        await service.EditScheduleMember(dto);
        return Ok();
    }
}
