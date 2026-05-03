namespace AuthAPI.Exceptions
{
    public class AppException(string message, int statusCode = 500) : Exception(message)
    {
        public int StatusCode { get; } = statusCode;
    }

    public class NotFoundException(string message = "Not found") : AppException(message, 404);

    public class BadRequestException(string message) : AppException(message, 400);

    public class ForbiddenException(string message = "Forbidden") : AppException(message, 403);

    public class UnauthorizedException(string message = "Unauthorized") : AppException(message, 401);

    public class ConflictException(string message) : AppException(message, 409);
}
