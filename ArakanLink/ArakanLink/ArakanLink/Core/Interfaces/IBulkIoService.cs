using ArakanLink.Core.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Interfaces
{
    public record BulkProgressReport(
    int ProcessedRows,
    int InsertedRows,
    int UpdatedRows,
    int ErrorRows,
    string StatusMessage
);

    public interface IBulkIoService
    {
        Task<BulkImportResult> ImportCsvAsync(
            Stream csvStream,
            IProgress<BulkProgressReport>? progress = null,
            CancellationToken cancellationToken = default);

        Task<BulkImportResult> ImportJsonAsync(
            Stream jsonStream,
            IProgress<BulkProgressReport>? progress = null,
            CancellationToken cancellationToken = default);

        Task ExportIndividualsCsvAsync(
            Stream destinationStream,
            string? campFilter = null,
            IProgress<BulkProgressReport>? progress = null,
            CancellationToken cancellationToken = default);

        Task ExportIndividualsJsonAsync(
            Stream destinationStream,
            string? campFilter = null,
            IProgress<BulkProgressReport>? progress = null,
            CancellationToken cancellationToken = default);
    }
}
