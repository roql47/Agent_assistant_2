using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AgentAssistant
{
    /// <summary>
    /// 사용자가 접근 가능한 부서 권한 코드 관리
    /// </summary>
    public class UserAccessCodes
    {
        public List<string> AccessCodes { get; set; } = new List<string>();

        private const string FilePath = "user_access_codes.json";

        /// <summary>
        /// 파일에서 권한 코드 목록 로드
        /// </summary>
        public static UserAccessCodes Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var json = File.ReadAllText(FilePath);
                    var codes = JsonSerializer.Deserialize<UserAccessCodes>(json);
                    return codes ?? new UserAccessCodes();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"권한 코드 로드 오류: {ex.Message}");
            }
            
            return new UserAccessCodes();
        }

        /// <summary>
        /// 권한 코드 목록 저장
        /// </summary>
        public void Save()
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };
                var json = JsonSerializer.Serialize(this, options);
                File.WriteAllText(FilePath, json);
                System.Diagnostics.Debug.WriteLine($"권한 코드 저장 완료: {AccessCodes.Count}개");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"권한 코드 저장 오류: {ex.Message}");
            }
        }

        /// <summary>
        /// 권한 코드 추가
        /// </summary>
        public bool AddAccessCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return false;

            code = code.Trim();
            
            if (!AccessCodes.Contains(code))
            {
                AccessCodes.Add(code);
                Save();
                return true;
            }
            
            return false; // 이미 존재
        }

        /// <summary>
        /// 권한 코드 제거
        /// </summary>
        public bool RemoveAccessCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return false;

            code = code.Trim();
            
            if (AccessCodes.Remove(code))
            {
                Save();
                return true;
            }
            
            return false;
        }

        /// <summary>
        /// 특정 권한 코드를 가지고 있는지 확인
        /// </summary>
        public bool HasAccessCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return false;

            return AccessCodes.Contains(code.Trim());
        }

        /// <summary>
        /// 권한 코드가 비어있거나 사용자가 해당 코드를 가지고 있는지 확인
        /// </summary>
        public bool CanAccess(string requiredCode)
        {
            // 권한 코드가 설정되지 않았으면 누구나 접근 가능
            if (string.IsNullOrWhiteSpace(requiredCode))
                return true;

            // 권한 코드가 있으면 사용자가 해당 코드를 가지고 있어야 함
            return HasAccessCode(requiredCode);
        }

        /// <summary>
        /// 모든 권한 코드 초기화
        /// </summary>
        public void Clear()
        {
            AccessCodes.Clear();
            Save();
        }
    }
}





