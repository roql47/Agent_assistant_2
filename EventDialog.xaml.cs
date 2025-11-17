using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Wpf.Ui.Controls;
using System.Threading.Tasks;

namespace AgentAssistant
{
    public partial class EventDialog : FluentWindow
    {
        private DateTime selectedDate;
        public List<CalendarEvent> EventList { get; private set; }

        public EventDialog(DateTime date, List<CalendarEvent> existingEvents)
        {
            InitializeComponent();
            selectedDate = date;
            EventList = new List<CalendarEvent>(existingEvents);
            
            DateText.Text = date.ToString("yyyy년 M월 d일 (ddd)");
            UpdateEventList();
        }

        private void UpdateEventList()
        {
            EventListControl.ItemsSource = null;
            EventListControl.ItemsSource = this.EventList;
            
            NoEventsText.Visibility = this.EventList.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void AddEvent_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TitleInput.Text))
            {
                System.Windows.MessageBox.Show("제목을 입력해주세요.", "입력 오류", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            var newEvent = new CalendarEvent
            {
                Title = TitleInput.Text.Trim(),
                Time = TimeInput.Text.Trim(),
                Description = DescriptionInput.Text.Trim()
            };

            EventList.Add(newEvent);
            UpdateEventList();

            // 입력 필드 초기화
            TitleInput.Text = "";
            TimeInput.Text = "오후 2:00";
            DescriptionInput.Text = "";
            
            TitleInput.Focus();
        }

        private void DeleteEvent_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button button && button.Tag is CalendarEvent eventToDelete)
            {
                var result = System.Windows.MessageBox.Show(
                    $"'{eventToDelete.Title}' 일정을 삭제하시겠습니까?",
                    "일정 삭제",
                    System.Windows.MessageBoxButton.YesNo,
                    System.Windows.MessageBoxImage.Question);

                if (result == System.Windows.MessageBoxResult.Yes)
                {
                    EventList.Remove(eventToDelete);
                    UpdateEventList();
                }
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private async void EventItem_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is System.Windows.FrameworkElement element && element.Tag is CalendarEvent calendarEvent)
            {
                if (!string.IsNullOrWhiteSpace(calendarEvent.Url))
                {
                    try
                    {
                        // 인트라넷 게시판 URL인지 확인
                        if (IsIntranetBoardUrl(calendarEvent.Url))
                        {
                            // 프론트엔드에서 게시글 내용 보여주기
                            await ShowBoardDetailAsync(calendarEvent);
                        }
                        else
                        {
                            // 일반 URL은 브라우저로 열기
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = calendarEvent.Url,
                                UseShellExecute = true
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Windows.MessageBox.Show($"링크 열기 실패:\n{ex.Message}", "오류", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                    }
                }
            }
        }
        
        /// <summary>
        /// 인트라넷 게시판 URL인지 확인
        /// </summary>
        private bool IsIntranetBoardUrl(string url)
        {
            return url.Contains("/WebSite/Basic/Board/BoardView.aspx") || 
                   url.Contains("Board");
        }
        
        /// <summary>
        /// 게시글 상세 내용 보기
        /// </summary>
        private async System.Threading.Tasks.Task ShowBoardDetailAsync(CalendarEvent calendarEvent)
        {
            try
            {
                // 로딩 표시
                var loadingWindow = new System.Windows.Window
                {
                    Title = "로딩 중...",
                    Width = 300,
                    Height = 100,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Content = new System.Windows.Controls.TextBlock
                    {
                        Text = "게시글을 불러오는 중...",
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                        VerticalAlignment = System.Windows.VerticalAlignment.Center,
                        FontSize = 14
                    }
                };
                loadingWindow.Show();
                
                // HttpIntranetCrawler를 사용하여 게시글 가져오기
                var crawler = new HttpIntranetCrawler();
                
                // 쿠키 로드 (게시글 URL에서 도메인 추출)
                var uri = new Uri(calendarEvent.Url);
                var baseUrl = $"{uri.Scheme}://{uri.Host}";
                crawler.LoadCookies(baseUrl);
                
                // 게시글 상세 정보 가져오기
                var boardDetail = await crawler.GetBoardDetailAsync(calendarEvent.Url);
                
                loadingWindow.Close();
                
                if (boardDetail != null)
                {
                    // BoardDetailWindow로 표시
                    var detailWindow = new BoardDetailWindow(boardDetail);
                    detailWindow.Owner = this;
                    detailWindow.ShowDialog();
                }
                else
                {
                    System.Windows.MessageBox.Show(
                        "게시글을 불러올 수 없습니다.\n브라우저에서 열기를 시도합니다.",
                        "알림",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Information);
                    
                    // 실패 시 브라우저로 열기
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = calendarEvent.Url,
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    $"게시글 불러오기 실패:\n{ex.Message}\n\n브라우저에서 열기를 시도합니다.",
                    "오류",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Warning);
                
                // 오류 시 브라우저로 열기
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = calendarEvent.Url,
                        UseShellExecute = true
                    });
                }
                catch { }
            }
        }
        
    }
}

