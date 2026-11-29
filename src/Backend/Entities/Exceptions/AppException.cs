using System;
using System.Net;

namespace Entities.Exceptions
{
    public class AppException : Exception
    {
        public HttpStatusCode StatusCode { get; }

        /// <summary>Creates an application error carrying the HTTP status for the API exception handler.</summary>
        public AppException(string message, HttpStatusCode statusCode = HttpStatusCode.BadRequest)
            : base(message)
        {
            StatusCode = statusCode;
        }

        /// <summary>Create an application error with an HTTP status and retain the underlying exception.</summary>
        public AppException(string message, Exception innerException, HttpStatusCode statusCode = HttpStatusCode.InternalServerError)
            : base(message, innerException)
        {
            StatusCode = statusCode;
        }
    }

    public class NotFoundException : AppException
    {
        /// <summary>Creates an application error with HTTP 404 for a missing resource.</summary>
        public NotFoundException(string message)
            : base(message, HttpStatusCode.NotFound)
        {
        }
    }

    public class BadRequestException : AppException
    {
        /// <summary>Creates an application error with HTTP 400 for invalid client input.</summary>
        public BadRequestException(string message)
            : base(message, HttpStatusCode.BadRequest)
        {
        }
    }

    public class UnauthorizedException : AppException
    {
        /// <summary>Creates an application error with HTTP 401 for an unauthenticated request.</summary>
        public UnauthorizedException(string message)
            : base(message, HttpStatusCode.Unauthorized)
        {
        }
    }

    public class ForbiddenException : AppException
    {
        /// <summary>Creates an application error with HTTP 403 for an operation the caller may not perform.</summary>
        public ForbiddenException(string message)
            : base(message, HttpStatusCode.Forbidden)
        {
        }
    }
}
