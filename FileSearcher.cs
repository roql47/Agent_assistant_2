using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace AgentAssistant
{
    /// <summary>
    /// 전체 컴퓨터에서 파일을 검색하는 클래스
    /// </summary>
    public static class FileSearcher
    {
        // 검색 결과 캐시 (파일명 → 경로 목록)
        private static Dictionary<string, List<string>> _searchCache = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        
        // 캐시 만료 시간 (5분)
        private static Dictionary<string, DateTime> _cacheExpiry = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(5);

        /// <summary>
        /// 파일 이름으로 전체 컴퓨터에서 검색
        /// </summary>
        /// <param name="fileName">검색할 파일 이름 (예: "예산안.xlsx", "*.xlsx")</param>
        /// <param name="maxResults">최대 결과 개수 (기본: 20)</param>
        /// <returns>검색 결과 목록</returns>
        public static List<string> SearchByFileName(string fileName, int maxResults = 20)
        {
            try
            {
                // 캐시 확인
                if (_searchCache.TryGetValue(fileName, out var cachedResults))
                {
                    if (_cacheExpiry.TryGetValue(fileName, out var expiry) && DateTime.Now < expiry)
                    {
                        System.Diagnostics.Debug.WriteLine($"🔍 캐시에서 검색 결과 반환: {fileName} ({cachedResults.Count}개)");
                        return cachedResults;
                    }
                }

                System.Diagnostics.Debug.WriteLine($"🔍 전역 검색 시작: {fileName}");

                var results = new List<string>();

                // 1단계: Windows Search API 시도 (빠름)
                try
                {
                    results = SearchUsingWindowsSearch(fileName, maxResults);
                    if (results.Count > 0)
                    {
                        System.Diagnostics.Debug.WriteLine($"✅ Windows Search로 {results.Count}개 파일 발견");
                        CacheResults(fileName, results);
                        return results;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"⚠️ Windows Search 실패: {ex.Message}");
                }

                // 2단계: 일반적인 사용자 폴더 검색 (중간 속도)
                results = SearchCommonUserFolders(fileName, maxResults);
                if (results.Count > 0)
                {
                    System.Diagnostics.Debug.WriteLine($"✅ 사용자 폴더에서 {results.Count}개 파일 발견");
                    CacheResults(fileName, results);
                    return results;
                }

                // 3단계: 전체 드라이브 스캔 (느림 - 마지막 수단)
                System.Diagnostics.Debug.WriteLine($"⚠️ 전체 드라이브 스캔 시작 (시간이 걸릴 수 있음)");
                results = SearchAllDrives(fileName, maxResults);
                
                System.Diagnostics.Debug.WriteLine($"✅ 전체 검색 완료: {results.Count}개 파일 발견");
                CacheResults(fileName, results);
                return results;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ 파일 검색 오류: {ex.Message}");
                return new List<string>();
            }
        }

        /// <summary>
        /// Windows Search API를 사용한 검색
        /// </summary>
        private static List<string> SearchUsingWindowsSearch(string fileName, int maxResults)
        {
            var results = new List<string>();

            try
            {
                // Windows Search API는 .NET Core에서 OleDb를 지원하지 않음
                // 향후 Windows.Storage.Search 또는 COM 인터페이스로 구현 가능
                throw new NotSupportedException("Windows Search API는 .NET Core에서 직접 지원되지 않습니다.");
            }
            catch
            {
                // Windows Search 실패 시 빈 결과 반환
                return results;
            }
        }

        /// <summary>
        /// 일반적인 사용자 폴더에서 검색 (Documents, Desktop, Downloads 등)
        /// </summary>
        private static List<string> SearchCommonUserFolders(string fileName, int maxResults)
        {
            var results = new List<string>();

            try
            {
                var searchFolders = new List<string>
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                };

                foreach (var folder in searchFolders)
                {
                    if (!Directory.Exists(folder))
                        continue;

                    try
                    {
                        var files = Directory.GetFiles(folder, fileName, SearchOption.AllDirectories);
                        results.AddRange(files);

                        if (results.Count >= maxResults)
                        {
                            return results.Take(maxResults).ToList();
                        }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // 접근 권한 없는 폴더는 건너뛰기
                        continue;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"⚠️ 폴더 검색 오류 ({folder}): {ex.Message}");
                        continue;
                    }
                }

                return results.Distinct().Take(maxResults).ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ 사용자 폴더 검색 오류: {ex.Message}");
                return results;
            }
        }

        /// <summary>
        /// 모든 드라이브를 검색 (느림)
        /// </summary>
        private static List<string> SearchAllDrives(string fileName, int maxResults)
        {
            var results = new List<string>();

            try
            {
                var drives = DriveInfo.GetDrives()
                    .Where(d => d.IsReady && (d.DriveType == DriveType.Fixed || d.DriveType == DriveType.Removable))
                    .ToList();

                foreach (var drive in drives)
                {
                    try
                    {
                        System.Diagnostics.Debug.WriteLine($"🔍 드라이브 검색 중: {drive.Name}");
                        
                        // 시스템 폴더 제외
                        var excludedFolders = new[] { 
                            "Windows", "Program Files", "Program Files (x86)", 
                            "$Recycle.Bin", "System Volume Information",
                            "ProgramData", "AppData"
                        };

                        var driveResults = SearchDirectory(drive.RootDirectory.FullName, fileName, excludedFolders, maxResults - results.Count);
                        results.AddRange(driveResults);

                        if (results.Count >= maxResults)
                        {
                            break;
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"⚠️ 드라이브 검색 오류 ({drive.Name}): {ex.Message}");
                        continue;
                    }
                }

                return results.Distinct().Take(maxResults).ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ 전체 드라이브 검색 오류: {ex.Message}");
                return results;
            }
        }

        /// <summary>
        /// 디렉토리 검색 (재귀적, 제외 폴더 지원)
        /// </summary>
        private static List<string> SearchDirectory(string directory, string searchPattern, string[] excludedFolders, int maxResults)
        {
            var results = new List<string>();

            try
            {
                // 현재 디렉토리에서 파일 검색
                try
                {
                    var files = Directory.GetFiles(directory, searchPattern, SearchOption.TopDirectoryOnly);
                    results.AddRange(files);

                    if (results.Count >= maxResults)
                    {
                        return results.Take(maxResults).ToList();
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    return results;
                }

                // 하위 디렉토리 검색
                try
                {
                    var subDirs = Directory.GetDirectories(directory);
                    
                    foreach (var subDir in subDirs)
                    {
                        var dirName = Path.GetFileName(subDir);
                        
                        // 제외 폴더 확인
                        if (excludedFolders.Any(excluded => dirName.Equals(excluded, StringComparison.OrdinalIgnoreCase)))
                        {
                            continue;
                        }

                        // 숨김/시스템 폴더 건너뛰기
                        try
                        {
                            var dirInfo = new DirectoryInfo(subDir);
                            if ((dirInfo.Attributes & FileAttributes.Hidden) == FileAttributes.Hidden ||
                                (dirInfo.Attributes & FileAttributes.System) == FileAttributes.System)
                            {
                                continue;
                            }
                        }
                        catch
                        {
                            continue;
                        }

                        var subResults = SearchDirectory(subDir, searchPattern, excludedFolders, maxResults - results.Count);
                        results.AddRange(subResults);

                        if (results.Count >= maxResults)
                        {
                            break;
                        }
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    return results;
                }

                return results;
            }
            catch (Exception)
            {
                return results;
            }
        }

        /// <summary>
        /// 검색 결과 캐싱
        /// </summary>
        private static void CacheResults(string fileName, List<string> results)
        {
            _searchCache[fileName] = results;
            _cacheExpiry[fileName] = DateTime.Now.Add(CacheLifetime);
        }

        /// <summary>
        /// 캐시 초기화
        /// </summary>
        public static void ClearCache()
        {
            _searchCache.Clear();
            _cacheExpiry.Clear();
        }

        /// <summary>
        /// 검색 결과를 사용자 친화적인 문자열로 변환
        /// </summary>
        public static string FormatSearchResults(List<string> results, string fileName)
        {
            if (results == null || results.Count == 0)
            {
                return $"❌ '{fileName}' 파일을 찾을 수 없습니다.\n\n" +
                       "팁:\n" +
                       "- 파일 이름의 철자를 확인해주세요\n" +
                       "- 와일드카드를 사용해보세요 (예: *.xlsx)\n" +
                       "- 파일이 외장 드라이브에 있다면 연결되어 있는지 확인하세요";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"🔍 '{fileName}' 검색 결과: {results.Count}개 발견\n");

            for (int i = 0; i < results.Count; i++)
            {
                var filePath = results[i];
                var fileInfo = new FileInfo(filePath);
                
                sb.AppendLine($"{i + 1}. {filePath}");
                sb.AppendLine($"   크기: {FormatFileSize(fileInfo.Length)} | 수정일: {fileInfo.LastWriteTime:yyyy-MM-dd HH:mm}");
                
                if (i < results.Count - 1)
                {
                    sb.AppendLine();
                }
            }

            if (results.Count == 1)
            {
                sb.AppendLine("\n💡 파일이 1개만 발견되었습니다. 자동으로 이 파일을 사용합니다.");
            }
            else
            {
                sb.AppendLine($"\n💡 여러 파일이 발견되었습니다. 특정 파일을 선택하려면 전체 경로를 지정해주세요.");
            }

            return sb.ToString();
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
    }
}

