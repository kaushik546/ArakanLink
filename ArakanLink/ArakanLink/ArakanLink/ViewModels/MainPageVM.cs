using Plugin.Maui.OCR;
using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.ViewModels
{
    public class MainPageVM : BaseViewModel
    {
        public MainPageVM()
        {
            Title = "Home";
        }        

        private string _linesText;
        public string LinesText { get => _linesText; set => SetProperty(ref _linesText, value); }

        public Command UploadSmartCardCommand => new Command(async () => await Task.Run( async () => await UploadSmartCard()));

        public async Task IncrementCount()
        {
            ;
        }

        private async Task UploadSmartCard()
        {
            try
            {
                var pickResult = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions()
                {
                    SelectionLimit = 1,
                    Title = "Select a photo"
                });

                if (pickResult != null)
                {
                    using var imageAsStream = await pickResult.FirstOrDefault().OpenReadAsync();
                    var imageAsBytes = new byte[imageAsStream.Length];
                    await imageAsStream.ReadAsync(imageAsBytes);

                    var ocrResult = await OcrPlugin.Default.RecognizeTextAsync(imageAsBytes);

                    if (!ocrResult.Success)
                    {
                        System.Diagnostics.Debug.WriteLine("No OCR possible");
                        return;
                    }

                    string elementsText = string.Empty;

                    if (ocrResult?.Elements?.Count() > 0)
                    {
                        foreach (var element in ocrResult.Elements)
                        {
                            elementsText += $"{ocrResult.Elements.IndexOf(element) + 1} Text: {element.Text}, width: {element.Width}, height: {element.Height}, Confidence: {element.Confidence}" + '\n';
                        }
                    }

                    if (ocrResult?.Lines?.Count() > 0)
                    {
                        foreach(var line in ocrResult.Lines)
                        {
                            LinesText += $"{ocrResult.Lines.IndexOf(line) + 1} {line}" + '\n';
                        }
                    }

                    System.Diagnostics.Debug.WriteLine("OCR Result Elements: {0}", elementsText);
                    System.Diagnostics.Debug.WriteLine("OCR Result Lines: {0}", LinesText);
                    System.Diagnostics.Debug.WriteLine("OCR Result: {0}", ocrResult.AllText);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error: {ex.Message}");                
            }
        }
    }
}
