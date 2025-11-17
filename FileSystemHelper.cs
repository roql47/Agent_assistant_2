using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace AgentAssistant
{
    /// <summary>
    /// 안전한 파일 시스템 접근을 위한 헬퍼 클래스
    /// </summary>
    public static class FileSystemHelper
    {
        // 허용된 기본 경로들
        private static readonly List<string> AllowedBasePaths = new List<string>
        {
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
        };

        // 전역 검색으로 발견된 파일들 (자동으로 허용)
        private static readonly HashSet<string> GlobalSearchResults = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 파일 크기 제한 (10MB)
        private const long MaxFileSize = 10 * 1024 * 1024;

        /// <summary>
        /// 파일 경로가 안전한지 검증
        /// </summary>
        /// <param name="path">검증할 경로</param>
        /// <returns>안전 여부</returns>
        public static bool IsPathAllowed(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path))
                    return false;

                // 절대 경로로 변환
                var fullPath = Path.GetFullPath(path);

                // 전역 검색 결과에 포함된 파일인지 확인 (우선순위 높음)
                if (GlobalSearchResults.Contains(fullPath))
                {
                    return true;
                }

                // 허용된 기본 경로 중 하나로 시작하는지 확인
                return AllowedBasePaths.Any(basePath =>
                    fullPath.StartsWith(basePath, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 파일 읽기 (안전 검증 포함)
        /// </summary>
        /// <param name="filePath">파일 경로</param>
        /// <returns>파일 내용 또는 에러 메시지</returns>
        public static string SafeReadFile(string filePath)
        {
            try
            {
                // 경로 검증
                if (!IsPathAllowed(filePath))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({filePath})";
                }

                // 파일 존재 확인
                if (!File.Exists(filePath))
                {
                    return $"❌ 파일을 찾을 수 없습니다: {filePath}";
                }

                // 파일 크기 확인
                var fileInfo = new FileInfo(filePath);
                if (fileInfo.Length > MaxFileSize)
                {
                    return $"❌ 파일이 너무 큽니다 (최대 {MaxFileSize / 1024 / 1024}MB): {filePath}";
                }

                // 파일 읽기
                var content = File.ReadAllText(filePath);
                return content;
            }
            catch (Exception ex)
            {
                return $"❌ 파일 읽기 오류: {ex.Message}";
            }
        }

        /// <summary>
        /// 파일 쓰기 (안전 검증 포함)
        /// </summary>
        /// <param name="filePath">파일 경로</param>
        /// <param name="content">저장할 내용</param>
        /// <returns>결과 메시지</returns>
        public static string SafeWriteFile(string filePath, string content)
        {
            try
            {
                // 경로 검증
                if (!IsPathAllowed(filePath))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({filePath})";
                }

                // 내용 크기 확인
                if (content.Length > MaxFileSize)
                {
                    return $"❌ 내용이 너무 큽니다 (최대 {MaxFileSize / 1024 / 1024}MB)";
                }

                // 디렉토리 생성 (필요시)
                var directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // 파일 쓰기
                File.WriteAllText(filePath, content);
                return $"✅ 파일 저장 완료: {filePath}";
            }
            catch (Exception ex)
            {
                return $"❌ 파일 쓰기 오류: {ex.Message}";
            }
        }

        /// <summary>
        /// 파일 검색 (안전 검증 포함)
        /// </summary>
        /// <param name="directory">검색할 디렉토리</param>
        /// <param name="searchPattern">검색 패턴 (예: *.txt)</param>
        /// <param name="recursive">하위 디렉토리 포함 여부</param>
        /// <returns>파일 목록 또는 에러 메시지</returns>
        public static string SafeSearchFiles(string directory, string searchPattern = "*.*", bool recursive = false)
        {
            try
            {
                // 경로 검증
                if (!IsPathAllowed(directory))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({directory})";
                }

                // 디렉토리 존재 확인
                if (!Directory.Exists(directory))
                {
                    return $"❌ 디렉토리를 찾을 수 없습니다: {directory}";
                }

                // 파일 검색
                var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                var files = Directory.GetFiles(directory, searchPattern, searchOption);

                if (files.Length == 0)
                {
                    return $"📂 검색 결과 없음: {directory} (패턴: {searchPattern})";
                }

                // 결과 포맷팅
                var result = $"📂 검색 결과 ({files.Length}개):\n";
                foreach (var file in files.Take(50)) // 최대 50개만 표시
                {
                    var fileInfo = new FileInfo(file);
                    result += $"  - {Path.GetFileName(file)} ({FormatFileSize(fileInfo.Length)})\n";
                }

                if (files.Length > 50)
                {
                    result += $"  ... 외 {files.Length - 50}개\n";
                }

                return result;
            }
            catch (Exception ex)
            {
                return $"❌ 파일 검색 오류: {ex.Message}";
            }
        }

        /// <summary>
        /// 디렉토리 목록 조회 (안전 검증 포함)
        /// </summary>
        /// <param name="directory">조회할 디렉토리</param>
        /// <returns>파일/디렉토리 목록 또는 에러 메시지</returns>
        public static string SafeListDirectory(string directory)
        {
            try
            {
                // 경로 검증
                if (!IsPathAllowed(directory))
                {
                    return $"❌ 접근 거부: 허용되지 않은 경로입니다. ({directory})";
                }

                // 디렉토리 존재 확인
                if (!Directory.Exists(directory))
                {
                    return $"❌ 디렉토리를 찾을 수 없습니다: {directory}";
                }

                var result = $"📂 {directory}\n\n";

                // 하위 디렉토리
                var directories = Directory.GetDirectories(directory);
                if (directories.Length > 0)
                {
                    result += "📁 디렉토리:\n";
                    foreach (var dir in directories.Take(20)) // 최대 20개
                    {
                        result += $"  📁 {Path.GetFileName(dir)}/\n";
                    }
                    if (directories.Length > 20)
                    {
                        result += $"  ... 외 {directories.Length - 20}개\n";
                    }
                    result += "\n";
                }

                // 파일
                var files = Directory.GetFiles(directory);
                if (files.Length > 0)
                {
                    result += "📄 파일:\n";
                    foreach (var file in files.Take(30)) // 최대 30개
                    {
                        var fileInfo = new FileInfo(file);
                        result += $"  📄 {Path.GetFileName(file)} ({FormatFileSize(fileInfo.Length)})\n";
                    }
                    if (files.Length > 30)
                    {
                        result += $"  ... 외 {files.Length - 30}개\n";
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                return $"❌ 디렉토리 조회 오류: {ex.Message}";
            }
        }

        /// <summary>
        /// 파일 크기를 읽기 쉬운 형식으로 변환
        /// </summary>
        private static string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        /// <summary>
        /// 사용자 정의 경로 추가
        /// </summary>
        /// <param name="path">추가할 경로</param>
        public static void AddAllowedPath(string path)
        {
            try
            {
                var fullPath = Path.GetFullPath(path);
                if (!AllowedBasePaths.Contains(fullPath))
                {
                    AllowedBasePaths.Add(fullPath);
                }
            }
            catch
            {
                // 무시
            }
        }

        /// <summary>
        /// 허용된 경로 목록 가져오기
        /// </summary>
        public static List<string> GetAllowedPaths()
        {
            return new List<string>(AllowedBasePaths);
        }

        /// <summary>
        /// 전역 검색으로 발견된 파일을 허용 목록에 추가
        /// </summary>
        /// <param name="path">파일 경로</param>
        public static void AddGlobalSearchResult(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path))
                    return;

                var fullPath = Path.GetFullPath(path);
                
                // 파일이 실제로 존재하는지 확인
                if (File.Exists(fullPath))
                {
                    GlobalSearchResults.Add(fullPath);
                    System.Diagnostics.Debug.WriteLine($"✅ 전역 검색 결과 허용 목록에 추가: {fullPath}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ 전역 검색 결과 추가 실패: {ex.Message}");
            }
        }

        /// <summary>
        /// 전역 검색 결과 허용 목록 초기화
        /// </summary>
        public static void ClearGlobalSearchResults()
        {
            GlobalSearchResults.Clear();
        }
    }
}




