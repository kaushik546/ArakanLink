using Plugin.Maui.OCR;
using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Infrastructure.Services
{
    public record OcrExtractionOutput(
    bool Success,
    string AllText,
    IReadOnlyList<string> Lines,
    string ElementsDebugLog,
    string LinesDebugLog
);

    public class MauiOcrService
    {
        public async Task<OcrExtractionOutput> RecognizeAsync(byte[] imageBytes)
        {
            var ocrResult = await OcrPlugin.Default.RecognizeTextAsync(imageBytes);

            if (ocrResult is null || !ocrResult.Success)
            {
                return new OcrExtractionOutput(
                    Success: false,
                    AllText: string.Empty,
                    Lines: [],
                    ElementsDebugLog: string.Empty,
                    LinesDebugLog: string.Empty
                );
            }

            var lines = ocrResult.Lines?
                .Select(l => l?.ToString()?.Trim() ?? string.Empty)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToList() ?? [];

            var elementsText = string.Join(
                Environment.NewLine,
                ocrResult.Elements?.Select((el, idx) =>
                    $"{idx + 1} Text: {el.Text}, width: {el.Width}, height: {el.Height}, Confidence: {el.Confidence}")
                ?? []
            );

            var linesText = string.Join(
                Environment.NewLine,
                lines.Select((line, idx) => $"{idx + 1} {line}")
            );

            return new OcrExtractionOutput(
                Success: true,
                AllText: ocrResult.AllText ?? string.Join(" ", lines),
                Lines: lines,
                ElementsDebugLog: elementsText,
                LinesDebugLog: linesText
            );
        }
    }
}
