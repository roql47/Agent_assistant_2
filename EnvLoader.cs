using System;
using System.IO;
using System.Collections.Generic;

namespace AgentAssistant
{
    /// <summary>
    /// .env 파일을 로드하고 환경변수로 설정하는 유틸리티 클래스
    /// </summary>
    public static class EnvLoader
    {
        /// <summary>
        /// .env 파일을 읽어서 환경변수로 설정
        /// </summary>
        /// <param name="filePath">.env 파일 경로 (기본: api_keys.env)</param>
        public static void Load(string filePath = "api_keys.env")
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    System.Diagnostics.Debug.WriteLine($".env 파일을 찾을 수 없습니다: {filePath}");
                    return;
                }

                var lines = File.ReadAllLines(filePath);
                
                foreach (var line in lines)
                {
                    // 빈 줄이나 주석(#) 무시
                    if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#"))
                        continue;

                    // KEY=VALUE 형식 파싱
                    var parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length == 2)
                    {
                        var key = parts[0].Trim();
                        var value = parts[1].Trim();
                        
                        // 따옴표 제거 (옵션)
                        if ((value.StartsWith("\"") && value.EndsWith("\"")) ||
                            (value.StartsWith("'") && value.EndsWith("'")))
                        {
                            value = value.Substring(1, value.Length - 2);
                        }
                        
                        // 환경변수로 설정
                        Environment.SetEnvironmentVariable(key, value);
                        System.Diagnostics.Debug.WriteLine($"환경변수 설정: {key}");
                    }
                }
                
                System.Diagnostics.Debug.WriteLine(".env 파일 로드 완료");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($".env 파일 로드 오류: {ex.Message}");
            }
        }

        /// <summary>
        /// Claude API 키 가져오기
        /// </summary>
        /// <returns>API 키 또는 빈 문자열</returns>
        public static string GetClaudeApiKey()
        {
            return Environment.GetEnvironmentVariable("CLAUDE_API_KEY") ?? "";
        }

        /// <summary>
        /// Brave Search API 키 가져오기
        /// </summary>
        /// <returns>API 키 또는 빈 문자열</returns>
        public static string GetBraveSearchApiKey()
        {
            return Environment.GetEnvironmentVariable("BRAVE_SEARCH_API_KEY") ?? "";
        }

        /// <summary>
        /// 환경변수 값 가져오기
        /// </summary>
        /// <param name="key">환경변수 키</param>
        /// <param name="defaultValue">기본값</param>
        /// <returns>환경변수 값 또는 기본값</returns>
        public static string GetValue(string key, string defaultValue = "")
        {
            return Environment.GetEnvironmentVariable(key) ?? defaultValue;
        }

        /// <summary>
        /// Claude API 키가 설정되어 있는지 확인
        /// </summary>
        /// <returns>설정 여부</returns>
        public static bool HasClaudeApiKey()
        {
            var apiKey = GetClaudeApiKey();
            return !string.IsNullOrWhiteSpace(apiKey);
        }

        /// <summary>
        /// Brave Search API 키가 설정되어 있는지 확인
        /// </summary>
        /// <returns>설정 여부</returns>
        public static bool HasBraveSearchApiKey()
        {
            var apiKey = GetBraveSearchApiKey();
            return !string.IsNullOrWhiteSpace(apiKey);
        }
    }
}




