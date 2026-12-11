using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Interfaces
{
    public record VaultUnlockResult(
    bool Success,
    string? Message = null,
    bool IsLockedOut = false,
    TimeSpan? RemainingLockout = null
);

    public interface IVaultAuthService
    {
        bool IsUnlocked { get; }
        Task<bool> IsInitializedAsync();
        Task<VaultUnlockResult> SetupPinAsync(string pin);
        Task<VaultUnlockResult> UnlockWithPinAsync(string pin);
        Task<VaultUnlockResult> UnlockWithBiometricsAsync();
        Task<string?> GetDatabaseKeyAsync();
        void LockVault();
    }
}
