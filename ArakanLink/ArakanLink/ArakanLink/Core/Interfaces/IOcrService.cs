using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Interfaces
{
    public record OcrExtractionOutput(
    bool Success,
    string AllText,
    IReadOnlyList<string> Lines,
    string ElementsDebugLog,
    string LinesDebugLog
);

    public interface IOcrService
    {
        Task<OcrExtractionOutput> RecognizeAsync(byte[] imageBytes, CancellationToken cancellationToken = default);
    }
}
