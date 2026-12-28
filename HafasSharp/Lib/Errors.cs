namespace HafasSharp.Lib;

/// <summary>Base exception for protocol and service errors returned by HAFAS.</summary>
public class HafasException : Exception
{
    /// <summary>Gets the HAFAS error code, if supplied.</summary>
    public string? HafasCode { get; }

    /// <summary>Gets the detailed service error text, if supplied.</summary>
    public string? HafasDescription { get; private set; }

    /// <summary>Gets the service's original error message, if supplied.</summary>
    public string? HafasMessage { get; private set; }

    /// <summary>Gets the response identifier, if supplied.</summary>
    public string? HafasResponseId { get; private set; }

    /// <summary>Gets whether the error is classified as a server failure.</summary>
    public bool IsCausedByServer { get; }

    /// <summary>Gets whether the error is marked as potentially recoverable by a retry.</summary>
    public bool ShouldRetry { get; }

    /// <summary>Creates a HAFAS protocol or service exception.</summary>
    /// <param name="message">The exception message.</param>
    /// <param name="hafasCode">The HAFAS error code, if supplied.</param>
    /// <param name="causedByServer">Whether the error is classified as a server failure.</param>
    /// <param name="shouldRetry">Whether the error is marked as potentially recoverable by a retry.</param>
    /// <param name="innerException">The underlying exception, if available.</param>
    /// <param name="hafasResponseId">The provider response identifier, if supplied.</param>
    /// <param name="hafasMessage">The original service error message, if supplied.</param>
    /// <param name="hafasDescription">The detailed service error text, if supplied.</param>
    public HafasException(string message, string? hafasCode = null, bool causedByServer = false, bool shouldRetry = false,
        Exception? innerException = null, string? hafasResponseId = null, string? hafasMessage = null,
        string? hafasDescription = null)
        : base(hafasCode is null ? message : $"{hafasCode}: {message}", innerException)
    {
        HafasCode = hafasCode;
        IsCausedByServer = causedByServer;
        ShouldRetry = shouldRetry;
        HafasResponseId = hafasResponseId;
        HafasMessage = hafasMessage;
        HafasDescription = hafasDescription;
    }

    /// <summary>Maps a service error code to the corresponding exception type.</summary>
    /// <param name="code">The provider error code.</param>
    /// <param name="serviceMessage">The fallback message for unrecognized codes.</param>
    /// <param name="responseId">The provider response identifier, if supplied.</param>
    /// <param name="hafasMessage">The original service error message, if supplied.</param>
    /// <param name="hafasDescription">The detailed service error text, if supplied.</param>
    /// <returns>The mapped exception, or a base <see cref="HafasException" /> for an unrecognized code.</returns>
    public static HafasException FromCode(string code, string? serviceMessage = null, string? responseId = null,
        string? hafasMessage = null, string? hafasDescription = null)
    {
        HafasException exception = code switch
        {
            "H_UNKNOWN" => new("unknown internal error", code, shouldRetry: true),
            "AUTH" => new HafasAccessDeniedException("invalid or missing authentication data", code),
            "METHOD_NA" => new HafasServerException("method is not enabled", code),
            "R0001" => new HafasInvalidRequestException("unknown method", code),
            "R0002" => new HafasInvalidRequestException("invalid or missing request parameters", code),
            "R0007" => new HafasServerException("internal communication error", code, true),
            "R5000" => new HafasAccessDeniedException("access denied", code),
            "S1" => new HafasServerException("journeys search: a connection to the backend server couldn't be established", code,
                true),
            "PROBLEMS" => new HafasServerException("an unknown problem occured during search", code, true),
            "LOCATION" => new HafasNotFoundException("location/stop not found", code),
            "NO_MATCH" => new HafasNotFoundException("no results found", code),
            "PARAMETER" => new HafasInvalidRequestException("invalid parameter", code),
            "H390" => new HafasInvalidRequestException("journeys search: departure/arrival station replaced", code),
            "H410" => new HafasServerException("journeys search: incomplete response due to timetable change", code),
            "H455" => new HafasInvalidRequestException("journeys search: prolonged stop", code),
            "H460" => new HafasInvalidRequestException("journeys search: stop(s) passed multiple times", code),
            "H500" => new HafasInvalidRequestException("journeys search: too many trains, connection is not complete", code),
            "H890" => new HafasNotFoundException("journeys search unsuccessful", code, true),
            "H891" => new HafasNotFoundException("journeys search: no route found, try with an intermediate stations", code),
            "H892" => new HafasInvalidRequestException("journeys search: query too complex, try less intermediate stations",
                code),
            "H895" => new HafasInvalidRequestException("journeys search: departure & arrival are too near", code),
            "H899" or "H900" => new HafasServerException("journeys search unsuccessful or incomplete due to timetable change",
                code),
            "H9220" => new HafasNotFoundException("journeys search: no stations found close to the address", code),
            "H9230" => new HafasServerException("journeys search: an internal error occured", code, true),
            "H9240" => new HafasNotFoundException("journeys search unsuccessful", code, true),
            "H9250" => new HafasServerException("journeys search: leg query interrupted", code, true),
            "H9260" => new HafasInvalidRequestException("journeys search: unknown departure station", code),
            "H9280" => new HafasInvalidRequestException("journeys search: unknown intermediate station", code),
            "H9300" => new HafasInvalidRequestException("journeys search: unknown arrival station", code),
            "H9320" => new HafasInvalidRequestException("journeys search: the input is incorrect or incomplete", code),
            "H9360" => new HafasInvalidRequestException("journeys search: invalid date/time", code),
            "H9380" => new HafasInvalidRequestException(
                "journeys search: departure/arrival/intermediate station defined more than once", code),
            "SQ001" => new HafasServerException("no departures/arrivals data available", code),
            "SQ005" => new HafasNotFoundException("no trips found", code),
            "TI001" => new HafasServerException("no trip info available", code, true),
            _ => new(serviceMessage ?? "unknown error", code)
        };

        exception.HafasResponseId = responseId;
        exception.HafasMessage = hafasMessage;
        exception.HafasDescription = hafasDescription;

        return exception;
    }
}

/// <summary>Indicates that HAFAS rejected authentication or denied access.</summary>
/// <param name="message">The exception message.</param>
/// <param name="code">The HAFAS error code.</param>
public sealed class HafasAccessDeniedException(string message, string code) : HafasException(message, code);

/// <summary>Indicates that HAFAS rejected the service request.</summary>
/// <param name="message">The exception message.</param>
/// <param name="code">The HAFAS error code.</param>
public sealed class HafasInvalidRequestException(string message, string code) : HafasException(message, code);

/// <summary>Indicates that HAFAS found no matching data.</summary>
/// <param name="message">The exception message.</param>
/// <param name="code">The HAFAS error code.</param>
/// <param name="shouldRetry">Whether the error is marked as potentially recoverable by a retry.</param>
public sealed class HafasNotFoundException(string message, string code, bool shouldRetry = false)
    : HafasException(message, code, shouldRetry: shouldRetry);

/// <summary>Indicates a failure reported by the HAFAS server.</summary>
/// <param name="message">The exception message.</param>
/// <param name="code">The HAFAS error code.</param>
/// <param name="shouldRetry">Whether the error is marked as potentially recoverable by a retry.</param>
public sealed class HafasServerException(string message, string code, bool shouldRetry = false)
    : HafasException(message, code, true, shouldRetry);