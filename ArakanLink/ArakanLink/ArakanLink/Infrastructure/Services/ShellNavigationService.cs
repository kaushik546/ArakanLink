using ArakanLink.Core.Constants;
using ArakanLink.Core.Interfaces;
using ArakanLink.Core.Models;
using System.Diagnostics;

namespace ArakanLink.Infrastructure.Services;

public class ShellNavigationService : INavigationService
{
    public Task<NavigationResult> GoToRecordsTabAsync()
    {
        return ExecuteNavigationAsync(shell => shell.GoToAsync(AppRoutes.RecordsTab));
    }

    public Task<NavigationResult> GoToCaptureTabAsync()
    {
        return ExecuteNavigationAsync(shell => shell.GoToAsync(AppRoutes.CaptureTab));
    }

    public Task<NavigationResult> GoToDataCenterTabAsync()
    {
        return ExecuteNavigationAsync(shell => shell.GoToAsync(AppRoutes.DataCenterTab));
    }

    public Task<NavigationResult> GoToCardReviewAsync(OcrDraftPayload draft)
    {
        var parameters = new Dictionary<string, object>
        {
            [AppRoutes.DraftPayloadParam] = draft
        };

        return ExecuteNavigationAsync(shell => shell.GoToAsync(AppRoutes.CardReview, parameters));
    }

    public Task<NavigationResult> GoToIndividualDetailAsync(Guid recordId)
    {
        return GoToDetailSmartAsync(AppRoutes.IndividualDetail, recordId);
    }

    public Task<NavigationResult> GoToFamilyDetailAsync(Guid familyId)
    {
        return GoToDetailSmartAsync(AppRoutes.FamilyDetail, familyId);
    }

    public Task<NavigationResult> GoBackAsync()
    {
        return ExecuteNavigationAsync(shell => shell.GoToAsync(".."));
    }

    private static Task<NavigationResult> GoToDetailSmartAsync(string targetRoute, Guid targetId)
    {
        var shell = Shell.Current;

        if (shell is null)
        {
            return Task.FromResult(NavigationResult.Failure("Navigation shell is not available."));
        }

        var stack = shell.Navigation.NavigationStack;
        var currentDetail = stack.Count > 1 ? stack[^1]?.BindingContext as IDetailRecordViewModel : null;
        var previousDetail = stack.Count > 2 ? stack[^2]?.BindingContext as IDetailRecordViewModel : null;

        // 1. Already viewing this exact record
        if (currentDetail is not null && currentDetail.RouteKey == targetRoute && currentDetail.RecordId == targetId)
        {
            return Task.FromResult(NavigationResult.Success());
        }

        // 2. Target is immediately behind the current page -> pop back to it
        if (previousDetail is not null && previousDetail.RouteKey == targetRoute && previousDetail.RecordId == targetId)
        {
            return ExecuteNavigationAsync(s => s.GoToAsync(".."));
        }

        // 3. Same detail type, or already 2 detail pages deep -> replace top page in-place
        bool isSameDetailType = currentDetail is not null && currentDetail.RouteKey == targetRoute;
        bool isAtMaxDetailDepth = currentDetail is not null && previousDetail is not null;

        if (isSameDetailType || isAtMaxDetailDepth)
        {
            return ExecuteNavigationAsync(s => s.GoToAsync($"../{targetRoute}?{AppRoutes.RecordIdParam}={targetId}"));
        }

        // 4. First detail push from a tab, or first cross-link (Family <-> Individual)
        return ExecuteNavigationAsync(s => s.GoToAsync($"{targetRoute}?{AppRoutes.RecordIdParam}={targetId}"));
    }

    private static async Task<NavigationResult> ExecuteNavigationAsync(Func<Shell, Task> navigateAction)
    {
        var shell = Shell.Current;

        if (shell is null)
        {
            return NavigationResult.Failure("Navigation shell is not available.");
        }

        try
        {
            await navigateAction(shell);
            return NavigationResult.Success();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Navigation] Failed: {ex.GetType().Name} - {ex.Message}");
            return NavigationResult.Failure(ex.Message);
        }
    }
}