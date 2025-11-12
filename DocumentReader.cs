using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OfficeOpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using DocumentFormat.OpenXml.Presentation;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;

namespace AgentAssistant
{
    /// <summary>
    /// 다양한 문서 형식을 읽는 클래스
    /// </summary>
    public static class DocumentReader
    {
        // EPPlus 라이센스 초기화 플래그
        private static bool _epPlusInitialized = false;
        private static readonly object _initLock = new object();

        /// <summary>
        /// EPPlus 라이센스 초기화
        /// </summary>
        private static void EnsureEPPlusLicense()
        {
            if (!_epPlusInitialized)
            {
                lock (_initLock)
                {
                    if (!_epPlusInitialized)
                    {
                        try
                        {
                            // EPPlus 7.x 라이센스 설정
                            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                            _epPlusInitialized = true;
                            System.Diagnostics.Debug.WriteLine("✅ EPPlus 라이센스 설정 완료 (NonCommercial)");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"⚠️ EPPlus 라이센스 설정 오류: {ex.Message}");
                            // 오류를 던지지 않고 계속 진행 시도
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 문서 읽기 (자동 형식 감지)
        /// </summary>
        public static async Task<string> ReadDocumentAsync(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    return $"❌ 파일을 찾을 수 없습니다: {filePath}";
                }

                var extension = Path.GetExtension(filePath).ToLower();

                return extension switch
                {
                    ".xlsx" or ".xls" => await ReadExcelAsync(filePath),
                    ".docx" => await ReadWordAsync(filePath),
                    ".pptx" => await ReadPowerPointAsync(filePath),
                    ".pdf" => await ReadPdfAsync(filePath),
                    ".hwp" => await ReadHwpAsync(filePath),
                    _ => $"❌ 지원되지 않는 파일 형식입니다: {extension}\n\n지원 형식: .xlsx, .xls, .docx, .pptx, .pdf, .hwp"
                };
            }
            catch (Exception ex)
            {
                return $"❌ 문서 읽기 오류: {ex.Message}";
            }
        }

        /// <summary>
        /// 엑셀 파일 읽기
        /// </summary>
        public static async Task<string> ReadExcelAsync(string filePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // EPPlus 라이센스 확인 및 설정
                    EnsureEPPlusLicense();
                    
                    using (var package = new ExcelPackage(new FileInfo(filePath)))
                    {
                        var result = new StringBuilder();
                        result.AppendLine($"📊 엑셀 파일: {Path.GetFileName(filePath)}");
                        result.AppendLine($"시트 개수: {package.Workbook.Worksheets.Count}\n");

                        foreach (var worksheet in package.Workbook.Worksheets)
                        {
                            result.AppendLine($"📄 시트: {worksheet.Name}");
                            result.AppendLine($"크기: {worksheet.Dimension?.Rows ?? 0}행 x {worksheet.Dimension?.Columns ?? 0}열\n");

                            if (worksheet.Dimension != null)
                            {
                                var rowCount = worksheet.Dimension.Rows; // 모든 행 읽기
                                var colCount = worksheet.Dimension.Columns; // 모든 열 읽기

                                // 헤더 (첫 번째 행)
                                for (int col = 1; col <= colCount; col++)
                                {
                                    var cell = worksheet.Cells[1, col];
                                    result.Append($"{cell.Text}\t");
                                }
                                result.AppendLine();
                                result.AppendLine(new string('-', 80));

                                // 데이터 행
                                for (int row = 2; row <= rowCount; row++)
                                {
                                    for (int col = 1; col <= colCount; col++)
                                    {
                                        var cell = worksheet.Cells[row, col];
                                        result.Append($"{cell.Text}\t");
                                    }
                                    result.AppendLine();
                                }
                            }

                            result.AppendLine();
                        }

                        return result.ToString();
                    }
                }
                catch (Exception ex)
                {
                    return $"❌ 엑셀 읽기 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// Word 문서 읽기
        /// </summary>
        public static async Task<string> ReadWordAsync(string filePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using (var doc = WordprocessingDocument.Open(filePath, false))
                    {
                        var body = doc.MainDocumentPart?.Document.Body;
                        if (body == null)
                        {
                            return "❌ Word 문서 내용을 찾을 수 없습니다.";
                        }

                        var result = new StringBuilder();
                        result.AppendLine($"📝 Word 문서: {Path.GetFileName(filePath)}\n");

                        // 단락 추출
                        foreach (var paragraph in body.Elements<Paragraph>())
                        {
                            var text = paragraph.InnerText;
                            if (!string.IsNullOrWhiteSpace(text))
                            {
                                result.AppendLine(text);
                            }
                        }

                        // 표 추출
                        var tables = body.Elements<Table>();
                        if (tables.Any())
                        {
                            result.AppendLine("\n📊 표:");
                            foreach (var table in tables)
                            {
                                result.AppendLine(new string('-', 80));
                                foreach (var row in table.Elements<TableRow>())
                                {
                                    foreach (var cell in row.Elements<TableCell>())
                                    {
                                        result.Append($"{cell.InnerText}\t");
                                    }
                                    result.AppendLine();
                                }
                                result.AppendLine();
                            }
                        }

                        return result.ToString();
                    }
                }
                catch (Exception ex)
                {
                    return $"❌ Word 읽기 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// PowerPoint 읽기
        /// </summary>
        public static async Task<string> ReadPowerPointAsync(string filePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using (var ppt = PresentationDocument.Open(filePath, false))
                    {
                        var presentationPart = ppt.PresentationPart;
                        if (presentationPart == null)
                        {
                            return "❌ PowerPoint 내용을 찾을 수 없습니다.";
                        }

                        var result = new StringBuilder();
                        result.AppendLine($"📊 PowerPoint: {Path.GetFileName(filePath)}\n");

                        var slides = presentationPart.SlideParts.ToList();
                        result.AppendLine($"슬라이드 개수: {slides.Count}\n");

                        int slideNumber = 1;
                        foreach (var slidePart in slides)
                        {
                            result.AppendLine($"--- 슬라이드 {slideNumber} ---");

                            // 슬라이드 텍스트 추출
                            if (slidePart.Slide != null)
                            {
                                var texts = slidePart.Slide.Descendants<DocumentFormat.OpenXml.Drawing.Text>();
                                foreach (var text in texts)
                                {
                                    if (!string.IsNullOrWhiteSpace(text.Text))
                                    {
                                        result.AppendLine(text.Text);
                                    }
                                }
                            }

                            // 노트 추출
                            if (slidePart.NotesSlidePart != null)
                            {
                                var noteTexts = slidePart.NotesSlidePart.NotesSlide
                                    .Descendants<DocumentFormat.OpenXml.Drawing.Text>();
                                
                                if (noteTexts.Any())
                                {
                                    result.AppendLine("\n📝 발표자 노트:");
                                    foreach (var text in noteTexts)
                                    {
                                        if (!string.IsNullOrWhiteSpace(text.Text))
                                        {
                                            result.AppendLine(text.Text);
                                        }
                                    }
                                }
                            }

                            result.AppendLine();
                            slideNumber++;
                        }

                        return result.ToString();
                    }
                }
                catch (Exception ex)
                {
                    return $"❌ PowerPoint 읽기 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// PDF 읽기
        /// </summary>
        public static async Task<string> ReadPdfAsync(string filePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using (var pdfReader = new PdfReader(filePath))
                    using (var pdfDocument = new PdfDocument(pdfReader))
                    {
                        var result = new StringBuilder();
                        result.AppendLine($"📄 PDF 문서: {Path.GetFileName(filePath)}");
                        result.AppendLine($"페이지 수: {pdfDocument.GetNumberOfPages()}\n");

                        var maxPages = Math.Min(pdfDocument.GetNumberOfPages(), 50); // 최대 50페이지

                        for (int i = 1; i <= maxPages; i++)
                        {
                            result.AppendLine($"--- 페이지 {i} ---");
                            
                            var page = pdfDocument.GetPage(i);
                            var strategy = new SimpleTextExtractionStrategy();
                            var text = PdfTextExtractor.GetTextFromPage(page, strategy);
                            
                            result.AppendLine(text);
                            result.AppendLine();
                        }

                        if (pdfDocument.GetNumberOfPages() > 50)
                        {
                            result.AppendLine($"\n... 외 {pdfDocument.GetNumberOfPages() - 50}페이지 생략");
                        }

                        return result.ToString();
                    }
                }
                catch (Exception ex)
                {
                    return $"❌ PDF 읽기 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// 한글(HWP) 파일 읽기
        /// </summary>
        public static async Task<string> ReadHwpAsync(string filePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // HWP는 복합 문서 형식 (OLE2)
                    // 완벽한 파싱은 어렵지만 기본 텍스트 추출 시도
                    
                    var result = new StringBuilder();
                    result.AppendLine($"📄 한글 문서: {Path.GetFileName(filePath)}");
                    result.AppendLine();
                    result.AppendLine("⚠️ 주의: 한글 파일은 제한적으로 지원됩니다.");
                    result.AppendLine("복잡한 서식, 표, 이미지는 추출되지 않을 수 있습니다.\n");

                    // 바이너리 파일에서 텍스트 추출 시도
                    var bytes = File.ReadAllBytes(filePath);
                    var text = ExtractTextFromHwp(bytes);

                    if (string.IsNullOrWhiteSpace(text))
                    {
                        result.AppendLine("❌ 텍스트를 추출할 수 없습니다.");
                        result.AppendLine("\n대안:");
                        result.AppendLine("1. 한글 프로그램에서 파일을 열어 .docx 또는 .txt로 저장");
                        result.AppendLine("2. 변환된 파일을 다시 읽기");
                    }
                    else
                    {
                        result.AppendLine("추출된 텍스트:\n");
                        result.AppendLine(text);
                    }

                    return result.ToString();
                }
                catch (Exception ex)
                {
                    return $"❌ 한글 파일 읽기 오류: {ex.Message}\n\n" +
                           "한글 파일을 .docx 또는 .txt로 변환하여 다시 시도해주세요.";
                }
            });
        }

        /// <summary>
        /// HWP 바이너리에서 텍스트 추출 (기본적인 방법)
        /// </summary>
        private static string ExtractTextFromHwp(byte[] bytes)
        {
            try
            {
                // HWP 5.0 이상은 ZIP 기반
                // 간단한 텍스트 추출 시도
                var text = new StringBuilder();
                
                // UTF-16LE로 읽기 시도
                for (int i = 0; i < bytes.Length - 1; i++)
                {
                    // 한글 유니코드 범위 (가-힣: U+AC00 ~ U+D7A3)
                    // 영문, 숫자, 기본 문장 부호
                    if (bytes[i] >= 0x20 && bytes[i] < 0x7F)
                    {
                        text.Append((char)bytes[i]);
                    }
                    else if (i + 1 < bytes.Length)
                    {
                        int unicode = bytes[i] | (bytes[i + 1] << 8);
                        if (unicode >= 0xAC00 && unicode <= 0xD7A3) // 한글
                        {
                            text.Append((char)unicode);
                            i++; // 2바이트 처리
                        }
                    }
                }

                var result = text.ToString();
                
                // 의미있는 텍스트만 추출 (최소 10자 이상의 연속된 텍스트)
                var lines = result.Split(new[] { '\0', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(line => line.Length >= 3)
                    .Select(line => line.Trim())
                    .Where(line => !string.IsNullOrWhiteSpace(line));

                return string.Join("\n", lines);
            }
            catch
            {
                return "";
            }
        }
    }
}



