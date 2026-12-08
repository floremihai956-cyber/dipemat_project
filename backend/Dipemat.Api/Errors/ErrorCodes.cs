namespace Dipemat.Api.Errors;

/// <summary>Values of the "code" field. ANALISI.md section 9, plus internal_error and invalid_request.</summary>
public static class ErrorCodes
{
    public const string ValidationError = "validation_error";
    public const string NotFound = "not_found";
    public const string InvalidRequest = "invalid_request";
    public const string InternalError = "internal_error";
}
