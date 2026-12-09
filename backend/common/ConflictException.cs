namespace SaborDaVila.Api.Common;

public class ConflictException(string message) : AppException(message)
{
    public override int StatusCode => 409;
    public override string Code => "conflict";
}
