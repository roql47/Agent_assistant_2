using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace AgentAssistant
{
    /// <summary>
    /// 마크다운을 평문으로 변환하는 유틸리티 클래스
    /// </summary>
    public static class MarkdownToPlainText
    {
        private class CodeBlock
        {
            public string Lang { get; set; }
            public string Code { get; set; }
        }

        private static readonly string IndexChar = "ＡＢＣＤＥＦＧＨＩＪＫＬＭＮＯＰＱＲＳＴＵＶＷＸＹＺａｂｃｄｅｆｇｈｉｊｋｌｍｎｏｐｑｒｓｔｕｖｗｘｙｚ０１２３４５６７８９";
        private const string TOKEN_START = "乜𪚥";
        private const string TOKEN_END = "𪚥乜";
        private const string TOKEN_URL = "有斡恚累";
        private const string TOKEN_CODE = "高頭不歷";
        private const string TOKEN_INLINE = "引羅引";

        /// <summary>
        /// 마크다운 텍스트를 평문으로 변환
        /// </summary>
        public static string Convert(string markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown))
                return markdown;

            var codeBlocks = new List<CodeBlock>();
            var inlineCodes = new List<string>();
            var protectedUrls = new List<string>();

            var result = markdown;

            // URL 보호
            var urlRegex = new Regex(@"(?:https?://)[^\s\[\]()]*");
            result = urlRegex.Replace(result, match =>
            {
                var token = TOKEN_START + TOKEN_URL + IndexChar[protectedUrls.Count] + TOKEN_END;
                protectedUrls.Add(match.Value);
                return token;
            });

            // 코드 블록 토큰화
            var codeBlockRegex = new Regex(@"```(.*?)\n([\s\S]*?)```", RegexOptions.Multiline);
            result = codeBlockRegex.Replace(result, match =>
            {
                var token = TOKEN_START + TOKEN_CODE + IndexChar[codeBlocks.Count] + TOKEN_END;
                codeBlocks.Add(new CodeBlock
                {
                    Lang = match.Groups[1].Value.Trim(),
                    Code = match.Groups[2].Value.Trim()
                });
                return token;
            });

            // 인라인 코드 토큰화
            var inlineCodeRegex = new Regex(@"`([^\n`]+)`");
            result = inlineCodeRegex.Replace(result, match =>
            {
                var code = match.Groups[1].Value;
                if (code.Contains("\n"))
                    return match.Value;

                var token = TOKEN_START + TOKEN_INLINE + IndexChar[inlineCodes.Count] + TOKEN_END;
                inlineCodes.Add(code);
                return token;
            });

            // 가로선
            result = Regex.Replace(result, @"^([-*]){3,}$", new string('━', 20), RegexOptions.Multiline);

            // 제목
            result = Regex.Replace(result, @"^(#+)\s+(.*)", match =>
            {
                var level = match.Groups[1].Value.Length;
                var content = match.Groups[2].Value;
                var indent = new string(' ', Math.Max(0, 8 - level * 2));
                var pureContent = content;

                if ((pureContent.StartsWith("❪") && pureContent.EndsWith("❫")) ||
                    (pureContent.StartsWith("❮") && pureContent.EndsWith("❯")) ||
                    (pureContent.StartsWith("❬") && pureContent.EndsWith("❭")))
                {
                    pureContent = pureContent.Substring(1, pureContent.Length - 2);
                    return $"\n{indent}❰{pureContent}❱\n";
                }
                return $"\n{indent}【{content}】\n";
            }, RegexOptions.Multiline);

            // 리스트
            result = Regex.Replace(result, @"^([ \t]*)([-*])\s+(.*)", match =>
            {
                var spaces = match.Groups[1].Value;
                var content = match.Groups[3].Value;
                var level = spaces.Length / 2;
                var markers = new[] { "⦁", "￮", "▸", "▹" };
                var bullet = markers[Math.Min(level, markers.Length - 1)];
                return new string(' ', level * 2) + bullet + " " + content;
            }, RegexOptions.Multiline);

            // 인용문
            result = Regex.Replace(result, @"^((?:>\s*)+)(.*)", match =>
            {
                var quotes = match.Groups[1].Value;
                var content = match.Groups[2].Value;
                var level = Regex.Matches(quotes, ">").Count;
                return new string(' ', level * 2) + string.Concat(Enumerable.Repeat("‖ ", level)) + content;
            }, RegexOptions.Multiline);

            // 볼드+이탤릭
            result = Regex.Replace(result, @"(\*\*\*|___)(.*?)\1", match =>
            {
                var content = match.Groups[2].Value;
                var converted = ConvertToBoldItalicSpecial(content);
                return IsAllConvertible(content, true) ? converted : "❮" + converted + "❯";
            });

            // 볼드
            result = Regex.Replace(result, @"(\*\*|__)(.*?)\1", match =>
            {
                var content = match.Groups[2].Value;
                var converted = ConvertToBoldSpecial(content);
                return IsAllConvertible(content, true) ? converted : "❪" + converted + "❫";
            });

            // 이탤릭
            result = Regex.Replace(result, @"(\*|_)(.*?)\1", match =>
            {
                var content = match.Groups[2].Value;
                var converted = ConvertToItalicSpecial(content);
                return IsAllConvertible(content, false) ? converted : "❬" + converted + "❭";
            });

            // 취소선
            result = Regex.Replace(result, @"~~(.*?)~~", match =>
            {
                var text = match.Groups[1].Value;
                var sb = new StringBuilder();
                foreach (var ch in text)
                {
                    sb.Append(ch);
                    sb.Append('\u0336');
                }
                return sb.ToString();
            });

            // 마크다운 표 변환
            var tableRegex = new Regex(@"(^\|.*\|[ \t]*\n)(^\|[ \t]*[-:| \t]+[ \t]*\n)((?:^\|.*\|[ \t]*\n?)+)", RegexOptions.Multiline);
            result = tableRegex.Replace(result, ProcessTable);

            // 토큰 복원: 인라인 코드
            for (int i = 0; i < inlineCodes.Count; i++)
            {
                var token = TOKEN_START + TOKEN_INLINE + IndexChar[i] + TOKEN_END;
                result = result.Replace(token, "⦗ " + inlineCodes[i] + " ⦘");
            }

            // 토큰 복원: 코드 블록
            for (int i = 0; i < codeBlocks.Count; i++)
            {
                var block = codeBlocks[i];
                var border = new string('━', 5);
                var langText = string.IsNullOrWhiteSpace(block.Lang) ? "Code" : block.Lang;
                var formattedBlock = $"\n┏{border} {langText} {border}┓\n{block.Code}\n┗{new string('━', 10 + langText.Length / 2)}┛\n";
                var token = TOKEN_START + TOKEN_CODE + IndexChar[i] + TOKEN_END;
                result = result.Replace(token, formattedBlock);
            }

            // URL 복원
            for (int i = 0; i < protectedUrls.Count; i++)
            {
                var token = TOKEN_START + TOKEN_URL + IndexChar[i] + TOKEN_END;
                result = result.Replace(token, protectedUrls[i]);
            }

            // 이미지 처리
            result = Regex.Replace(result, @"(!?)\[([^\]]+)\]\(([^)]+)\)", match =>
            {
                var text = match.Groups[2].Value;
                var url = match.Groups[3].Value;
                if (text.Trim().Equals(url.Trim(), StringComparison.OrdinalIgnoreCase))
                    return url + " ";
                return text + "( " + url + " )";
            });

            return result;
        }

        private static string ConvertToBoldSpecial(string text)
        {
            var sb = new StringBuilder();
            foreach (var ch in text)
            {
                if (ch >= '0' && ch <= '9')
                    sb.Append(char.ConvertFromUtf32(0x1D7CE + (ch - '0')));
                else if (ch >= 'A' && ch <= 'Z')
                    sb.Append(char.ConvertFromUtf32(0x1D5D4 + (ch - 'A')));
                else if (ch >= 'a' && ch <= 'z')
                    sb.Append(char.ConvertFromUtf32(0x1D5EE + (ch - 'a')));
                else
                    sb.Append(ch);
            }
            return sb.ToString();
        }

        private static string ConvertToItalicSpecial(string text)
        {
            var sb = new StringBuilder();
            foreach (var ch in text)
            {
                if (ch >= 'A' && ch <= 'Z')
                    sb.Append(char.ConvertFromUtf32(0x1D608 + (ch - 'A')));
                else if (ch >= 'a' && ch <= 'z')
                    sb.Append(char.ConvertFromUtf32(0x1D622 + (ch - 'a')));
                else
                    sb.Append(ch);
            }
            return sb.ToString();
        }

        private static string ConvertToBoldItalicSpecial(string text)
        {
            var sb = new StringBuilder();
            foreach (var ch in text)
            {
                if (ch >= '0' && ch <= '9')
                    sb.Append(char.ConvertFromUtf32(0x1D7CE + (ch - '0')));
                else if (ch >= 'A' && ch <= 'Z')
                    sb.Append(char.ConvertFromUtf32(0x1D63C + (ch - 'A')));
                else if (ch >= 'a' && ch <= 'z')
                    sb.Append(char.ConvertFromUtf32(0x1D656 + (ch - 'a')));
                else
                    sb.Append(ch);
            }
            return sb.ToString();
        }

        private static bool IsAllConvertible(string text, bool includeNumbers)
        {
            // 모든 문자를 확인하여 변환 가능한지 체크
            foreach (var ch in text)
            {
                bool isValid = false;
                
                // 숫자
                if (includeNumbers && ch >= '0' && ch <= '9')
                    isValid = true;
                
                // 알파벳
                else if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z'))
                    isValid = true;
                
                // 공백
                else if (char.IsWhiteSpace(ch))
                    isValid = true;
                
                // 허용된 특수문자
                else if (@"+-*/=<>%^±×÷°!?.,;:'""` ()[]{}@#$&|\_~§©®™€£¥¢！？．，：；＇＂（）［］｛｝〈〉《》「」『』＠＃＄％＆＊＋－＝＼｜～＿※★☆♪♡♢♦♧♠".Contains(ch))
                    isValid = true;
                
                if (!isValid)
                    return false;
            }
            
            return true;
        }

        private static string ProcessTable(Match match)
        {
            var headerRow = match.Groups[1].Value;
            var dataRows = match.Groups[3].Value;

            var headers = ParseRow(headerRow);
            var dataRowLines = dataRows.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line)).ToList();
            var rows = dataRowLines.Select(ParseRow).ToList();

            // 첫 번째 열 빈 셀은 위의 값으로 채움
            for (int n = 0; n < rows.Count; n++)
            {
                if (string.IsNullOrWhiteSpace(rows[n][0]) && n > 0)
                {
                    rows[n][0] = rows[n - 1][0];
                }
            }

            var sb = new StringBuilder();
            var divider = "-------------------------\n";

            // 각 열별로 데이터를 번호와 함께 변환
            for (int colIndex = 0; colIndex < headers.Count; colIndex++)
            {
                sb.Append($"【{headers[colIndex]}】\n");
                
                if (headers[colIndex] == "장르")
                {
                    for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
                    {
                        var cellValue = colIndex < rows[rowIndex].Count ? rows[rowIndex][colIndex] : "";
                        if (rowIndex == 0 || cellValue != rows[rowIndex - 1][colIndex])
                        {
                            sb.Append($"    《{rowIndex + 1}》 {cellValue}\n");
                        }
                    }
                }
                else
                {
                    int itemCounter = 0;
                    for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
                    {
                        var cellValue = colIndex < rows[rowIndex].Count ? rows[rowIndex][colIndex] : "";
                        itemCounter++;
                        sb.Append($"    《{itemCounter}》 {cellValue}\n");
                    }
                }
                sb.Append(divider);
            }

            return sb.ToString();
        }

        private static List<string> ParseRow(string row)
        {
            var cells = row.Split('|').Select(cell => cell.Trim()).ToList();
            if (cells.Count > 0 && string.IsNullOrWhiteSpace(cells[0]))
                cells.RemoveAt(0);
            if (cells.Count > 0 && string.IsNullOrWhiteSpace(cells[cells.Count - 1]))
                cells.RemoveAt(cells.Count - 1);
            return cells;
        }
    }
}

