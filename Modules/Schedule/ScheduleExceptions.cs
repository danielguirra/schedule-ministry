using ApiEscala.Exceptions;

namespace ApiEscala.Modules.Schedule;

public class ScheduleNotFoundException(string message) : Exception(message), IHasHttpCode
{
    public int Code => 404;
}

public class ScheduleConflictException(string message) : Exception(message), IHasHttpCode
{
    public int Code => 409;
}
