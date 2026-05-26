using PDFtoImage;
using SkiaSharp;
using System.Text.RegularExpressions;
using TesseractOCR;
using TesseractOCR.Enums;
using UglyToad.PdfPig;
using PDFtoImage;
namespace OCR.Services
{
    public class PdfService
    {
        private readonly string _tessDataPath;
        private const int MinTextThreshold = 50;

        public PdfService(IWebHostEnvironment env)
        {
            _tessDataPath = Path.Combine(env.ContentRootPath, "tessdata");
        }

        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".tiff", ".tif" };
        private static readonly string[] PdfExtensions = { ".pdf" };

        /// <summary>
        /// Main entry — routes to correct extractor based on file type
        /// </summary>
        public async Task<string> ExtractTextAsync(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (PdfExtensions.Contains(extension))
                return await ExtractFromPdfAsync(file);

            if (ImageExtensions.Contains(extension))
                return await ExtractFromImageAsync(file);

            throw new NotSupportedException(
                $"File type '{extension}' is not supported. Upload a PDF or image (jpg, jpeg, png, bmp, tiff).");
        }

        // ──────────────────────────────────────────────────────
        // PDF: try native text first per page,
        //      if scanned → convert page to image → Tesseract
        // ──────────────────────────────────────────────────────
        private async Task<string> ExtractFromPdfAsync(IFormFile file)
        {
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            var pdfBytes = ms.ToArray();

            var allText = new List<string>();

            // Try native text extraction first
            using var pdfStream = new MemoryStream(pdfBytes);
            using var document = PdfDocument.Open(pdfStream);

            int pageNumber = 0;
            foreach (var page in document.GetPages())
            {
                var nativeText = page.Text?.Trim() ?? string.Empty;

                if (nativeText.Length >= MinTextThreshold)
                {
                    // ✅ Page has readable native text
                    allText.Add(nativeText);
                }
                else
                {
                    // ⚠️ Scanned/image page → convert to image → OCR
                    var ocrText = await OcrPdfPageAsync(pdfBytes, pageNumber);
                    if (!string.IsNullOrWhiteSpace(ocrText))
                        allText.Add(ocrText);
                }

                pageNumber++;
            }

            return CleanText(string.Join(" ", allText));
        }

        // ──────────────────────────────────────────────────────
        // Convert specific PDF page to image → run Tesseract OCR
        // ──────────────────────────────────────────────────────
        private async Task<string> OcrPdfPageAsync(byte[] pdfBytes, int pageIndex)
        {
            await Task.Yield();

            // Convert PDF page to SKBitmap image at 300 DPI
            var pageImages = Conversion.ToImages(new MemoryStream(pdfBytes));

            var images = pageImages.ToList();

            if (pageIndex >= images.Count)
                return string.Empty;

            var bitmap = images[pageIndex];

            // Convert SKBitmap to PNG bytes for Tesseract
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            var imageBytes = data.ToArray();

            return RunOcr(imageBytes);
        }

        // ──────────────────────────────────────────────────────
        // IMAGE file: direct Tesseract OCR
        // ──────────────────────────────────────────────────────
        private async Task<string> ExtractFromImageAsync(IFormFile file)
        {
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            return await Task.FromResult(CleanText(RunOcr(ms.ToArray())));
        }

        // ──────────────────────────────────────────────────────
        // Tesseract OCR core — processes image bytes
        // ──────────────────────────────────────────────────────
        private string RunOcr(byte[] imageBytes)
        {
            using var engine = new Engine(_tessDataPath, Language.English, EngineMode.Default);
            using var img = TesseractOCR.Pix.Image.LoadFromMemory(imageBytes);
            using var page = engine.Process(img);
            return page.Text ?? string.Empty;
        }

        // ──────────────────────────────────────────────────────
        // Text Cleaning
        // ──────────────────────────────────────────────────────
        private static string CleanText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            text = Regex.Replace(text, @"[^\u0000-\u007F]+", " ");
            text = Regex.Replace(text, @"\s+", " ");
            return text.Trim();
        }
    }
}