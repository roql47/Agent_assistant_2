using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace AgentAssistant
{
    public partial class ChatWindow : Window
    {
        private ClaudeApiClient _client;
        private List<ClaudeMessage> _conversationHistory;
        private bool _isProcessing = false;
        private HttpClient _httpClient;
        private string _backendUrl = "http://localhost:5000";
        private List<Department> _departments;
        private Department _selectedDepartment;
        private string _currentGuideline = null;
        private bool _isWebSearchEnabled = false;
        private const int MaxConversationMessages = 8; // 최근 8개 메시지만 유지
        private const int MaxConversationMessagesWithWebSearch = 5; // 웹검색 사용 시 5개만 유지 (rate limit 주의)
        private string _attachedFileContent = null; // 첨부된 파일 내용
        private string _attachedFileName = null; // 첨부된 파일 이름
        private string _attachedFilePath = null; // 첨부된 파일 경로 (드릴다운용)
        private List<DocumentAttachment> _departmentAttachedFiles = new List<DocumentAttachment>(); // 부서 지침의 첨부 파일

        public class Department
        {
            public string id { get; set; }
            public string name { get; set; }
            public string description { get; set; }
        }

        public class GuidelineData
        {
            public string department_id { get; set; }
            public string department_name { get; set; }
            public string guidelines { get; set; }
            public List<AttachedFileData> attached_files { get; set; }
        }
        
        public class AttachedFileData
        {
            public string file_name { get; set; }
            public string media_type { get; set; }
            public string data { get; set; }  // base64 데이터 (구버전 호환용)
            public string file_path { get; set; }  // 파일 경로 (새 방식)
            public long size { get; set; }
        }

        public ChatWindow()
        {
            InitializeComponent();
            
            try
            {
                _client = new ClaudeApiClient();
                _conversationHistory = new List<ClaudeMessage>();
                _httpClient = new HttpClient();
                _httpClient.Timeout = TimeSpan.FromSeconds(10);
                
                // 창 크기와 위치 설정
                Left = SystemParameters.PrimaryScreenWidth - Width - 100;
                Top = 100;

                // 부서 목록 불러오기
                LoadDepartments();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Claude API 초기화 오류:\n\n{ex.Message}\n\n" +
                    ".env 파일에 CLAUDE_API_KEY를 설정했는지 확인하세요.",
                    "초기화 오류",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Close();
            }
        }

        private async void LoadDepartments()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_backendUrl}/api/departments");
                var content = await response.Content.ReadAsStringAsync();

                var jsonDoc = JsonDocument.Parse(content);
                var root = jsonDoc.RootElement;

                if (root.GetProperty("success").GetBoolean())
                {
                    var departmentsArray = root.GetProperty("departments");
                    _departments = JsonSerializer.Deserialize<List<Department>>(departmentsArray.GetRawText());

                    // "전체" 옵션 추가
                    var allOption = new Department { id = null, name = "전체 (지침 없이)" };
                    var departmentsList = new List<Department> { allOption };
                    if (_departments != null)
                    {
                        departmentsList.AddRange(_departments);
                    }

                    DepartmentComboBox.ItemsSource = departmentsList;
                    DepartmentComboBox.SelectedIndex = 0; // 기본값: 전체
                }
            }
            catch (Exception ex)
            {
                // 백엔드 연결 실패 시 조용히 무시 (오프라인 모드)
                var allOption = new Department { id = null, name = "전체 (지침 없이)" };
                DepartmentComboBox.ItemsSource = new List<Department> { allOption };
                DepartmentComboBox.SelectedIndex = 0;
            }
        }

        private async void DepartmentComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DepartmentComboBox.SelectedItem == null)
                return;

            var previousDepartment = _selectedDepartment;
            _selectedDepartment = DepartmentComboBox.SelectedItem as Department;
            _currentGuideline = null;

            // 부서가 실제로 변경된 경우에만 처리 (초기 로드 제외)
            if (previousDepartment != null && previousDepartment.id != _selectedDepartment?.id)
            {
                // 대화 기록 초기화
                _conversationHistory.Clear();
                
                // 첨부 파일 초기화
                _attachedFileContent = null;
                _attachedFileName = null;
                AttachedFilesPanel.Visibility = Visibility.Collapsed;
                
                // 채팅 패널 초기화 (환영 메시지 제외하고)
                var welcomeMessage = ChatPanel.Children[0];
                ChatPanel.Children.Clear();
                ChatPanel.Children.Add(welcomeMessage);
                
                // 부서 변경 알림 메시지 표시
                var departmentName = _selectedDepartment?.name ?? "전체";
                var message = $"📌 부서가 '{departmentName}'(으)로 변경되었습니다.\n\n새로운 대화를 시작합니다.";
                AddAIMessage(MarkdownToPlainText.Convert(message));
            }

            // "전체" 선택 시 지침 없음
            if (_selectedDepartment?.id == null)
            {
                return;
            }

            // 선택된 부서의 지침 불러오기
            try
            {
                var response = await _httpClient.GetAsync($"{_backendUrl}/api/guidelines/{_selectedDepartment.id}");

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var jsonDoc = JsonDocument.Parse(content);
                    var root = jsonDoc.RootElement;

                    if (root.GetProperty("success").GetBoolean())
                    {
                        var guidelineElement = root.GetProperty("guideline");
                        var guideline = JsonSerializer.Deserialize<GuidelineData>(guidelineElement.GetRawText());
                        _currentGuideline = guideline?.guidelines;
                        
                        // 첨부 파일 로드
                        _departmentAttachedFiles.Clear();
                        if (guideline?.attached_files != null && guideline.attached_files.Count > 0)
                        {
                            foreach (var file in guideline.attached_files)
                            {
                                _departmentAttachedFiles.Add(new DocumentAttachment
                                {
                                    FileName = file.file_name ?? "",
                                    MediaType = file.media_type ?? "",
                                    FilePath = file.file_path ?? "",  // 파일 경로 저장
                                    Base64Data = file.data ?? ""  // 하위 호환성 (구버전 데이터)
                                });
                            }
                            
                            System.Diagnostics.Debug.WriteLine($"✅ 부서 첨부 파일 로드: {_departmentAttachedFiles.Count}개");
                        }
                    }
                }
            }
            catch (Exception)
            {
                // 지침 로드 실패 시 조용히 무시
                _currentGuideline = null;
                _departmentAttachedFiles.Clear();
            }
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void WebSearchToggle_Click(object sender, RoutedEventArgs e)
        {
            _isWebSearchEnabled = !_isWebSearchEnabled;
            
            // 버튼 배경색 변경
            var button = sender as Button;
            if (button != null)
            {
                if (_isWebSearchEnabled)
                {
                    button.Background = new SolidColorBrush(Color.FromRgb(108, 92, 231)); // #6C5CE7 (보라색)
                    button.ToolTip = "웹검색 활성화됨 (클릭하여 끄기)";
                }
                else
                {
                    button.Background = new SolidColorBrush(Color.FromRgb(204, 204, 204)); // #CCC (회색)
                    button.ToolTip = "웹검색 (클릭하여 켜기/끄기)";
                }
            }
            
            // 상태 메시지 표시
            var statusMessage = _isWebSearchEnabled 
                ? "🌐 웹검색이 활성화되었습니다.\n⚠️ 웹검색 사용 시 rate limit 주의 (대화 기록 자동 제한)" 
                : "🌐 웹검색이 비활성화되었습니다.";
            AddAIMessage(MarkdownToPlainText.Convert(statusMessage));
        }

        private void Help_Click(object sender, RoutedEventArgs e)
        {
            var helpMessage = 
                "💡 사용 가능한 기능:\n\n" +
                "📎 파일 첨부 (RAG):\n" +
                "  입력창 왼쪽의 📎 버튼으로 파일 첨부\n" +
                "  PDF, Excel, Word, PowerPoint, 한글 파일 지원\n" +
                "  첨부된 파일 내용을 기반으로 질문에 답변합니다\n" +
                "  예: \"이 문서의 주요 내용은?\", \"이 엑셀에서 12월 데이터 찾아줘\"\n\n" +
                "🔍 전역 파일 검색 (NEW!):\n" +
                "  파일 이름만 알면 전체 컴퓨터에서 자동으로 찾아줍니다!\n" +
                "  경로를 몰라도 괜찮습니다 - Claude가 알아서 찾아서 분석합니다\n" +
                "  예: \"예산안.xlsx 분석해줘\"\n" +
                "  예: \"보고서.docx 요약해줘\"\n" +
                "  예: \"*.pdf 파일들 찾아줘\"\n" +
                "  ⚠️ 첫 검색은 시간이 걸릴 수 있습니다 (전체 컴퓨터 스캔)\n\n" +
                "🌐 웹검색 (Claude 내장):\n" +
                "  상단의 지구본(🌐) 버튼을 클릭하여 웹검색 켜기/끄기\n" +
                "  활성화하면 Claude가 필요시 자동으로 웹검색을 수행합니다\n" +
                "  검색 결과 출처가 자동으로 인용됩니다\n" +
                "  ⚠️ 웹검색은 많은 토큰을 사용하므로 필요할 때만 켜주세요\n\n" +
                "📊 문서 파일 읽기:\n" +
                "  \"sales.xlsx 읽고 분석해줘\"\n" +
                "  \"report.docx 요약해줘\"\n" +
                "  \"presentation.pptx 내용 정리해줘\"\n" +
                "  \"document.pdf 읽어줘\"\n" +
                "  \"문서.hwp 내용 확인해줘\"\n\n" +
                "📂 일반 파일 읽기:\n" +
                "  \"C:\\Users\\Documents\\report.txt 읽어줘\"\n\n" +
                "💾 파일 쓰기:\n" +
                "  \"요약본을 summary.txt로 저장해줘\"\n\n" +
                "🔍 폴더 내 파일 검색:\n" +
                "  \"C:\\Users\\Documents에서 .xlsx 파일 찾아줘\"\n\n" +
                "📁 디렉토리 목록:\n" +
                "  \"C:\\Users\\Documents 폴더 목록 보여줘\"\n\n" +
                "💬 일반 대화:\n" +
                "  모든 질문과 대화가 가능합니다!\n\n" +
                "📂 지원 형식:\n" +
                "  Excel (.xlsx, .xls), Word (.docx), PowerPoint (.pptx)\n" +
                "  PDF (.pdf), 한글 (.hwp), CSV (.csv), 텍스트 (.txt)\n\n" +
                "⚠️ 참고:\n" +
                "  - 기본 파일 접근: Documents, Desktop, Downloads 폴더\n" +
                "  - 전역 검색: 전체 컴퓨터에서 파일 찾기 (검색 후 자동 허용)\n" +
                "  - 웹검색: Console에서 조직 관리자 활성화 필요\n" +
                "  - API 제한: 분당 30,000 입력 토큰 (Tier 1)\n" +
                "  - 최대 출력: 8192 토큰 (매우 긴 응답 가능)\n\n" +
                "🚀 Rate Limit 증가:\n" +
                "  console.anthropic.com에서 크레딧 구매로 업그레이드\n" +
                "  Tier 2($40): 80K, Tier 3($200): 160K, Tier 4($400): 400K";
            
            AddAIMessage(MarkdownToPlainText.Convert(helpMessage));
        }

        private void InputTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
            {
                e.Handled = true;
                SendButton_Click(sender, e);
            }
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isProcessing)
                return;

            var userMessage = InputTextBox.Text.Trim();
            
            if (string.IsNullOrWhiteSpace(userMessage))
                return;

            try
            {
                _isProcessing = true;
                SendButton.IsEnabled = false;
                InputTextBox.IsEnabled = false;
                InputTextBox.Text = "";

                // 사용자 메시지 표시
                AddUserMessage(userMessage);

                // 로딩 표시
                ShowLoading("AI가 생각하고 있습니다...");

                // 대화 기록에 추가 (첫 메시지에는 PDF 파일만 document로 첨부)
                if (_conversationHistory.Count == 0 && _departmentAttachedFiles.Count > 0)
                {
                    // PDF 파일만 필터링
                    var pdfFiles = _departmentAttachedFiles
                        .Where(f => f.MediaType == "application/pdf")
                        .ToList();
                    
                    if (pdfFiles.Count > 0)
                    {
                        // 첫 메시지에 PDF 문서 첨부
                        _conversationHistory.Add(ClaudeMessage.CreateWithDocuments("user", userMessage, pdfFiles));
                        System.Diagnostics.Debug.WriteLine($"✅ 첫 메시지에 PDF 문서 {pdfFiles.Count}개 첨부");
                    }
                    else
                    {
                        // PDF가 아닌 경우 일반 메시지
                        _conversationHistory.Add(new ClaudeMessage
                        {
                            Role = "user",
                            Content = userMessage
                        });
                    }
                }
                else
                {
                    // 일반 메시지
                    _conversationHistory.Add(new ClaudeMessage
                    {
                        Role = "user",
                        Content = userMessage
                    });
                }

                // 대화 기록 제한 (웹검색 사용 시 더 적극적으로 토큰 절약)
                int maxMessages = _isWebSearchEnabled ? MaxConversationMessagesWithWebSearch : MaxConversationMessages;
                if (_conversationHistory.Count > maxMessages)
                {
                    var removeCount = _conversationHistory.Count - maxMessages;
                    _conversationHistory.RemoveRange(0, removeCount);
                    System.Diagnostics.Debug.WriteLine($"⚠️ 대화 기록 정리: {removeCount}개 메시지 제거 (최대: {maxMessages})");
                }

                // 시스템 프롬프트 준비 (부서 지침 + 첨부 파일 내용)
                string systemPrompt = await BuildSystemPromptAsync();

                // Claude API 호출 (Tool Use 활성화, 웹검색 활성화 여부 전달)
                // 주의: SendMessageWithToolsAsync가 이미 대화 기록에 응답을 추가함
                var response = await _client.SendMessageWithToolsAsync(
                    _conversationHistory,
                    ClaudeTools.GetAvailableTools(),
                    systemPrompt,
                    _isWebSearchEnabled);

                // AI 응답 표시 - 모든 text 블록을 합쳐서 표시 (웹검색 결과 포함)
                var textBlocks = response.Content.Where(c => c.Type == "text").ToList();
                if (textBlocks.Any())
                {
                    // 모든 텍스트 블록을 합침
                    var fullText = string.Join("\n\n", textBlocks.Select(t => t.Text));
                    
                    // 마크다운을 평문으로 변환 (출처 표기 제거)
                    var plainText = MarkdownToPlainText.Convert(fullText);
                    AddAIMessage(plainText);
                }
                else
                {
                    AddAIMessage("죄송합니다. 응답을 생성할 수 없습니다.");
                }

                HideLoading();
            }
            catch (Exception ex)
            {
                HideLoading();
                
                // Rate limit 오류 특별 처리
                string errorMessage;
                if (ex.Message.Contains("rate limit"))
                {
                    errorMessage = "⚠️ API Rate Limit (분당 30,000 입력 토큰) 초과!\n\n" +
                                  "즉시 해결:\n" +
                                  "1. 1분 기다린 후 재시도\n" +
                                  "2. 웹검색 끄기 (토큰 대량 소비)\n" +
                                  "3. 부서 변경으로 대화 기록 초기화\n\n" +
                                  "🚀 영구 해결 (Rate Limit 증가):\n" +
                                  "1. https://console.anthropic.com 접속\n" +
                                  "2. Settings → Billing에서 크레딧 구매\n" +
                                  "3. Tier 2: $40 → 80,000 토큰/분 (2.7배)\n" +
                                  "4. Tier 3: $200 → 160,000 토큰/분 (5.3배)\n" +
                                  "5. Tier 4: $400 → 400,000 토큰/분 (13배!)\n\n" +
                                  "💡 현재: Tier 1, 최대 출력 8192 토큰";
                }
                else
                {
                    errorMessage = $"❌ 오류가 발생했습니다:\n\n{ex.Message}";
                }
                
                AddAIMessage(MarkdownToPlainText.Convert(errorMessage));
                System.Diagnostics.Debug.WriteLine($"채팅 오류: {ex}");
            }
            finally
            {
                _isProcessing = false;
                SendButton.IsEnabled = true;
                InputTextBox.IsEnabled = true;
                InputTextBox.Focus();
            }
        }

        private void AddUserMessage(string message)
        {
            var border = new Border
            {
                Style = (Style)FindResource("UserMessageStyle")
            };

            var textBox = new TextBox
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brushes.White,
                FontSize = 13,
                IsReadOnly = true,  // 읽기 전용 (선택은 가능, 편집 불가)
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Cursor = Cursors.Arrow,
                IsTabStop = false
            };

            border.Child = textBox;
            ChatPanel.Children.Add(border);

            ScrollToBottom();
        }

        private void AddAIMessage(string message)
        {
            var border = new Border
            {
                Style = (Style)FindResource("AIMessageStyle")
            };

            var textBox = new TextBox
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
                FontSize = 13,
                IsReadOnly = true,  // 읽기 전용 (선택은 가능, 편집 불가)
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Cursor = Cursors.Arrow,
                IsTabStop = false
            };

            border.Child = textBox;
            ChatPanel.Children.Add(border);

            ScrollToBottom();
        }

        private void ShowLoading(string message = "처리 중...")
        {
            LoadingText.Text = message;
            LoadingIndicator.Visibility = Visibility.Visible;
        }

        private void HideLoading()
        {
            LoadingIndicator.Visibility = Visibility.Collapsed;
        }

        private void ScrollToBottom()
        {
            ChatScrollViewer.ScrollToEnd();
        }

        private async System.Threading.Tasks.Task<string> BuildSystemPromptAsync()
        {
            var promptParts = new List<string>();

            // 부서 지침 추가
            if (!string.IsNullOrWhiteSpace(_currentGuideline) && _selectedDepartment?.id != null)
            {
                promptParts.Add($"[{_selectedDepartment.name} 부서 지침]\n{_currentGuideline}");
            }

            // 부서 첨부 파일 중 PDF가 아닌 파일들을 텍스트로 변환하여 추가
            if (_departmentAttachedFiles.Count > 0)
            {
                var nonPdfFiles = _departmentAttachedFiles
                    .Where(f => f.MediaType != "application/pdf")
                    .ToList();
                
                foreach (var file in nonPdfFiles)
                {
                    try
                    {
                        string filePath = "";
                        
                        // 새 방식: 파일 경로 사용
                        if (!string.IsNullOrEmpty(file.FilePath))
                        {
                            // 백엔드 데이터 폴더의 파일 경로 구성
                            string backendDataPath = Path.Combine(
                                Directory.GetParent(System.Reflection.Assembly.GetExecutingAssembly().Location).FullName,
                                "..", "..", "..", "backend", "data", "guidelines", file.FilePath
                            );
                            filePath = Path.GetFullPath(backendDataPath);
                        }
                        // 구 방식: base64 데이터 사용 (하위 호환성)
                        else if (!string.IsNullOrEmpty(file.Base64Data))
                        {
                            byte[] fileBytes = Convert.FromBase64String(file.Base64Data);
                            filePath = Path.Combine(Path.GetTempPath(), file.FileName);
                            await File.WriteAllBytesAsync(filePath, fileBytes);
                        }
                        
                        if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
                        {
                            // DocumentReader로 읽기
                            string content = await DocumentReader.ReadDocumentAsync(filePath);
                            
                            // 임시 파일이었다면 삭제
                            if (!string.IsNullOrEmpty(file.Base64Data) && string.IsNullOrEmpty(file.FilePath))
                            {
                                File.Delete(filePath);
                            }
                            
                            if (!string.IsNullOrWhiteSpace(content) && !content.StartsWith("❌"))
                            {
                                promptParts.Add($"[첨부된 파일: {file.FileName}]\n{content}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"⚠️ 파일 변환 오류 ({file.FileName}): {ex.Message}");
                    }
                }
            }

            // 첨부 파일 내용 추가 (RAG)
            if (!string.IsNullOrWhiteSpace(_attachedFileContent))
            {
                promptParts.Add($"[첨부된 파일: {_attachedFileName}]\n{_attachedFileContent}");
                
                // 요약된 파일인지 확인 (요약본에는 "💡 구체적인" 또는 "query_" 메시지가 포함됨)
                bool isSummary = _attachedFileContent.Contains("💡 구체적인") || 
                                 _attachedFileContent.Contains("query_data_file") ||
                                 _attachedFileContent.Contains("query_document");
                
                if (isSummary && !string.IsNullOrEmpty(_attachedFilePath))
                {
                    promptParts.Add($"\n중요: 이 파일은 크기가 커서 요약본이 제공되었습니다.");
                    promptParts.Add($"구체적인 데이터나 내용이 필요하면 다음 도구를 사용하세요:");
                    promptParts.Add($"- query_data_file: CSV/Excel 파일의 특정 데이터 조회");
                    promptParts.Add($"- query_document: PDF/Word/PowerPoint의 특정 페이지나 내용 검색");
                    promptParts.Add($"파일 경로: {_attachedFilePath}");
                    promptParts.Add($"\n⚠️ 제약사항: 시각적 차트나 그래프는 생성할 수 없습니다. 텍스트 기반 분석, 통계, 표 형식의 결과만 제공하세요.");
                }
                else
                {
                    promptParts.Add("\n중요: 위 첨부 파일의 내용을 기반으로 사용자의 질문에 답변해주세요. 파일에 있는 정보를 참고하여 정확하고 구체적인 답변을 제공하세요.");
                    promptParts.Add("⚠️ 제약사항: 시각적 차트나 그래프는 생성할 수 없습니다. 텍스트 기반 분석과 표 형식의 결과만 제공하세요.");
                }
            }

            return promptParts.Count > 0 ? string.Join("\n\n" + new string('=', 50) + "\n\n", promptParts) : null;
        }

        private async void AttachFile_Click(object sender, RoutedEventArgs e)
        {
            // 파일 선택 대화상자
            var openFileDialog = new OpenFileDialog
            {
                Title = "파일 선택",
                Filter = "모든 지원 파일|*.pdf;*.xlsx;*.xls;*.csv;*.txt;*.docx;*.pptx;*.hwp|" +
                        "PDF 파일|*.pdf|" +
                        "Excel 파일|*.xlsx;*.xls|" +
                        "CSV 파일|*.csv|" +
                        "텍스트 파일|*.txt|" +
                        "Word 파일|*.docx|" +
                        "PowerPoint 파일|*.pptx|" +
                        "한글 파일|*.hwp|" +
                        "모든 파일|*.*",
                FilterIndex = 1,
                Multiselect = false
            };

            if (openFileDialog.ShowDialog() != true)
                return;

            try
            {
                AttachFileButton.IsEnabled = false;
                ShowLoading("파일 읽는 중...");

                var filePath = openFileDialog.FileName;
                _attachedFileName = Path.GetFileName(filePath);
                _attachedFilePath = filePath; // 전체 경로 저장 (드릴다운용)

                // DocumentReader를 사용하여 파일 내용 읽기
                _attachedFileContent = await DocumentReader.ReadDocumentAsync(filePath);

                if (string.IsNullOrWhiteSpace(_attachedFileContent) || 
                    _attachedFileContent.StartsWith("❌"))
                {
                    MessageBox.Show(
                        $"파일 '{_attachedFileName}'을(를) 읽을 수 없습니다.\n\n" +
                        "지원되는 파일 형식인지 확인해주세요.",
                        "오류",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    _attachedFileContent = null;
                    _attachedFileName = null;
                    _attachedFilePath = null;
                    return;
                }

                // 첨부 파일 표시
                AttachedFileNameText.Text = $"📄 {_attachedFileName} ({_attachedFileContent.Length:N0} 글자)";
                AttachedFilesPanel.Visibility = Visibility.Visible;

                HideLoading();

                AddAIMessage($"✅ 파일 '{_attachedFileName}'이(가) 첨부되었습니다.\n\n이제 이 파일 내용을 기반으로 질문하실 수 있습니다.");
            }
            catch (Exception ex)
            {
                HideLoading();
                MessageBox.Show(
                    $"파일을 읽는 중 오류가 발생했습니다:\n\n{ex.Message}",
                    "오류",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                _attachedFileContent = null;
                _attachedFileName = null;
                _attachedFilePath = null;
            }
            finally
            {
                AttachFileButton.IsEnabled = true;
            }
        }

        private void RemoveAttachment_Click(object sender, RoutedEventArgs e)
        {
            _attachedFileContent = null;
            _attachedFileName = null;
            _attachedFilePath = null;
            AttachedFilesPanel.Visibility = Visibility.Collapsed;
            AddAIMessage("📎 첨부 파일이 제거되었습니다.");
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            
            // 리소스 정리
            _client?.Dispose();
            _conversationHistory?.Clear();
        }
    }
}

