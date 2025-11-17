using System;
using System.Collections.Generic;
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
        
        // 토큰 임계값 (50,000 토큰 = 약 200,000자)
        private const int TokenThreshold = 50000;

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
        /// 토큰 수 추정 (1 토큰 ≈ 4자)
        /// </summary>
        private static int EstimateTokenCount(string content)
        {
            if (string.IsNullOrEmpty(content))
                return 0;
            
            return content.Length / 4;
        }

        /// <summary>
        /// CSV 파일 요약 생성
        /// </summary>
        private static async Task<string> GenerateCsvSummary(string filePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var result = new StringBuilder();
                    result.AppendLine($"📊 CSV 파일: {Path.GetFileName(filePath)}");
                    result.AppendLine($"⚠️ 파일이 너무 커서 요약만 제공합니다.\n");

                    // 파일 읽기
                    string[] lines;
                    try
                    {
                        lines = File.ReadAllLines(filePath, Encoding.UTF8);
                    }
                    catch
                    {
                        try
                        {
                            var euckr = Encoding.GetEncoding("EUC-KR");
                            lines = File.ReadAllLines(filePath, euckr);
                        }
                        catch
                        {
                            lines = File.ReadAllLines(filePath);
                        }
                    }

                    if (lines.Length == 0)
                        return "❌ CSV 파일이 비어있습니다.";

                    result.AppendLine($"총 행: {lines.Length:N0}");

                    // 헤더 파싱
                    var headers = ParseCsvLine(lines[0]);
                    result.AppendLine($"총 열: {headers.Length}\n");

                    result.AppendLine("[열 정보]");
                    for (int i = 0; i < headers.Length && i < 50; i++) // 최대 50개 열만 표시
                    {
                        result.AppendLine($"  {i + 1}. {headers[i]}");
                    }
                    if (headers.Length > 50)
                    {
                        result.AppendLine($"  ... 외 {headers.Length - 50}개 열 생략");
                    }

                    // 샘플 데이터 (처음 5행)
                    result.AppendLine("\n[샘플 데이터 - 처음 5행]");
                    result.AppendLine(string.Join("\t", headers));
                    result.AppendLine(new string('-', 80));
                    
                    int sampleRows = Math.Min(6, lines.Length); // 헤더 + 5행
                    for (int i = 1; i < sampleRows; i++)
                    {
                        var fields = ParseCsvLine(lines[i]);
                        result.AppendLine(string.Join("\t", fields));
                    }

                    // 샘플 데이터 (마지막 3행)
                    if (lines.Length > 10)
                    {
                        result.AppendLine("\n[샘플 데이터 - 마지막 3행]");
                        for (int i = Math.Max(1, lines.Length - 3); i < lines.Length; i++)
                        {
                            var fields = ParseCsvLine(lines[i]);
                            result.AppendLine(string.Join("\t", fields));
                        }
                    }

                    result.AppendLine($"\n💡 구체적인 데이터 조회가 필요하면 query_data_file 도구를 사용하세요.");
                    result.AppendLine($"   파일 경로: {filePath}");

                    return result.ToString();
                }
                catch (Exception ex)
                {
                    return $"❌ CSV 요약 생성 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// Excel 파일 요약 생성
        /// </summary>
        private static async Task<string> GenerateExcelSummary(string filePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    EnsureEPPlusLicense();
                    
                    using (var package = new ExcelPackage(new FileInfo(filePath)))
                    {
                        var result = new StringBuilder();
                        result.AppendLine($"📊 엑셀 파일: {Path.GetFileName(filePath)}");
                        result.AppendLine($"⚠️ 파일이 너무 커서 요약만 제공합니다.\n");
                        result.AppendLine($"시트 개수: {package.Workbook.Worksheets.Count}\n");

                        foreach (var worksheet in package.Workbook.Worksheets)
                        {
                            result.AppendLine($"📄 시트: {worksheet.Name}");
                            result.AppendLine($"크기: {worksheet.Dimension?.Rows ?? 0:N0}행 x {worksheet.Dimension?.Columns ?? 0}열");

                            if (worksheet.Dimension != null)
                            {
                                var rowCount = worksheet.Dimension.Rows;
                                var colCount = worksheet.Dimension.Columns;

                                // 헤더
                                result.AppendLine("\n[열 정보]");
                                for (int col = 1; col <= Math.Min(colCount, 30); col++)
                                {
                                    var cell = worksheet.Cells[1, col];
                                    result.AppendLine($"  {col}. {cell.Text}");
                                }
                                if (colCount > 30)
                                {
                                    result.AppendLine($"  ... 외 {colCount - 30}개 열 생략");
                                }

                                // 샘플 데이터 (처음 5행)
                                result.AppendLine("\n[샘플 데이터 - 처음 5행]");
                                int sampleRows = Math.Min(6, rowCount);
                                for (int row = 1; row < sampleRows; row++)
                                {
                                    var rowData = new List<string>();
                                    for (int col = 1; col <= Math.Min(colCount, 10); col++)
                                    {
                                        rowData.Add(worksheet.Cells[row, col].Text);
                                    }
                                    result.AppendLine(string.Join("\t", rowData));
                                }
                            }

                            result.AppendLine();
                        }

                        result.AppendLine($"💡 구체적인 데이터 조회가 필요하면 query_data_file 도구를 사용하세요.");
                        result.AppendLine($"   파일 경로: {filePath}");

                        return result.ToString();
                    }
                }
                catch (Exception ex)
                {
                    return $"❌ Excel 요약 생성 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// PDF 파일 요약 생성
        /// </summary>
        private static async Task<string> GeneratePdfSummary(string filePath)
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
                        result.AppendLine($"⚠️ 문서가 너무 커서 요약만 제공합니다.\n");
                        result.AppendLine($"페이지 수: {pdfDocument.GetNumberOfPages()}\n");

                        // 처음 3페이지 샘플
                        result.AppendLine("[샘플 - 처음 3페이지]");
                        int samplePages = Math.Min(3, pdfDocument.GetNumberOfPages());
                        for (int i = 1; i <= samplePages; i++)
                        {
                            result.AppendLine($"\n--- 페이지 {i} ---");
                            var page = pdfDocument.GetPage(i);
                            var strategy = new SimpleTextExtractionStrategy();
                            var text = PdfTextExtractor.GetTextFromPage(page, strategy);
                            
                            // 처음 500자만
                            if (text.Length > 500)
                                text = text.Substring(0, 500) + "...";
                            
                            result.AppendLine(text);
                        }

                        // 마지막 페이지 샘플
                        if (pdfDocument.GetNumberOfPages() > 5)
                        {
                            result.AppendLine($"\n[샘플 - 마지막 페이지]");
                            result.AppendLine($"\n--- 페이지 {pdfDocument.GetNumberOfPages()} ---");
                            var page = pdfDocument.GetPage(pdfDocument.GetNumberOfPages());
                            var strategy = new SimpleTextExtractionStrategy();
                            var text = PdfTextExtractor.GetTextFromPage(page, strategy);
                            
                            if (text.Length > 500)
                                text = text.Substring(0, 500) + "...";
                            
                            result.AppendLine(text);
                        }

                        result.AppendLine($"\n💡 특정 페이지나 내용이 필요하면 query_document 도구를 사용하세요.");
                        result.AppendLine($"   파일 경로: {filePath}");
                        result.AppendLine($"   페이지 범위: 1-{pdfDocument.GetNumberOfPages()}");

                        return result.ToString();
                    }
                }
                catch (Exception ex)
                {
                    return $"❌ PDF 요약 생성 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// Word 파일 요약 생성
        /// </summary>
        private static async Task<string> GenerateWordSummary(string filePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using (var doc = WordprocessingDocument.Open(filePath, false))
                    {
                        var body = doc.MainDocumentPart?.Document.Body;
                        if (body == null)
                            return "❌ Word 문서 내용을 찾을 수 없습니다.";

                        var result = new StringBuilder();
                        result.AppendLine($"📝 Word 문서: {Path.GetFileName(filePath)}");
                        result.AppendLine($"⚠️ 문서가 너무 커서 요약만 제공합니다.\n");

                        var paragraphs = body.Elements<Paragraph>().Where(p => !string.IsNullOrWhiteSpace(p.InnerText)).ToList();
                        result.AppendLine($"단락 수: {paragraphs.Count}");
                        
                        var tables = body.Elements<Table>().ToList();
                        result.AppendLine($"표 개수: {tables.Count}\n");

                        // 처음 10개 단락 샘플
                        result.AppendLine("[샘플 - 처음 10개 단락]");
                        int sampleCount = Math.Min(10, paragraphs.Count);
                        for (int i = 0; i < sampleCount; i++)
                        {
                            var text = paragraphs[i].InnerText;
                            if (text.Length > 200)
                                text = text.Substring(0, 200) + "...";
                            result.AppendLine(text);
                        }

                        // 마지막 5개 단락 샘플
                        if (paragraphs.Count > 15)
                        {
                            result.AppendLine("\n[샘플 - 마지막 5개 단락]");
                            for (int i = Math.Max(0, paragraphs.Count - 5); i < paragraphs.Count; i++)
                            {
                                var text = paragraphs[i].InnerText;
                                if (text.Length > 200)
                                    text = text.Substring(0, 200) + "...";
                                result.AppendLine(text);
                            }
                        }

                        result.AppendLine($"\n💡 특정 내용이 필요하면 query_document 도구를 사용하세요.");
                        result.AppendLine($"   파일 경로: {filePath}");

                        return result.ToString();
                    }
                }
                catch (Exception ex)
                {
                    return $"❌ Word 요약 생성 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// PowerPoint 파일 요약 생성
        /// </summary>
        private static async Task<string> GeneratePowerPointSummary(string filePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using (var ppt = PresentationDocument.Open(filePath, false))
                    {
                        var presentationPart = ppt.PresentationPart;
                        if (presentationPart == null)
                            return "❌ PowerPoint 내용을 찾을 수 없습니다.";

                        var result = new StringBuilder();
                        result.AppendLine($"📊 PowerPoint: {Path.GetFileName(filePath)}");
                        result.AppendLine($"⚠️ 문서가 너무 커서 요약만 제공합니다.\n");

                        var slides = presentationPart.SlideParts.ToList();
                        result.AppendLine($"슬라이드 개수: {slides.Count}\n");

                        // 처음 5개 슬라이드 샘플
                        result.AppendLine("[샘플 - 처음 5개 슬라이드]");
                        int sampleCount = Math.Min(5, slides.Count);
                        for (int i = 0; i < sampleCount; i++)
                        {
                            result.AppendLine($"\n--- 슬라이드 {i + 1} ---");
                            if (slides[i].Slide != null)
                            {
                                var texts = slides[i].Slide.Descendants<DocumentFormat.OpenXml.Drawing.Text>()
                                    .Select(t => t.Text)
                                    .Where(t => !string.IsNullOrWhiteSpace(t))
                                    .Take(10);
                                
                                foreach (var text in texts)
                                {
                                    result.AppendLine(text);
                                }
                            }
                        }

                        // 마지막 슬라이드 샘플
                        if (slides.Count > 7)
                        {
                            result.AppendLine($"\n[샘플 - 마지막 슬라이드]");
                            result.AppendLine($"\n--- 슬라이드 {slides.Count} ---");
                            if (slides[slides.Count - 1].Slide != null)
                            {
                                var texts = slides[slides.Count - 1].Slide.Descendants<DocumentFormat.OpenXml.Drawing.Text>()
                                    .Select(t => t.Text)
                                    .Where(t => !string.IsNullOrWhiteSpace(t))
                                    .Take(10);
                                
                                foreach (var text in texts)
                                {
                                    result.AppendLine(text);
                                }
                            }
                        }

                        result.AppendLine($"\n💡 특정 슬라이드가 필요하면 query_document 도구를 사용하세요.");
                        result.AppendLine($"   파일 경로: {filePath}");
                        result.AppendLine($"   슬라이드 범위: 1-{slides.Count}");

                        return result.ToString();
                    }
                }
                catch (Exception ex)
                {
                    return $"❌ PowerPoint 요약 생성 오류: {ex.Message}";
                }
            });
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
                    ".csv" => await ReadCsvAsync(filePath),
                    ".txt" => await ReadTextAsync(filePath),
                    ".docx" => await ReadWordAsync(filePath),
                    ".pptx" => await ReadPowerPointAsync(filePath),
                    ".pdf" => await ReadPdfAsync(filePath),
                    ".hwp" => await ReadHwpAsync(filePath),
                    _ => $"❌ 지원되지 않는 파일 형식입니다: {extension}\n\n지원 형식: .xlsx, .xls, .csv, .txt, .docx, .pptx, .pdf, .hwp"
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
            // 먼저 파일 크기로 토큰 추정
            var fileInfo = new FileInfo(filePath);
            var estimatedTokens = (int)(fileInfo.Length / 4);
            
            // 토큰 임계값 초과 시 요약만 반환
            if (estimatedTokens > TokenThreshold)
            {
                return await GenerateExcelSummary(filePath);
            }

            // 토큰 임계값 이하면 전체 내용 읽기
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
                            result.AppendLine($"크기: {worksheet.Dimension?.Rows ?? 0:N0}행 x {worksheet.Dimension?.Columns ?? 0}열\n");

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
        /// 텍스트 파일 읽기
        /// </summary>
        public static async Task<string> ReadTextAsync(string filePath)
        {
            // 먼저 파일 크기로 토큰 추정
            var fileInfo = new FileInfo(filePath);
            var estimatedTokens = (int)(fileInfo.Length / 4);
            
            // 토큰 임계값 초과 시 일부만 읽기
            if (estimatedTokens > TokenThreshold)
            {
                return await Task.Run(() =>
                {
                    try
                    {
                        var result = new StringBuilder();
                        result.AppendLine($"📄 텍스트 파일: {Path.GetFileName(filePath)}");
                        result.AppendLine($"⚠️ 파일이 너무 큽니다. 처음 200,000자만 표시합니다.\n");

                        // 파일 읽기 (UTF-8, EUC-KR 자동 감지)
                        string content;
                        try
                        {
                            content = File.ReadAllText(filePath, Encoding.UTF8);
                        }
                        catch
                        {
                            try
                            {
                                var euckr = Encoding.GetEncoding("EUC-KR");
                                content = File.ReadAllText(filePath, euckr);
                            }
                            catch
                            {
                                content = File.ReadAllText(filePath);
                            }
                        }

                        // 처음 200,000자만 표시
                        if (content.Length > 200000)
                        {
                            result.AppendLine(content.Substring(0, 200000));
                            result.AppendLine($"\n... 외 {content.Length - 200000:N0}자 생략됨 ...");
                        }
                        else
                        {
                            result.AppendLine(content);
                        }

                        return result.ToString();
                    }
                    catch (Exception ex)
                    {
                        return $"❌ 텍스트 파일 읽기 오류: {ex.Message}";
                    }
                });
            }

            // 토큰 임계값 이하면 전체 내용 읽기
            return await Task.Run(() =>
            {
                try
                {
                    var result = new StringBuilder();
                    result.AppendLine($"📄 텍스트 파일: {Path.GetFileName(filePath)}\n");

                    // 파일 읽기 (UTF-8, EUC-KR 자동 감지)
                    string content;
                    try
                    {
                        content = File.ReadAllText(filePath, Encoding.UTF8);
                    }
                    catch
                    {
                        try
                        {
                            var euckr = Encoding.GetEncoding("EUC-KR");
                            content = File.ReadAllText(filePath, euckr);
                        }
                        catch
                        {
                            content = File.ReadAllText(filePath);
                        }
                    }

                    result.AppendLine(content);
                    return result.ToString();
                }
                catch (Exception ex)
                {
                    return $"❌ 텍스트 파일 읽기 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// CSV 파일 읽기
        /// </summary>
        public static async Task<string> ReadCsvAsync(string filePath)
        {
            // 먼저 파일 크기로 토큰 추정
            var fileInfo = new FileInfo(filePath);
            var estimatedTokens = (int)(fileInfo.Length / 4); // 대략적인 추정
            
            // 토큰 임계값 초과 시 요약만 반환
            if (estimatedTokens > TokenThreshold)
            {
                return await GenerateCsvSummary(filePath);
            }

            // 토큰 임계값 이하면 전체 내용 읽기
            return await Task.Run(() =>
            {
                try
                {
                    var result = new StringBuilder();
                    result.AppendLine($"📊 CSV 파일: {Path.GetFileName(filePath)}\n");

                    // CSV 파일 읽기 (UTF-8, EUC-KR 자동 감지)
                    string[] lines;
                    try
                    {
                        // UTF-8로 시도
                        lines = File.ReadAllLines(filePath, Encoding.UTF8);
                    }
                    catch
                    {
                        try
                        {
                            // EUC-KR로 재시도 (한글 Windows 기본 인코딩)
                            var euckr = Encoding.GetEncoding("EUC-KR");
                            lines = File.ReadAllLines(filePath, euckr);
                        }
                        catch
                        {
                            // 기본 인코딩으로 최종 시도
                            lines = File.ReadAllLines(filePath);
                        }
                    }

                    if (lines.Length == 0)
                    {
                        return "❌ CSV 파일이 비어있습니다.";
                    }

                    result.AppendLine($"총 {lines.Length:N0}행\n");

                    // CSV 파싱 및 표시
                    int rowCount = 0;
                    foreach (var line in lines)
                    {
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        // 간단한 CSV 파싱 (쉼표로 분리)
                        var fields = ParseCsvLine(line);
                        result.AppendLine(string.Join("\t", fields));

                        rowCount++;

                        // 헤더 다음에 구분선 추가
                        if (rowCount == 1)
                        {
                            result.AppendLine(new string('-', 80));
                        }
                    }

                    return result.ToString();
                }
                catch (Exception ex)
                {
                    return $"❌ CSV 읽기 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// CSV 라인 파싱 (따옴표 처리 포함)
        /// </summary>
        private static string[] ParseCsvLine(string line)
        {
            var fields = new System.Collections.Generic.List<string>();
            var currentField = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        // 이스케이프된 따옴표 ("")
                        currentField.Append('"');
                        i++; // 다음 따옴표 건너뛰기
                    }
                    else
                    {
                        // 따옴표 시작/종료
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    // 필드 구분자
                    fields.Add(currentField.ToString().Trim());
                    currentField.Clear();
                }
                else
                {
                    currentField.Append(c);
                }
            }

            // 마지막 필드 추가
            fields.Add(currentField.ToString().Trim());

            return fields.ToArray();
        }

        /// <summary>
        /// Word 문서 읽기
        /// </summary>
        public static async Task<string> ReadWordAsync(string filePath)
        {
            // 먼저 파일 크기로 토큰 추정
            var fileInfo = new FileInfo(filePath);
            var estimatedTokens = (int)(fileInfo.Length / 4);
            
            // 토큰 임계값 초과 시 요약만 반환
            if (estimatedTokens > TokenThreshold)
            {
                return await GenerateWordSummary(filePath);
            }

            // 토큰 임계값 이하면 전체 내용 읽기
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
            // 먼저 파일 크기로 토큰 추정
            var fileInfo = new FileInfo(filePath);
            var estimatedTokens = (int)(fileInfo.Length / 4);
            
            // 토큰 임계값 초과 시 요약만 반환
            if (estimatedTokens > TokenThreshold)
            {
                return await GeneratePowerPointSummary(filePath);
            }

            // 토큰 임계값 이하면 전체 내용 읽기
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
            // 먼저 파일 크기로 토큰 추정
            var fileInfo = new FileInfo(filePath);
            var estimatedTokens = (int)(fileInfo.Length / 4);
            
            // 토큰 임계값 초과 시 요약만 반환
            if (estimatedTokens > TokenThreshold)
            {
                return await GeneratePdfSummary(filePath);
            }

            // 토큰 임계값 이하면 전체 내용 읽기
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

        /// <summary>
        /// 데이터 파일 쿼리 (CSV/Excel)
        /// </summary>
        public static async Task<string> QueryDataFile(
            string filePath,
            string operation,
            string columnName = null,
            string condition = null,
            int? startRow = null,
            int? endRow = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var extension = Path.GetExtension(filePath).ToLower();
                    
                    if (extension == ".csv")
                    {
                        return QueryCsvFile(filePath, operation, columnName, condition, startRow, endRow);
                    }
                    else if (extension == ".xlsx" || extension == ".xls")
                    {
                        return QueryExcelFile(filePath, operation, columnName, condition, startRow, endRow);
                    }
                    else
                    {
                        return $"❌ 지원되지 않는 파일 형식: {extension}";
                    }
                }
                catch (Exception ex)
                {
                    return $"❌ 데이터 쿼리 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// CSV 파일 쿼리
        /// </summary>
        private static string QueryCsvFile(
            string filePath,
            string operation,
            string columnName,
            string condition,
            int? startRow,
            int? endRow)
        {
            try
            {
                // CSV 파일 읽기
                string[] lines;
                try
                {
                    lines = File.ReadAllLines(filePath, Encoding.UTF8);
                }
                catch
                {
                    try
                    {
                        var euckr = Encoding.GetEncoding("EUC-KR");
                        lines = File.ReadAllLines(filePath, euckr);
                    }
                    catch
                    {
                        lines = File.ReadAllLines(filePath);
                    }
                }

                if (lines.Length == 0)
                    return "❌ CSV 파일이 비어있습니다.";

                var headers = ParseCsvLine(lines[0]);
                var result = new StringBuilder();

                switch (operation?.ToLower())
                {
                    case "rows":
                        // 특정 행 범위 조회
                        int start = startRow ?? 1;
                        int end = endRow ?? Math.Min(start + 99, lines.Length - 1);
                        
                        result.AppendLine($"📊 행 범위: {start}-{end}");
                        result.AppendLine(string.Join("\t", headers));
                        result.AppendLine(new string('-', 80));
                        
                        for (int i = start; i <= end && i < lines.Length; i++)
                        {
                            var fields = ParseCsvLine(lines[i]);
                            result.AppendLine(string.Join("\t", fields));
                        }
                        break;

                    case "column":
                        // 특정 열만 조회
                        if (string.IsNullOrEmpty(columnName))
                            return "❌ column_name이 필요합니다.";

                        int colIndex = Array.IndexOf(headers, columnName);
                        if (colIndex == -1)
                            return $"❌ 열 '{columnName}'을(를) 찾을 수 없습니다.";

                        result.AppendLine($"📊 열: {columnName}");
                        result.AppendLine(new string('-', 80));
                        
                        int rowLimit = Math.Min(100, lines.Length - 1);
                        for (int i = 1; i <= rowLimit; i++)
                        {
                            var fields = ParseCsvLine(lines[i]);
                            if (colIndex < fields.Length)
                                result.AppendLine(fields[colIndex]);
                        }
                        
                        if (lines.Length > 101)
                            result.AppendLine($"\n... 외 {lines.Length - 101}행 생략");
                        break;

                    case "count":
                        result.AppendLine($"📊 총 행 수: {lines.Length - 1:N0} (헤더 제외)");
                        result.AppendLine($"총 열 수: {headers.Length}");
                        break;

                    default:
                        result.AppendLine($"❌ 지원되지 않는 작업: {operation}");
                        result.AppendLine($"지원 작업: rows, column, count");
                        break;
                }

                return result.ToString();
            }
            catch (Exception ex)
            {
                return $"❌ CSV 쿼리 오류: {ex.Message}";
            }
        }

        /// <summary>
        /// Excel 파일 쿼리
        /// </summary>
        private static string QueryExcelFile(
            string filePath,
            string operation,
            string columnName,
            string condition,
            int? startRow,
            int? endRow)
        {
            try
            {
                EnsureEPPlusLicense();
                
                using (var package = new ExcelPackage(new FileInfo(filePath)))
                {
                    if (package.Workbook.Worksheets.Count == 0)
                        return "❌ 시트가 없습니다.";

                    var worksheet = package.Workbook.Worksheets[0]; // 첫 번째 시트
                    var result = new StringBuilder();
                    result.AppendLine($"📊 시트: {worksheet.Name}");

                    if (worksheet.Dimension == null)
                        return "❌ 시트가 비어있습니다.";

                    var rowCount = worksheet.Dimension.Rows;
                    var colCount = worksheet.Dimension.Columns;

                    switch (operation?.ToLower())
                    {
                        case "rows":
                            int start = startRow ?? 2; // 1은 헤더
                            int end = endRow ?? Math.Min(start + 99, rowCount);
                            
                            result.AppendLine($"행 범위: {start}-{end}\n");
                            
                            // 헤더
                            for (int col = 1; col <= colCount; col++)
                            {
                                result.Append($"{worksheet.Cells[1, col].Text}\t");
                            }
                            result.AppendLine();
                            result.AppendLine(new string('-', 80));
                            
                            // 데이터
                            for (int row = start; row <= end; row++)
                            {
                                for (int col = 1; col <= colCount; col++)
                                {
                                    result.Append($"{worksheet.Cells[row, col].Text}\t");
                                }
                                result.AppendLine();
                            }
                            break;

                        case "column":
                            if (string.IsNullOrEmpty(columnName))
                                return "❌ column_name이 필요합니다.";

                            int colIndex = -1;
                            for (int col = 1; col <= colCount; col++)
                            {
                                if (worksheet.Cells[1, col].Text == columnName)
                                {
                                    colIndex = col;
                                    break;
                                }
                            }

                            if (colIndex == -1)
                                return $"❌ 열 '{columnName}'을(를) 찾을 수 없습니다.";

                            result.AppendLine($"열: {columnName}\n");
                            result.AppendLine(new string('-', 80));
                            
                            int rowLimit = Math.Min(100, rowCount);
                            for (int row = 2; row <= rowLimit; row++)
                            {
                                result.AppendLine(worksheet.Cells[row, colIndex].Text);
                            }
                            
                            if (rowCount > 100)
                                result.AppendLine($"\n... 외 {rowCount - 100}행 생략");
                            break;

                        case "count":
                            result.AppendLine($"총 행 수: {rowCount - 1:N0} (헤더 제외)");
                            result.AppendLine($"총 열 수: {colCount}");
                            break;

                        default:
                            result.AppendLine($"❌ 지원되지 않는 작업: {operation}");
                            result.AppendLine($"지원 작업: rows, column, count");
                            break;
                    }

                    return result.ToString();
                }
            }
            catch (Exception ex)
            {
                return $"❌ Excel 쿼리 오류: {ex.Message}";
            }
        }

        /// <summary>
        /// 문서 파일 쿼리 (PDF/Word/PowerPoint)
        /// </summary>
        public static async Task<string> QueryDocument(
            string filePath,
            string operation,
            int? startPage = null,
            int? endPage = null,
            string searchText = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var extension = Path.GetExtension(filePath).ToLower();
                    
                    if (extension == ".pdf")
                    {
                        return QueryPdfDocument(filePath, operation, startPage, endPage, searchText);
                    }
                    else if (extension == ".docx")
                    {
                        return QueryWordDocument(filePath, operation, searchText);
                    }
                    else if (extension == ".pptx")
                    {
                        return QueryPowerPointDocument(filePath, operation, startPage, endPage, searchText);
                    }
                    else
                    {
                        return $"❌ 지원되지 않는 파일 형식: {extension}";
                    }
                }
                catch (Exception ex)
                {
                    return $"❌ 문서 쿼리 오류: {ex.Message}";
                }
            });
        }

        /// <summary>
        /// PDF 문서 쿼리
        /// </summary>
        private static string QueryPdfDocument(
            string filePath,
            string operation,
            int? startPage,
            int? endPage,
            string searchText)
        {
            try
            {
                using (var pdfReader = new PdfReader(filePath))
                using (var pdfDocument = new PdfDocument(pdfReader))
                {
                    var result = new StringBuilder();
                    var totalPages = pdfDocument.GetNumberOfPages();

                    switch (operation?.ToLower())
                    {
                        case "pages":
                            int start = startPage ?? 1;
                            int end = endPage ?? Math.Min(start + 9, totalPages);
                            
                            result.AppendLine($"📄 PDF 페이지: {start}-{end}");
                            result.AppendLine(new string('-', 80));
                            
                            for (int i = start; i <= end; i++)
                            {
                                result.AppendLine($"\n--- 페이지 {i} ---");
                                var page = pdfDocument.GetPage(i);
                                var strategy = new SimpleTextExtractionStrategy();
                                var text = PdfTextExtractor.GetTextFromPage(page, strategy);
                                result.AppendLine(text);
                            }
                            break;

                        case "search":
                            if (string.IsNullOrEmpty(searchText))
                                return "❌ search_text가 필요합니다.";

                            result.AppendLine($"🔍 '{searchText}' 검색 결과:");
                            result.AppendLine(new string('-', 80));
                            
                            int foundCount = 0;
                            for (int i = 1; i <= totalPages && foundCount < 10; i++)
                            {
                                var page = pdfDocument.GetPage(i);
                                var strategy = new SimpleTextExtractionStrategy();
                                var text = PdfTextExtractor.GetTextFromPage(page, strategy);
                                
                                if (text.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                                {
                                    result.AppendLine($"\n페이지 {i}:");
                                    // 검색어 주변 200자 표시
                                    int index = text.IndexOf(searchText, StringComparison.OrdinalIgnoreCase);
                                    int contextStart = Math.Max(0, index - 100);
                                    int contextLength = Math.Min(300, text.Length - contextStart);
                                    result.AppendLine(text.Substring(contextStart, contextLength));
                                    foundCount++;
                                }
                            }
                            
                            if (foundCount == 0)
                                result.AppendLine("검색 결과가 없습니다.");
                            break;

                        default:
                            result.AppendLine($"❌ 지원되지 않는 작업: {operation}");
                            result.AppendLine($"지원 작업: pages, search");
                            break;
                    }

                    return result.ToString();
                }
            }
            catch (Exception ex)
            {
                return $"❌ PDF 쿼리 오류: {ex.Message}";
            }
        }

        /// <summary>
        /// Word 문서 쿼리
        /// </summary>
        private static string QueryWordDocument(
            string filePath,
            string operation,
            string searchText)
        {
            try
            {
                using (var doc = WordprocessingDocument.Open(filePath, false))
                {
                    var body = doc.MainDocumentPart?.Document.Body;
                    if (body == null)
                        return "❌ Word 문서 내용을 찾을 수 없습니다.";

                    var result = new StringBuilder();
                    var paragraphs = body.Elements<Paragraph>().Where(p => !string.IsNullOrWhiteSpace(p.InnerText)).ToList();

                    switch (operation?.ToLower())
                    {
                        case "search":
                            if (string.IsNullOrEmpty(searchText))
                                return "❌ search_text가 필요합니다.";

                            result.AppendLine($"🔍 '{searchText}' 검색 결과:");
                            result.AppendLine(new string('-', 80));
                            
                            int foundCount = 0;
                            for (int i = 0; i < paragraphs.Count && foundCount < 10; i++)
                            {
                                var text = paragraphs[i].InnerText;
                                if (text.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                                {
                                    result.AppendLine($"\n단락 {i + 1}:");
                                    result.AppendLine(text.Length > 500 ? text.Substring(0, 500) + "..." : text);
                                    foundCount++;
                                }
                            }
                            
                            if (foundCount == 0)
                                result.AppendLine("검색 결과가 없습니다.");
                            break;

                        default:
                            result.AppendLine($"❌ 지원되지 않는 작업: {operation}");
                            result.AppendLine($"지원 작업: search");
                            break;
                    }

                    return result.ToString();
                }
            }
            catch (Exception ex)
            {
                return $"❌ Word 쿼리 오류: {ex.Message}";
            }
        }

        /// <summary>
        /// PowerPoint 문서 쿼리
        /// </summary>
        private static string QueryPowerPointDocument(
            string filePath,
            string operation,
            int? startPage,
            int? endPage,
            string searchText)
        {
            try
            {
                using (var ppt = PresentationDocument.Open(filePath, false))
                {
                    var presentationPart = ppt.PresentationPart;
                    if (presentationPart == null)
                        return "❌ PowerPoint 내용을 찾을 수 없습니다.";

                    var result = new StringBuilder();
                    var slides = presentationPart.SlideParts.ToList();

                    switch (operation?.ToLower())
                    {
                        case "slides":
                            int start = startPage ?? 1;
                            int end = endPage ?? Math.Min(start + 9, slides.Count);
                            
                            result.AppendLine($"📊 슬라이드: {start}-{end}");
                            result.AppendLine(new string('-', 80));
                            
                            for (int i = start - 1; i < end && i < slides.Count; i++)
                            {
                                result.AppendLine($"\n--- 슬라이드 {i + 1} ---");
                                if (slides[i].Slide != null)
                                {
                                    var texts = slides[i].Slide.Descendants<DocumentFormat.OpenXml.Drawing.Text>()
                                        .Select(t => t.Text)
                                        .Where(t => !string.IsNullOrWhiteSpace(t));
                                    
                                    foreach (var text in texts)
                                    {
                                        result.AppendLine(text);
                                    }
                                }
                            }
                            break;

                        case "search":
                            if (string.IsNullOrEmpty(searchText))
                                return "❌ search_text가 필요합니다.";

                            result.AppendLine($"🔍 '{searchText}' 검색 결과:");
                            result.AppendLine(new string('-', 80));
                            
                            int foundCount = 0;
                            for (int i = 0; i < slides.Count && foundCount < 10; i++)
                            {
                                if (slides[i].Slide != null)
                                {
                                    var slideText = string.Join(" ", slides[i].Slide.Descendants<DocumentFormat.OpenXml.Drawing.Text>()
                                        .Select(t => t.Text)
                                        .Where(t => !string.IsNullOrWhiteSpace(t)));
                                    
                                    if (slideText.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                                    {
                                        result.AppendLine($"\n슬라이드 {i + 1}:");
                                        result.AppendLine(slideText.Length > 500 ? slideText.Substring(0, 500) + "..." : slideText);
                                        foundCount++;
                                    }
                                }
                            }
                            
                            if (foundCount == 0)
                                result.AppendLine("검색 결과가 없습니다.");
                            break;

                        default:
                            result.AppendLine($"❌ 지원되지 않는 작업: {operation}");
                            result.AppendLine($"지원 작업: slides, search");
                            break;
                    }

                    return result.ToString();
                }
            }
            catch (Exception ex)
            {
                return $"❌ PowerPoint 쿼리 오류: {ex.Message}";
            }
        }
    }
}



