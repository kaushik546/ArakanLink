using ArakanLink.Core.Models;

namespace ArakanLink.Core.Interfaces;

public interface INavigationService
{
    Task<NavigationResult> GoToRecordsTabAsync();
    Task<NavigationResult> GoToCaptureTabAsync();
    Task<NavigationResult> GoToDataCenterTabAsync();
    Task<NavigationResult> GoToCardReviewAsync(OcrDraftPayload draft);
    Task<NavigationResult> GoToIndividualDetailAsync(Guid recordId);
    Task<NavigationResult> GoToFamilyDetailAsync(Guid familyId);
    Task<NavigationResult> GoBackAsync();
}