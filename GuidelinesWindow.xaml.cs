using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AgentAssistant
{
    public partial class GuidelinesWindow : Window
    {
        private HttpClient _httpClient;
        private string _backendUrl = "http://localhost:5000";
        private List<Department> _departments;
        private Department _selectedDepartment;

        public class Department
        {
            public string id { get; set; }
            public string name { get; set; }
            public string description { get; set; }
            public string access_code { get; set; }
            public string created_at { get; set; }
            public string updated_at { get; set; }
        }

        public class GuidelineData
        {
            public string department_id { get; set; }
            public string department_name { get; set; }
            public string guidelines { get; set; }
            public string created_at { get; set; }
            public string updated_at { get; set; }
        }

        public class ApiResponse<T>
        {
            public bool success { get; set; }
            public T data { get; set; }
            public string message { get; set; }
        }

        public GuidelinesWindow()
        {
            InitializeComponent();

            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(10);

            // 창 위치 설정
            Left = SystemParameters.PrimaryScreenWidth - Width - 100;
            Top = 100;

            // 이벤트 핸들러 등록
            GuidelinesTextBox.TextChanged += GuidelinesTextBox_TextChanged;

            // 부서 목록 불러오기
            LoadDepartments();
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

                    DepartmentComboBox.ItemsSource = _departments;

                    if (_departments.Count > 0)
                    {
                        StatusText.Text = $"{_departments.Count}개의 부서가 등록되어 있습니다.";
                    }
                    else
                    {
                        StatusText.Text = "등록된 부서가 없습니다. 먼저 부서를 생성해주세요.";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"부서 목록을 불러오는 중 오류가 발생했습니다:\n\n{ex.Message}\n\n" +
                    "백엔드 서버가 실행 중인지 확인하세요.",
                    "오류",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void DepartmentComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DepartmentComboBox.SelectedItem == null)
            {
                SaveButton.IsEnabled = false;
                DeleteButton.IsEnabled = false;
                GuidelinesTextBox.IsEnabled = false;
                GuidelinesTextBox.Text = "";
                return;
            }

            _selectedDepartment = DepartmentComboBox.SelectedItem as Department;
            GuidelinesTextBox.IsEnabled = true;
            SaveButton.IsEnabled = true;

            // 기존 지침 불러오기
            await LoadGuideline(_selectedDepartment.id);
        }

        private async System.Threading.Tasks.Task LoadGuideline(string departmentId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_backendUrl}/api/guidelines/{departmentId}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var jsonDoc = JsonDocument.Parse(content);
                    var root = jsonDoc.RootElement;

                    if (root.GetProperty("success").GetBoolean())
                    {
                        var guidelineElement = root.GetProperty("guideline");
                        var guideline = JsonSerializer.Deserialize<GuidelineData>(guidelineElement.GetRawText());

                        GuidelinesTextBox.Text = guideline.guidelines ?? "";
                        DeleteButton.IsEnabled = true;

                        StatusText.Text = $"마지막 수정: {FormatDateTime(guideline.updated_at)}";
                    }
                }
                else
                {
                    // 지침이 없는 경우
                    GuidelinesTextBox.Text = "";
                    DeleteButton.IsEnabled = false;
                    StatusText.Text = "이 부서의 지침이 아직 없습니다.";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"지침을 불러오는 중 오류가 발생했습니다:\n\n{ex.Message}",
                    "오류",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void GuidelinesTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var text = GuidelinesTextBox.Text;
            CharCountText.Text = $"{text.Length} 글자";
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDepartment == null)
            {
                MessageBox.Show("부서를 먼저 선택해주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var guidelines = GuidelinesTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(guidelines))
            {
                var result = MessageBox.Show(
                    "지침 내용이 비어있습니다. 계속 저장하시겠습니까?",
                    "확인",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                    return;
            }

            try
            {
                SaveButton.IsEnabled = false;
                SaveButton.Content = "저장 중...";

                var data = new
                {
                    department_name = _selectedDepartment.name,
                    guidelines = guidelines
                };

                var json = JsonSerializer.Serialize(data);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(
                    $"{_backendUrl}/api/guidelines/{_selectedDepartment.id}",
                    content);

                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var jsonDoc = JsonDocument.Parse(responseContent);
                    var root = jsonDoc.RootElement;

                    if (root.GetProperty("success").GetBoolean())
                    {
                        MessageBox.Show(
                            $"'{_selectedDepartment.name}' 부서의 지침이 성공적으로 저장되었습니다.",
                            "저장 완료",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);

                        DeleteButton.IsEnabled = true;

                        // 지침 정보 다시 불러오기
                        await LoadGuideline(_selectedDepartment.id);
                    }
                    else
                    {
                        var message = root.GetProperty("message").GetString();
                        MessageBox.Show(
                            $"저장 실패:\n{message}",
                            "오류",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                }
                else
                {
                    MessageBox.Show(
                        $"서버 오류: {response.StatusCode}",
                        "오류",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"저장 중 오류가 발생했습니다:\n\n{ex.Message}",
                    "오류",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                SaveButton.IsEnabled = true;
                SaveButton.Content = "💾 저장";
            }
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDepartment == null)
            {
                MessageBox.Show("부서를 먼저 선택해주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"'{_selectedDepartment.name}' 부서의 지침을 삭제하시겠습니까?\n\n이 작업은 되돌릴 수 없습니다.",
                "삭제 확인",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                DeleteButton.IsEnabled = false;
                DeleteButton.Content = "삭제 중...";

                var response = await _httpClient.DeleteAsync(
                    $"{_backendUrl}/api/guidelines/{_selectedDepartment.id}");

                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var jsonDoc = JsonDocument.Parse(responseContent);
                    var root = jsonDoc.RootElement;

                    if (root.GetProperty("success").GetBoolean())
                    {
                        MessageBox.Show(
                            "지침이 성공적으로 삭제되었습니다.",
                            "삭제 완료",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);

                        GuidelinesTextBox.Text = "";
                        DeleteButton.IsEnabled = false;
                        StatusText.Text = "이 부서의 지침이 삭제되었습니다.";
                    }
                    else
                    {
                        var message = root.GetProperty("message").GetString();
                        MessageBox.Show(
                            $"삭제 실패:\n{message}",
                            "오류",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                }
                else
                {
                    MessageBox.Show(
                        $"서버 오류: {response.StatusCode}",
                        "오류",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"삭제 중 오류가 발생했습니다:\n\n{ex.Message}",
                    "오류",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                DeleteButton.Content = "🗑️ 삭제";
            }
        }

        private string FormatDateTime(string isoDateTime)
        {
            try
            {
                if (string.IsNullOrEmpty(isoDateTime))
                    return "";

                var dt = DateTime.Parse(isoDateTime);
                // UTC를 로컬 시간으로 변환
                var localDt = dt.ToLocalTime();
                return localDt.ToString("yyyy-MM-dd HH:mm");
            }
            catch
            {
                return isoDateTime;
            }
        }
    }
}

