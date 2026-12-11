using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Models
{
    public record BulkImportRowError(int RowNumber, string Identifier, string Reason);

    public class BulkImportResult
    {
        public int ProcessedCount { get; set; }
        public int InsertedCount { get; set; }
        public int UpdatedCount { get; set; }
        public int ErrorCount => Errors.Count;
        public TimeSpan Elapsed { get; set; }
        public string? ErrorReportFilePath { get; set; }
        public List<BulkImportRowError> Errors { get; set; } = new();
    }
}
