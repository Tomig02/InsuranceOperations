namespace WebApp.Models;

public sealed class ClaimResult
{
    public Claim? Claim { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool Success => Claim is not null && Errors.Count == 0;

    public static ClaimResult Succeeded(Claim claim)
    {
        return new ClaimResult { Claim = claim };
    }

    public static ClaimResult Failed(params string[] errors)
    {
        return new ClaimResult { Errors = errors };
    }

    public static ClaimResult Failed(IReadOnlyList<string> errors)
    {
        return new ClaimResult { Errors = errors };
    }
}
