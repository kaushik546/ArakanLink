namespace ArakanLink.Core.Models;

public sealed class NavigationResult
{
    public bool Succeeded { get; init; }
    public string? ErrorMessage { get; init; }

    public static NavigationResult Success()
    {
        return new NavigationResult { Succeeded = true };
    }

    public static NavigationResult Failure(string errorMessage)
    {
        return new NavigationResult { Succeeded = false, ErrorMessage = errorMessage };
    }
}