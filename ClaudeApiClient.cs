using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace AgentAssistant
{
    /// <summary>
    /// Claude API 메시지
    /// </summary>
    public class ClaudeMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; }

        [JsonPropertyName("content")]
        public object Content { get; set; }
        
        /// <summary>
        /// 텍스트와 문서를 함께 보내기 위한 헬퍼 메서드
        /// </summary>
        public static ClaudeMessage CreateWithDocuments(string role, string text, List<DocumentAttachment> documents = null)
        {
            var contentBlocks = new List<object>();
            
            // 텍스트 블록 추가
            contentBlocks.Add(new { type = "text", text = text });
            
            // 문서 블록 추가
            if (documents != null && documents.Count > 0)
            {
                foreach (var doc in documents)
                {
                    contentBlocks.Add(new
                    {
                        type = "document",
                        source = new
                        {
                            type = "base64",
                            media_type = doc.MediaType,
                            data = doc.Base64Data
                        }
                    });
                }
            }
            
            return new ClaudeMessage
            {
                Role = role,
                Content = contentBlocks
            };
        }
    }
    
    /// <summary>
    /// 문서 첨부 정보
    /// </summary>
    public class DocumentAttachment
    {
        public string MediaType { get; set; } = "";
        public string Base64Data { get; set; } = "";
        public string FileName { get; set; } = "";
        public string FilePath { get; set; } = "";  // 파일 경로 (서버에서 받아온 경로)
    }

    /// <summary>
    /// Claude API 응답
    /// </summary>
    public class ClaudeResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("role")]
        public string Role { get; set; }

        [JsonPropertyName("content")]
        public List<ClaudeContentBlock> Content { get; set; }

        [JsonPropertyName("model")]
        public string Model { get; set; }

        [JsonPropertyName("stop_reason")]
        public string StopReason { get; set; }

        [JsonPropertyName("stop_sequence")]
        public string StopSequence { get; set; }

        [JsonPropertyName("usage")]
        public ClaudeUsage Usage { get; set; }

        // 원본 content를 JsonElement로 보존 (웹검색 결과 재전송 시 사용)
        [JsonIgnore]
        public JsonElement? RawContent { get; set; }
    }

    /// <summary>
    /// Claude 콘텐츠 블록 (모든 타입 지원)
    /// </summary>
    public class ClaudeContentBlock
    {
        [JsonPropertyName("type")]
        public string Type { get; set; }

        // text 타입
        [JsonPropertyName("text")]
        public string Text { get; set; }

        // citations (text with citations)
        [JsonPropertyName("citations")]
        public JsonElement? Citations { get; set; }

        // tool_use, server_tool_use 타입
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("input")]
        public JsonElement? Input { get; set; }

        // web_search_tool_result 타입
        [JsonPropertyName("tool_use_id")]
        public string ToolUseId { get; set; }

        // web_search_tool_result의 content 배열
        [JsonPropertyName("content")]
        public JsonElement? SearchResultContent { get; set; }
    }

    /// <summary>
    /// Claude 사용량 정보
    /// </summary>
    public class ClaudeUsage
    {
        [JsonPropertyName("input_tokens")]
        public int InputTokens { get; set; }

        [JsonPropertyName("output_tokens")]
        public int OutputTokens { get; set; }
    }

    /// <summary>
    /// Claude API 에러 응답
    /// </summary>
    public class ClaudeErrorResponse
    {
        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("error")]
        public ClaudeError Error { get; set; }
    }

    public class ClaudeError
    {
        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }
    }

    /// <summary>
    /// Claude API 클라이언트
    /// </summary>
    public class ClaudeApiClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private const string ApiUrl = "https://api.anthropic.com/v1/messages";
        private const string ApiVersion = "2023-06-01";
        private const string DefaultModel = "claude-sonnet-4-20250514";
        private const int DefaultMaxTokens = 8192; // 최대 출력 토큰 (긴 응답 가능)
        private const int MaxToolUseIterations = 5; // 무한 루프 방지

        public ClaudeApiClient(string apiKey = null)
        {
            _apiKey = apiKey ?? EnvLoader.GetClaudeApiKey();
            
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("Claude API 키가 설정되지 않았습니다. .env 파일을 확인하세요.");
            }

            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
            _httpClient.DefaultRequestHeaders.Add("anthropic-version", ApiVersion);
        }

        /// <summary>
        /// 메시지 전송 (Tool Use 지원)
        /// </summary>
        public async Task<ClaudeResponse> SendMessageAsync(
            List<ClaudeMessage> messages,
            List<ClaudeTool> tools = null,
            int maxTokens = DefaultMaxTokens,
            string systemPrompt = null,
            bool enableWebSearch = false)
        {
            try
            {
                // tools 리스트에 웹검색 추가 (활성화된 경우)
                var allTools = new List<object>();
                
                if (tools != null)
                {
                    allTools.AddRange(tools);
                }
                
                if (enableWebSearch)
                {
                    allTools.Add(new
                    {
                        type = "web_search_20250305",
                        name = "web_search",
                        max_uses = 5
                    });
                }

                var request = new
                {
                    model = DefaultModel,
                    max_tokens = maxTokens,
                    messages = messages,
                    tools = allTools.Count > 0 ? allTools : null,
                    system = systemPrompt
                };

                var json = JsonSerializer.Serialize(request, new JsonSerializerOptions
                {
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                });

                // 디버깅: 요청 JSON 출력
                System.Diagnostics.Debug.WriteLine("=== API 요청 JSON ===");
                System.Diagnostics.Debug.WriteLine(json);
                System.Diagnostics.Debug.WriteLine("===================");

                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(ApiUrl, content);

                var responseJson = await response.Content.ReadAsStringAsync();

                // 디버깅: 응답 JSON 출력 (간소화)
                System.Diagnostics.Debug.WriteLine("=== API 응답 JSON ===");
                System.Diagnostics.Debug.WriteLine(responseJson.Length > 500 ? responseJson.Substring(0, 500) + "..." : responseJson);
                System.Diagnostics.Debug.WriteLine("===================");

                if (!response.IsSuccessStatusCode)
                {
                    // 에러 응답 파싱
                    try
                    {
                        var errorResponse = JsonSerializer.Deserialize<ClaudeErrorResponse>(responseJson);
                        throw new Exception($"Claude API 오류: {errorResponse?.Error?.Message ?? responseJson}");
                    }
                    catch (JsonException)
                    {
                        throw new Exception($"Claude API 오류 (HTTP {response.StatusCode}): {responseJson}");
                    }
                }

                // 응답 파싱
                var claudeResponse = JsonSerializer.Deserialize<ClaudeResponse>(responseJson);
                
                // Content를 JsonElement로 저장하여 원본 구조 완전 보존
                var jsonDoc = JsonDocument.Parse(responseJson);
                if (jsonDoc.RootElement.TryGetProperty("content", out var contentElement))
                {
                    // Content를 원본 JsonElement로 저장 (재직렬화 시 모든 필드 보존)
                    claudeResponse.RawContent = contentElement;
                }
                
                // Stop reason 확인
                if (claudeResponse.StopReason == "max_tokens")
                {
                    System.Diagnostics.Debug.WriteLine("⚠️ 경고: max_tokens 도달 - 응답이 잘렸을 수 있습니다");
                }
                
                return claudeResponse;
            }
            catch (HttpRequestException ex)
            {
                throw new Exception($"네트워크 오류: {ex.Message}", ex);
            }
            catch (JsonException ex)
            {
                throw new Exception($"응답 파싱 오류: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Tool Use 처리 (자동 반복)
        /// </summary>
        public async Task<ClaudeResponse> SendMessageWithToolsAsync(
            List<ClaudeMessage> conversationHistory,
            List<ClaudeTool> tools,
            string systemPrompt = null,
            bool enableWebSearch = false)
        {
            var iterations = 0;
            ClaudeResponse response = null;

            while (iterations < MaxToolUseIterations)
            {
                iterations++;

                // Claude에게 메시지 전송 (웹검색 활성화 여부 전달)
                response = await SendMessageAsync(conversationHistory, tools, DefaultMaxTokens, systemPrompt, enableWebSearch);

                // Tool Use가 필요하지 않으면 종료
                if (response.StopReason != "tool_use")
                {
                    break;
                }

                // Tool Use 처리 (client-side tools만 수동 처리)
                var toolResults = new List<object>();
                bool hasClientSideToolUse = false;
                
                foreach (var content in response.Content)
                {
                    // server_tool_use는 자동 처리되므로 무시 (웹검색 등)
                    if (content.Type == "server_tool_use")
                    {
                        System.Diagnostics.Debug.WriteLine($"🌐 서버 도구 호출: {content.Name} (자동 처리됨)");
                        continue;
                    }
                    
                    // tool_use만 수동 처리
                    if (content.Type == "tool_use")
                    {
                        hasClientSideToolUse = true;
                        System.Diagnostics.Debug.WriteLine($"🔧 클라이언트 도구 호출: {content.Name}");
                        
                        // 도구 실행
                        var result = await ClaudeTools.ExecuteToolAsync(
                            content.Name,
                            content.Input.Value);

                        System.Diagnostics.Debug.WriteLine($"✅ 도구 결과: {result.Substring(0, Math.Min(100, result.Length))}...");

                        // Tool result 생성
                        toolResults.Add(new
                        {
                            type = "tool_result",
                            tool_use_id = content.Id,
                            content = result
                        });
                    }
                }

                // Assistant 응답은 항상 추가
                // RawContent가 있으면 사용 (원본 구조 보존), 없으면 Content 사용
                conversationHistory.Add(new ClaudeMessage
                {
                    Role = "assistant",
                    Content = response.RawContent.HasValue ? (object)response.RawContent.Value : response.Content
                });

                // Client-side tool 결과만 추가
                if (hasClientSideToolUse && toolResults.Any())
                {
                    conversationHistory.Add(new ClaudeMessage
                    {
                        Role = "user",
                        Content = toolResults
                    });
                }
                else if (!hasClientSideToolUse)
                {
                    // Server-side tool만 있는 경우 종료
                    break;
                }
            }

            if (iterations >= MaxToolUseIterations)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ Tool Use 반복 횟수 초과 ({MaxToolUseIterations}회)");
            }

            return response;
        }

        /// <summary>
        /// 간단한 텍스트 메시지 전송
        /// </summary>
        public async Task<string> SendSimpleMessageAsync(string userMessage)
        {
            var messages = new List<ClaudeMessage>
            {
                new ClaudeMessage
                {
                    Role = "user",
                    Content = userMessage
                }
            };

            var response = await SendMessageAsync(messages);
            
            var textContent = response.Content.FirstOrDefault(c => c.Type == "text");
            return textContent?.Text ?? "응답을 받을 수 없습니다.";
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }
}



