using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace AgentAssistant
{
    /// <summary>
    /// Claude Tool 정의
    /// </summary>
    public class ClaudeTool
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }

        [JsonPropertyName("input_schema")]
        public ToolInputSchema InputSchema { get; set; }
    }

    /// <summary>
    /// Tool 입력 스키마
    /// </summary>
    public class ToolInputSchema
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "object";

        [JsonPropertyName("properties")]
        public Dictionary<string, PropertySchema> Properties { get; set; }

        [JsonPropertyName("required")]
        public List<string> Required { get; set; }
    }

    /// <summary>
    /// 속성 스키마
    /// </summary>
    public class PropertySchema
    {
        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }
    }

    /// <summary>
    /// Claude에게 제공할 도구들
    /// </summary>
    public static class ClaudeTools
    {
        /// <summary>
        /// 사용 가능한 도구 목록 가져오기 (Claude 내장 web_search 제외)
        /// </summary>
        public static List<ClaudeTool> GetAvailableTools()
        {
            return new List<ClaudeTool>
            {
                new ClaudeTool
                {
                    Name = "read_file",
                    Description = "파일 내용을 읽습니다. 텍스트 파일만 읽을 수 있습니다.",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_path", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "읽을 파일의 절대 경로 (예: C:\\Users\\Documents\\file.txt)"
                                }
                            }
                        },
                        Required = new List<string> { "file_path" }
                    }
                },
                new ClaudeTool
                {
                    Name = "write_file",
                    Description = "내용을 파일로 저장합니다. 디렉토리가 없으면 자동으로 생성됩니다.",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_path", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "저장할 파일의 절대 경로"
                                }
                            },
                            {
                                "content", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "저장할 내용"
                                }
                            }
                        },
                        Required = new List<string> { "file_path", "content" }
                    }
                },
                new ClaudeTool
                {
                    Name = "search_file_globally",
                    Description = "파일 이름만으로 전체 컴퓨터에서 파일을 검색합니다. 경로를 모를 때 사용하세요. 사용자가 파일명만 언급하면 이 도구를 먼저 사용해야 합니다.",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_name", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "검색할 파일 이름 (예: '예산안.xlsx', 'report.pdf', '*.xlsx')"
                                }
                            },
                            {
                                "max_results", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "최대 검색 결과 개수 (기본값: 20)"
                                }
                            }
                        },
                        Required = new List<string> { "file_name" }
                    }
                },
                new ClaudeTool
                {
                    Name = "search_files",
                    Description = "디렉토리에서 파일을 검색합니다. 검색 패턴을 사용할 수 있습니다 (예: *.txt, *.pdf).",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "directory", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "검색할 디렉토리의 절대 경로"
                                }
                            },
                            {
                                "search_pattern", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "검색 패턴 (기본값: *.*)"
                                }
                            },
                            {
                                "recursive", new PropertySchema
                                {
                                    Type = "boolean",
                                    Description = "하위 디렉토리 포함 여부 (기본값: false)"
                                }
                            }
                        },
                        Required = new List<string> { "directory" }
                    }
                },
                new ClaudeTool
                {
                    Name = "list_directory",
                    Description = "디렉토리의 파일과 하위 디렉토리 목록을 조회합니다.",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "directory", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "조회할 디렉토리의 절대 경로"
                                }
                            }
                        },
                        Required = new List<string> { "directory" }
                    }
                },
                new ClaudeTool
                {
                    Name = "read_document",
                    Description = "문서 파일을 읽습니다. Excel(.xlsx, .xls), Word(.docx), PowerPoint(.pptx), PDF(.pdf), 한글(.hwp) 파일을 지원합니다.",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_path", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "읽을 문서 파일의 절대 경로 (예: C:\\Users\\Documents\\report.xlsx)"
                                }
                            }
                        },
                        Required = new List<string> { "file_path" }
                    }
                },
                new ClaudeTool
                {
                    Name = "read_excel",
                    Description = "엑셀 파일(.xlsx, .xls)을 읽습니다. 모든 시트의 데이터를 표 형식으로 가져옵니다.",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_path", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "읽을 엑셀 파일의 절대 경로"
                                }
                            }
                        },
                        Required = new List<string> { "file_path" }
                    }
                },
                new ClaudeTool
                {
                    Name = "read_word",
                    Description = "Word 문서(.docx)를 읽습니다. 텍스트, 표 등을 추출합니다.",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_path", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "읽을 Word 파일의 절대 경로"
                                }
                            }
                        },
                        Required = new List<string> { "file_path" }
                    }
                },
                new ClaudeTool
                {
                    Name = "read_powerpoint",
                    Description = "PowerPoint 파일(.pptx)을 읽습니다. 모든 슬라이드의 텍스트와 발표자 노트를 추출합니다.",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_path", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "읽을 PowerPoint 파일의 절대 경로"
                                }
                            }
                        },
                        Required = new List<string> { "file_path" }
                    }
                },
                new ClaudeTool
                {
                    Name = "read_pdf",
                    Description = "PDF 파일을 읽습니다. 텍스트를 추출합니다 (이미지는 추출되지 않음).",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_path", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "읽을 PDF 파일의 절대 경로"
                                }
                            }
                        },
                        Required = new List<string> { "file_path" }
                    }
                },
                new ClaudeTool
                {
                    Name = "read_hwp",
                    Description = "한글 파일(.hwp)을 읽습니다. 기본 텍스트를 추출합니다 (제한적 지원).",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_path", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "읽을 한글 파일의 절대 경로"
                                }
                            }
                        },
                        Required = new List<string> { "file_path" }
                    }
                },
                new ClaudeTool
                {
                    Name = "query_data_file",
                    Description = "대용량 데이터 파일(CSV/Excel)에서 특정 데이터를 조회합니다. 요약된 파일의 원본 경로를 사용하세요.",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_path", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "데이터 파일의 절대 경로"
                                }
                            },
                            {
                                "operation", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "작업 유형: 'rows' (특정 행 범위 조회), 'column' (특정 열 조회), 'count' (행/열 개수)"
                                }
                            },
                            {
                                "column_name", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "조회할 열 이름 (operation이 'column'일 때 필수)"
                                }
                            },
                            {
                                "start_row", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "시작 행 번호 (operation이 'rows'일 때 선택)"
                                }
                            },
                            {
                                "end_row", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "종료 행 번호 (operation이 'rows'일 때 선택)"
                                }
                            }
                        },
                        Required = new List<string> { "file_path", "operation" }
                    }
                },
                new ClaudeTool
                {
                    Name = "query_document",
                    Description = "대용량 문서 파일(PDF/Word/PowerPoint)에서 특정 내용을 조회하거나 검색합니다. 요약된 문서의 원본 경로를 사용하세요.",
                    InputSchema = new ToolInputSchema
                    {
                        Properties = new Dictionary<string, PropertySchema>
                        {
                            {
                                "file_path", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "문서 파일의 절대 경로"
                                }
                            },
                            {
                                "operation", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "작업 유형: 'pages' (PDF 특정 페이지), 'slides' (PowerPoint 특정 슬라이드), 'search' (텍스트 검색)"
                                }
                            },
                            {
                                "start_page", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "시작 페이지/슬라이드 번호 (선택)"
                                }
                            },
                            {
                                "end_page", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "종료 페이지/슬라이드 번호 (선택)"
                                }
                            },
                            {
                                "search_text", new PropertySchema
                                {
                                    Type = "string",
                                    Description = "검색할 텍스트 (operation이 'search'일 때 필수)"
                                }
                            }
                        },
                        Required = new List<string> { "file_path", "operation" }
                    }
                }
            };
        }

        /// <summary>
        /// 도구 실행
        /// </summary>
        public static async Task<string> ExecuteToolAsync(string toolName, JsonElement input)
        {
            try
            {
                switch (toolName)
                {
                    case "read_file":
                        return await ReadFileAsync(input);
                    
                    case "write_file":
                        return await WriteFileAsync(input);
                    
                    case "search_file_globally":
                        return await SearchFileGloballyAsync(input);
                    
                    case "search_files":
                        return await SearchFilesAsync(input);
                    
                    case "list_directory":
                        return await ListDirectoryAsync(input);
                    
                    case "read_document":
                        return await ReadDocumentAsync(input);
                    
                    case "read_excel":
                        return await ReadExcelAsync(input);
                    
                    case "read_word":
                        return await ReadWordAsync(input);
                    
                    case "read_powerpoint":
                        return await ReadPowerPointAsync(input);
                    
                    case "read_pdf":
                        return await ReadPdfAsync(input);
                    
                    case "read_hwp":
                        return await ReadHwpAsync(input);
                    
                    case "query_data_file":
                        return await QueryDataFileAsync(input);
                    
                    case "query_document":
                        return await QueryDocumentAsync(input);
                    
                    default:
                        return $"❌ 알 수 없는 도구: {toolName}";
                }
            }
            catch (Exception ex)
            {
                return $"❌ 도구 실행 오류 ({toolName}): {ex.Message}";
            }
        }

        /// <summary>
        /// 파일 읽기
        /// </summary>
        private static Task<string> ReadFileAsync(JsonElement input)
        {
            try
            {
                var filePath = input.GetProperty("file_path").GetString();
                
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return Task.FromResult("❌ 파일 경로가 제공되지 않았습니다.");
                }

                var result = FileSystemHelper.SafeReadFile(filePath);
                return Task.FromResult(result);
            }
            catch (Exception ex)
            {
                return Task.FromResult($"❌ 파일 읽기 실패: {ex.Message}");
            }
        }

        /// <summary>
        /// 파일 쓰기
        /// </summary>
        private static Task<string> WriteFileAsync(JsonElement input)
        {
            try
            {
                var filePath = input.GetProperty("file_path").GetString();
                var content = input.GetProperty("content").GetString();
                
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return Task.FromResult("❌ 파일 경로가 제공되지 않았습니다.");
                }

                if (content == null)
                {
                    content = "";
                }

                var result = FileSystemHelper.SafeWriteFile(filePath, content);
                return Task.FromResult(result);
            }
            catch (Exception ex)
            {
                return Task.FromResult($"❌ 파일 쓰기 실패: {ex.Message}");
            }
        }

        /// <summary>
        /// 파일 검색
        /// </summary>
        private static Task<string> SearchFilesAsync(JsonElement input)
        {
            try
            {
                var directory = input.GetProperty("directory").GetString();
                
                if (string.IsNullOrWhiteSpace(directory))
                {
                    return Task.FromResult("❌ 디렉토리 경로가 제공되지 않았습니다.");
                }

                var searchPattern = "*.*";
                if (input.TryGetProperty("search_pattern", out var patternElement))
                {
                    searchPattern = patternElement.GetString() ?? "*.*";
                }

                var recursive = false;
                if (input.TryGetProperty("recursive", out var recursiveElement))
                {
                    recursive = recursiveElement.GetBoolean();
                }

                var result = FileSystemHelper.SafeSearchFiles(directory, searchPattern, recursive);
                return Task.FromResult(result);
            }
            catch (Exception ex)
            {
                return Task.FromResult($"❌ 파일 검색 실패: {ex.Message}");
            }
        }

        /// <summary>
        /// 디렉토리 목록 조회
        /// </summary>
        private static Task<string> ListDirectoryAsync(JsonElement input)
        {
            try
            {
                var directory = input.GetProperty("directory").GetString();
                
                if (string.IsNullOrWhiteSpace(directory))
                {
                    return Task.FromResult("❌ 디렉토리 경로가 제공되지 않았습니다.");
                }

                var result = FileSystemHelper.SafeListDirectory(directory);
                return Task.FromResult(result);
            }
            catch (Exception ex)
            {
                return Task.FromResult($"❌ 디렉토리 조회 실패: {ex.Message}");
            }
        }

        /// <summary>
        /// 문서 파일 읽기 (자동 형식 감지)
        /// </summary>
        private static async Task<string> ReadDocumentAsync(JsonElement input)
        {
            try
            {
                var filePath = input.GetProperty("file_path").GetString();
                
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return "❌ 파일 경로가 제공되지 않았습니다.";
                }

                // 경로 검증
                if (!FileSystemHelper.IsPathAllowed(filePath))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({filePath})";
                }

                return await DocumentReader.ReadDocumentAsync(filePath);
            }
            catch (Exception ex)
            {
                return $"❌ 문서 읽기 실패: {ex.Message}";
            }
        }

        /// <summary>
        /// 엑셀 파일 읽기
        /// </summary>
        private static async Task<string> ReadExcelAsync(JsonElement input)
        {
            try
            {
                var filePath = input.GetProperty("file_path").GetString();
                
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return "❌ 파일 경로가 제공되지 않았습니다.";
                }

                if (!FileSystemHelper.IsPathAllowed(filePath))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({filePath})";
                }

                return await DocumentReader.ReadExcelAsync(filePath);
            }
            catch (Exception ex)
            {
                return $"❌ 엑셀 읽기 실패: {ex.Message}";
            }
        }

        /// <summary>
        /// Word 문서 읽기
        /// </summary>
        private static async Task<string> ReadWordAsync(JsonElement input)
        {
            try
            {
                var filePath = input.GetProperty("file_path").GetString();
                
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return "❌ 파일 경로가 제공되지 않았습니다.";
                }

                if (!FileSystemHelper.IsPathAllowed(filePath))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({filePath})";
                }

                return await DocumentReader.ReadWordAsync(filePath);
            }
            catch (Exception ex)
            {
                return $"❌ Word 읽기 실패: {ex.Message}";
            }
        }

        /// <summary>
        /// PowerPoint 읽기
        /// </summary>
        private static async Task<string> ReadPowerPointAsync(JsonElement input)
        {
            try
            {
                var filePath = input.GetProperty("file_path").GetString();
                
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return "❌ 파일 경로가 제공되지 않았습니다.";
                }

                if (!FileSystemHelper.IsPathAllowed(filePath))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({filePath})";
                }

                return await DocumentReader.ReadPowerPointAsync(filePath);
            }
            catch (Exception ex)
            {
                return $"❌ PowerPoint 읽기 실패: {ex.Message}";
            }
        }

        /// <summary>
        /// PDF 읽기
        /// </summary>
        private static async Task<string> ReadPdfAsync(JsonElement input)
        {
            try
            {
                var filePath = input.GetProperty("file_path").GetString();
                
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return "❌ 파일 경로가 제공되지 않았습니다.";
                }

                if (!FileSystemHelper.IsPathAllowed(filePath))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({filePath})";
                }

                return await DocumentReader.ReadPdfAsync(filePath);
            }
            catch (Exception ex)
            {
                return $"❌ PDF 읽기 실패: {ex.Message}";
            }
        }

        /// <summary>
        /// 한글 파일 읽기
        /// </summary>
        private static async Task<string> ReadHwpAsync(JsonElement input)
        {
            try
            {
                var filePath = input.GetProperty("file_path").GetString();
                
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return "❌ 파일 경로가 제공되지 않았습니다.";
                }

                if (!FileSystemHelper.IsPathAllowed(filePath))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({filePath})";
                }

                return await DocumentReader.ReadHwpAsync(filePath);
            }
            catch (Exception ex)
            {
                return $"❌ 한글 파일 읽기 실패: {ex.Message}";
            }
        }

        /// <summary>
        /// 데이터 파일 쿼리
        /// </summary>
        private static async Task<string> QueryDataFileAsync(JsonElement input)
        {
            try
            {
                var filePath = input.GetProperty("file_path").GetString();
                var operation = input.GetProperty("operation").GetString();
                
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return "❌ 파일 경로가 제공되지 않았습니다.";
                }

                if (!FileSystemHelper.IsPathAllowed(filePath))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({filePath})";
                }

                string columnName = null;
                if (input.TryGetProperty("column_name", out var columnNameElement))
                {
                    columnName = columnNameElement.GetString();
                }

                int? startRow = null;
                if (input.TryGetProperty("start_row", out var startRowElement))
                {
                    if (int.TryParse(startRowElement.GetString(), out var sr))
                        startRow = sr;
                }

                int? endRow = null;
                if (input.TryGetProperty("end_row", out var endRowElement))
                {
                    if (int.TryParse(endRowElement.GetString(), out var er))
                        endRow = er;
                }

                return await DocumentReader.QueryDataFile(filePath, operation, columnName, null, startRow, endRow);
            }
            catch (Exception ex)
            {
                return $"❌ 데이터 파일 쿼리 실패: {ex.Message}";
            }
        }

        /// <summary>
        /// 문서 파일 쿼리
        /// </summary>
        private static async Task<string> QueryDocumentAsync(JsonElement input)
        {
            try
            {
                var filePath = input.GetProperty("file_path").GetString();
                var operation = input.GetProperty("operation").GetString();
                
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return "❌ 파일 경로가 제공되지 않았습니다.";
                }

                if (!FileSystemHelper.IsPathAllowed(filePath))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({filePath})";
                }

                int? startPage = null;
                if (input.TryGetProperty("start_page", out var startPageElement))
                {
                    if (int.TryParse(startPageElement.GetString(), out var sp))
                        startPage = sp;
                }

                int? endPage = null;
                if (input.TryGetProperty("end_page", out var endPageElement))
                {
                    if (int.TryParse(endPageElement.GetString(), out var ep))
                        endPage = ep;
                }

                string searchText = null;
                if (input.TryGetProperty("search_text", out var searchTextElement))
                {
                    searchText = searchTextElement.GetString();
                }

                return await DocumentReader.QueryDocument(filePath, operation, startPage, endPage, searchText);
            }
            catch (Exception ex)
            {
                return $"❌ 문서 쿼리 실패: {ex.Message}";
            }
        }

        /// <summary>
        /// 전역 파일 검색 (파일 이름으로 전체 컴퓨터 검색)
        /// </summary>
        private static async Task<string> SearchFileGloballyAsync(JsonElement input)
        {
            try
            {
                var fileName = input.GetProperty("file_name").GetString();
                
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    return "❌ 파일 이름이 제공되지 않았습니다.";
                }

                int maxResults = 20;
                if (input.TryGetProperty("max_results", out var maxResultsElement))
                {
                    if (int.TryParse(maxResultsElement.GetString(), out var mr))
                        maxResults = mr;
                }

                // 전역 검색 실행
                var results = await Task.Run(() => FileSearcher.SearchByFileName(fileName, maxResults));

                // 검색 결과 포맷팅
                var formattedResults = FileSearcher.FormatSearchResults(results, fileName);

                // 파일이 1개만 발견된 경우, 해당 파일을 전역 검색 허용 목록에 추가
                if (results.Count == 1)
                {
                    FileSystemHelper.AddGlobalSearchResult(results[0]);
                }
                // 여러 파일이 발견된 경우, 모두 허용 목록에 추가
                else if (results.Count > 0)
                {
                    foreach (var result in results)
                    {
                        FileSystemHelper.AddGlobalSearchResult(result);
                    }
                }

                return formattedResults;
            }
            catch (Exception ex)
            {
                return $"❌ 전역 파일 검색 실패: {ex.Message}";
            }
        }
    }
}

