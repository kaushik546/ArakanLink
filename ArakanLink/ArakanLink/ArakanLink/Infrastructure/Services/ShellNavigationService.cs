using ArakanLink.Core.Constants;
using ArakanLink.Core.Interfaces;
using ArakanLink.Core.Models;
using System.Diagnostics;

namespace ArakanLink.Infrastructure.Services;

public class ShellNavigationService : INavigationService
{
    public async Task GoToRecordsTabAsync()
    {
        await ExecuteNavigationAsync(shell => shell.GoToAsync(AppRoutes.RecordsTab));
    }

    public async Task GoToCaptureTabAsync()
    {
        await ExecuteNavigationAsync(shell => shell.GoToAsync(AppRoutes.CaptureTab));
    }

    public async Task GoToDataCenterTabAsync()
    {
        await ExecuteNavigationAsync(shell => shell.GoToAsync(AppRoutes.DataCenterTab));
    }

    public async Task GoToCardReviewAsync(OcrDraftPayload draft)
    {
        var parameters = new Dictionary<string, object>
        {
            [AppRoutes.DraftPayloadParam] = draft
        };

        await ExecuteNavigationAsync(shell => shell.GoToAsync(AppRoutes.CardReview, parameters));
    }

    public async Task GoToIndividualDetailAsync(Guid recordId)
    {
        await GoToDetailSmartAsync(AppRoutes.IndividualDetail, recordId);
    }

    public async Task GoToFamilyDetailAsync(Guid familyId)
    {
        await GoToDetailSmartAsync(AppRoutes.FamilyDetail, familyId);
    }

    public async Task GoBackAsync()
    {
        await ExecuteNavigationAsync(shell => shell.GoToAsync(".."));
    }

    private static async Task GoToDetailSmartAsync(string targetRoute, Guid targetId)
    {
        var shell = Shell.Current;

        if (shell is null)
        {
            return;
        }

        var stack = shell.Navigation.NavigationStack;
        var currentDetail = stack.Count > 1 ? stack[^1]?.BindingContext as IDetailRecordViewModel : null;
        var previousDetail = stack.Count > 2 ? stack[^2]?.BindingContext as IDetailRecordViewModel : null;

        // 1. Already viewing this exact record
        if (currentDetail is not null && currentDetail.RouteKey == targetRoute && currentDetail.RecordId == targetId)
        {
            return;
        }

        // 2. Target is immediately behind the current page -> pop back to it
        if (previousDetail is not null && previousDetail.RouteKey == targetRoute && previousDetail.RecordId == targetId)
        {
            await ExecuteNavigationAsync(s => s.GoToAsync(".."));
            return;
        }

        // 3. Same detail type, or already 2 detail pages deep -> replace top page in-place
        bool isSameDetailType = currentDetail is not null && currentDetail.RouteKey == targetRoute;
        bool isAtMaxDetailDepth = currentDetail is not null && previousDetail is not null;

        if (isSameDetailType || isAtMaxDetailDepth)
        {
            await ExecuteNavigationAsync(s => s.GoToAsync($"../{targetRoute}?{AppRoutes.RecordIdParam}={targetId}"));
            return;
        }

        // 4. First detail push from a tab, or first cross-link (Family <-> Individual)
        await ExecuteNavigationAsync(s => s.GoToAsync($"{targetRoute}?{AppRoutes.RecordIdParam}={targetId}"));
    }

    private static async Task ExecuteNavigationAsync(Func<Shell, Task> navigateAction)
    {
        var shell = Shell.Current;

        if (shell is null)
        {
            return;
        }

        try
        {
            await navigateAction(shell);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Navigation] Failed: {ex.GetType().Name} - {ex.Message}");
            throw;
        }
    }
}