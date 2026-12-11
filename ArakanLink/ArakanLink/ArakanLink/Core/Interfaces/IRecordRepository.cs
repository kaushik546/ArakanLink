using ArakanLink.Core.Entities;
using ArakanLink.Core.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Interfaces
{
    public interface IRecordRepository
    {
        Task<int> GetTotalIndividualCountAsync(CancellationToken cancellationToken = default);
        Task<int> GetTotalFamilyCountAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<IndividualRecord>> GetRecentIndividualsAsync(int limit = 20, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<IndividualRecord>> SearchIndividualsAsync(SearchFilter filter, CancellationToken cancellationToken = default);

        Task<IndividualRecord?> GetIndividualByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<IndividualRecord?> GetIndividualByProGresAsync(string individualProGresNo, CancellationToken cancellationToken = default);
        Task<IndividualRecord?> GetIndividualByMohaAsync(string mohaNo, CancellationToken cancellationToken = default);
        Task<IndividualRecord?> GetIndividualWithFamilyAsync(Guid id, CancellationToken cancellationToken = default);

        Task<FamilyAttestation?> GetFamilyByFcnAsync(string fcnNo, bool includeMembers = true, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<FamilyAttestation>> GetFamiliesAsync(string? campFilter = null, int pageIndex = 0, int pageSize = 50, CancellationToken cancellationToken = default);

        Task<Guid> UpsertIndividualAsync(IndividualRecord record, string auditAction = "CREATE", CancellationToken cancellationToken = default);
        Task<Guid> UpsertFamilyAttestationAsync(FamilyAttestation family, IEnumerable<IndividualRecord>? members = null, string auditAction = "CREATE", CancellationToken cancellationToken = default);

        Task<bool> SoftDeleteIndividualAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> SoftDeleteFamilyAsync(Guid id, CancellationToken cancellationToken = default);

        Task OptimizeDatabaseAsync(CancellationToken cancellationToken = default);
    }
}
