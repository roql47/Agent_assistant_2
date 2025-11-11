using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using Wpf.Ui.Controls;

namespace AgentAssistant
{
    public partial class DatePickerDialog : FluentWindow
    {
        public DateTime SelectedDate { get; private set; }
        public string SelectedTime { get; private set; } = "오후 2:00";
        public string SelectedDepartmentId { get; private set; } = "local-pc";

        public DatePickerDialog(BoardItem boardItem)
        {
            InitializeComponent();
            
            // 게시글 제목 표시
            BoardTitleText.Text = $"게시글: {boardItem.Title}";
            
            // 기본값 설정
            SelectedDate = DateTime.Today;
            DatePickerControl.SelectedDate = DateTime.Today;
            
            // 부서 목록 로드
            _ = LoadDepartmentsAsync();
        }
        
        /// <summary>
        /// 권한이 있는 부서 목록 로드
        /// </summary>
        private async Task LoadDepartmentsAsync()
        {
            try
            {
                var departments = new List<DynamicDepartment>();
                
                // 기본 "내PC" 부서 항상 추가
                departments.Add(new DynamicDepartment
                {
                    Id = "local-pc",
                    Name = "내PC",
                    Description = "로컬 PC에 저장"
                });
                
                // 사용자 권한 코드 로드
                var userAccessCodes = UserAccessCodes.Load();
                
                // 저장된 동기화 설정에서 서버 URL 가져오기
                var syncSettings = SyncSettings.Load();
                
                if (!string.IsNullOrWhiteSpace(syncSettings.ServerUrl))
                {
                    try
                    {
                        using (var client = new HttpClient())
                        {
                            var serverUrl = syncSettings.ServerUrl.TrimEnd('/');
                            var response = await client.GetAsync($"{serverUrl}/api/departments");
                            
                            if (response.IsSuccessStatusCode)
                            {
                                var json = await response.Content.ReadAsStringAsync();
                                var result = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(json);
                                
                                if (result?["departments"] != null)
                                {
                                    var departmentsArray = result["departments"] as Newtonsoft.Json.Linq.JArray;
                                    if (departmentsArray != null)
                                    {
                                        foreach (var item in departmentsArray)
                                        {
                                            var accessCode = item["access_code"]?.ToString() ?? "";
                                            
                                            // 권한 체크
                                            if (userAccessCodes.CanAccess(accessCode))
                                            {
                                                var deptName = item["name"]?.ToString() ?? "Unknown";
                                                
                                                // 권한 코드가 있으면 🔑 표시
                                                if (!string.IsNullOrWhiteSpace(accessCode))
                                                {
                                                    deptName = $"🔑 {deptName}";
                                                }
                                                
                                                departments.Add(new DynamicDepartment
                                                {
                                                    Id = item["id"]?.ToString() ?? "",
                                                    Name = deptName,
                                                    Description = item["description"]?.ToString() ?? ""
                                                });
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"부서 목록 로드 오류: {ex.Message}");
                    }
                }
                
                // UI 업데이트
                DepartmentComboBox.ItemsSource = departments;
                DepartmentComboBox.SelectedIndex = 0; // 기본값: 내PC
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"LoadDepartmentsAsync 오류: {ex.Message}");
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (!DatePickerControl.SelectedDate.HasValue)
            {
                System.Windows.MessageBox.Show("날짜를 선택해주세요.", "입력 오류", System.Windows.MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            if (string.IsNullOrWhiteSpace(TimeInput.Text))
            {
                System.Windows.MessageBox.Show("시간을 입력해주세요.", "입력 오류", System.Windows.MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            if (DepartmentComboBox.SelectedItem == null)
            {
                System.Windows.MessageBox.Show("부서를 선택해주세요.", "입력 오류", System.Windows.MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            SelectedDate = DatePickerControl.SelectedDate.Value.Date;
            SelectedTime = TimeInput.Text.Trim();
            
            // 선택된 부서 ID 저장
            if (DepartmentComboBox.SelectedItem is DynamicDepartment selectedDept)
            {
                SelectedDepartmentId = selectedDept.Id;
            }
            
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}











