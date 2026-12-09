namespace SaborDaVila.Api.Common;

public class ForbiddenException(string message) : AppException(message)
{
    public override int StatusCode => 403;
    public override string Code => "forbidden";
}
