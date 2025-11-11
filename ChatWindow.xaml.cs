using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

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
        private const int MaxConversationMessages = 10; // 최근 10개 메시지만 유지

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
                    }
                }
            }
            catch (Exception)
            {
                // 지침 로드 실패 시 조용히 무시
                _currentGuideline = null;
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
                ? "🌐 웹검색이 활성화되었습니다." 
                : "🌐 웹검색이 비활성화되었습니다.";
            AddAIMessage(MarkdownToPlainText.Convert(statusMessage));
        }

        private void Help_Click(object sender, RoutedEventArgs e)
        {
            var helpMessage = 
                "💡 사용 가능한 기능:\n\n" +
                "🌐 웹검색 (Claude 내장):\n" +
                "  상단의 지구본(🌐) 버튼을 클릭하여 웹검색 켜기/끄기\n" +
                "  활성화하면 Claude가 필요시 자동으로 웹검색을 수행합니다\n" +
                "  검색 결과 출처가 자동으로 인용됩니다\n\n" +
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
                "🔍 파일 검색:\n" +
                "  \"C:\\Users\\Documents에서 .xlsx 파일 찾아줘\"\n\n" +
                "📁 디렉토리 목록:\n" +
                "  \"C:\\Users\\Documents 폴더 목록 보여줘\"\n\n" +
                "💬 일반 대화:\n" +
                "  모든 질문과 대화가 가능합니다!\n\n" +
                "📂 지원 형식:\n" +
                "  Excel (.xlsx, .xls), Word (.docx), PowerPoint (.pptx)\n" +
                "  PDF (.pdf), 한글 (.hwp)\n\n" +
                "⚠️ 참고:\n" +
                "  - 파일 접근: Documents, Desktop, Downloads 폴더만 가능\n" +
                "  - 웹검색: Console에서 조직 관리자 활성화 필요";
            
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

                // 대화 기록에 추가
                _conversationHistory.Add(new ClaudeMessage
                {
                    Role = "user",
                    Content = userMessage
                });

                // 대화 기록 제한 (웹검색 사용 시 토큰 절약)
                if (_conversationHistory.Count > MaxConversationMessages)
                {
                    var removeCount = _conversationHistory.Count - MaxConversationMessages;
                    _conversationHistory.RemoveRange(0, removeCount);
                    System.Diagnostics.Debug.WriteLine($"⚠️ 대화 기록 정리: {removeCount}개 메시지 제거");
                }

                // 시스템 프롬프트 준비 (부서 지침 포함)
                string systemPrompt = null;
                if (!string.IsNullOrWhiteSpace(_currentGuideline) && _selectedDepartment?.id != null)
                {
                    systemPrompt = $"다음은 '{_selectedDepartment.name}' 부서의 업무 지침입니다. 사용자의 질문에 답변할 때 이 지침을 참고하여 답변해주세요.\n\n" +
                                  $"=== {_selectedDepartment.name} 부서 지침 ===\n" +
                                  $"{_currentGuideline}\n" +
                                  $"==============================\n\n" +
                                  $"위 지침을 바탕으로 사용자의 질문에 답변해주세요.";
                }

                // Claude API 호출 (Tool Use 활성화, 웹검색 활성화 여부 전달)
                var response = await _client.SendMessageWithToolsAsync(
                    _conversationHistory,
                    ClaudeTools.GetAvailableTools(),
                    systemPrompt,
                    _isWebSearchEnabled);

                // 응답 추가
                _conversationHistory.Add(new ClaudeMessage
                {
                    Role = "assistant",
                    Content = response.Content
                });

                // AI 응답 표시
                var textContent = response.Content.FirstOrDefault(c => c.Type == "text");
                if (textContent != null && !string.IsNullOrWhiteSpace(textContent.Text))
                {
                    // 마크다운을 평문으로 변환
                    var plainText = MarkdownToPlainText.Convert(textContent.Text);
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
                var errorMessage = $"❌ 오류가 발생했습니다:\n\n{ex.Message}";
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

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            
            // 리소스 정리
            _client?.Dispose();
            _conversationHistory?.Clear();
        }
    }
}

