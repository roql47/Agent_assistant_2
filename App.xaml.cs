using System;
using System.Windows;
using System.Windows.Threading;
using OfficeOpenXml;

namespace AgentAssistant
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // 예외 처리 핸들러 등록
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            
            // 애플리케이션 시작 시 초기화 작업
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            
            // EPPlus 라이센스 초기화 (비상업적 용도)
            try
            {
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                System.Diagnostics.Debug.WriteLine("✅ EPPlus 라이센스 설정 완료");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ EPPlus 라이센스 설정 오류: {ex.Message}");
            }
            
            // .env 파일 로드
            try
            {
                EnvLoader.Load();
                
                // API 키 확인 (경고만 표시, 앱은 계속 실행)
                if (!EnvLoader.HasClaudeApiKey())
                {
                    System.Diagnostics.Debug.WriteLine("⚠️ Claude API 키가 설정되지 않았습니다. 채팅 기능을 사용하려면 .env 파일을 생성하세요.");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("✅ Claude API 키 로드 완료");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ .env 파일 로드 오류: {ex.Message}");
            }
            
            // 평문 쿠키 파일을 암호화 파일로 자동 마이그레이션
            CookieMigrationHelper.AutoMigrate();
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                $"오류가 발생했습니다:\n\n{e.Exception.Message}\n\n{e.Exception.StackTrace}",
                "에러",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var exception = e.ExceptionObject as Exception;
            MessageBox.Show(
                $"심각한 오류가 발생했습니다:\n\n{exception?.Message}\n\n{exception?.StackTrace}",
                "심각한 에러",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}


