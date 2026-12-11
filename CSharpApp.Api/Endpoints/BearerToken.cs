namespace CSharpApp.Api.Endpoints;

/// <summary>
/// The Bearer token of the <c>Authorization</c> header. An endpoint takes it as a parameter:
/// minimal APIs fill it through <see cref="BindAsync"/>, with <c>null</c> when the header carries no Bearer token.
/// </summary>
public sealed record BearerToken(string Value)
{
    public static ValueTask<BearerToken?> BindAsync(HttpContext context)
    {
        var isBearer = AuthenticationHeaderValue.TryParse(context.Request.Headers.Authorization, out var authorization)
            && "Bearer".Equals(authorization.Scheme, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrEmpty(authorization.Parameter);

        return ValueTask.FromResult(isBearer ? new BearerToken(authorization!.Parameter!) : null);
    }
}
