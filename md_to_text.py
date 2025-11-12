"""
마크다운을 평문(Plain Text)으로 변환하는 함수
"""

import re


def md_to_text(markdown):
    """
    마크다운을 평문으로 변환하는 함수
    
    Args:
        markdown (str): 변환할 마크다운 텍스트
        
    Returns:
        str: 변환된 평문 텍스트
    """
    
    MD_PATTERNS = {
        'CODE_BLOCK': re.compile(r'```(.*?)\n([\s\S]*?)```', re.MULTILINE),
        'INLINE_CODE': re.compile(r'`([^`]+)`'),
        'BOLD_ITALIC': re.compile(r'(\*\*\*|___)(.*?)\1'),
        'BOLD': re.compile(r'(\*\*|__)(.*?)\1'),
        'ITALIC': re.compile(r'(\*|_)(.*?)\1'),
        'STRIKETHROUGH': re.compile(r'~~(.*?)~~'),
        'IMAGE': re.compile(r'(!?)\[([^\]]+)\]\(([^)]+)\)'),
        'HORIZONTAL_LINE': re.compile(r'^([-*]){3,}$', re.MULTILINE),
        'HEADING': re.compile(r'^(#+)\s+(.*)', re.MULTILINE),
        'LIST': re.compile(r'^([ \t]*)([-*])\s+(.*)', re.MULTILINE),
        'BLOCKQUOTE': re.compile(r'^((?:>\s*)+)(.*)', re.MULTILINE)
    }
    
    code_blocks = []
    inline_codes = []
    protected_urls = []
    URL_REGEX = re.compile(r'(?:https?://)[^\s\[\]()]*')
    
    # 다른 마크다운 변환에 영향을 안 받도록 특수문자 사용
    index_char = "ＡＢＣＤＥＦＧＨＩＪＫＬＭＮＯＰＱＲＳＴＵＶＷＸＹＺａｂｃｄｅｆｇｈｉｊｋｌｍｎｏｐｑｒｓｔｕｖｗｘｙｚ０１２３４５６７８９"
    TOKEN_START = "乜𪚥"
    TOKEN_END = "𪚥乜"
    TOKEN_URL = "有斡恚累"
    TOKEN_CODE = "高頭不歷"
    TOKEN_INLINE = "引羅引"
    
    def convert_to_bold_special(text):
        """볼드체 특수문자 변환 함수 (숫자, 알파벳)"""
        result = ""
        for char in text:
            if '0' <= char <= '9':
                result += chr(0x1D7CE + (ord(char) - ord('0')))
            elif 'A' <= char <= 'Z':
                result += chr(0x1D5D4 + (ord(char) - ord('A')))
            elif 'a' <= char <= 'z':
                result += chr(0x1D5EE + (ord(char) - ord('a')))
            else:
                result += char
        return result
    
    def convert_to_italic_special(text):
        """이탤릭체 특수문자 변환 함수 (알파벳)"""
        result = ""
        for char in text:
            if 'A' <= char <= 'Z':
                result += chr(0x1D608 + (ord(char) - ord('A')))
            elif 'a' <= char <= 'z':
                result += chr(0x1D622 + (ord(char) - ord('a')))
            else:
                result += char
        return result
    
    def convert_to_bold_italic_special(text):
        """볼드+이탤릭체 특수문자 변환 함수 (알파벳, 숫자)"""
        result = ""
        for char in text:
            if '0' <= char <= '9':
                result += chr(0x1D7CE + (ord(char) - ord('0')))
            elif 'A' <= char <= 'Z':
                result += chr(0x1D63C + (ord(char) - ord('A')))
            elif 'a' <= char <= 'z':
                result += chr(0x1D656 + (ord(char) - ord('a')))
            else:
                result += char
        return result
    
    def is_all_convertible(text, include_numbers):
        """텍스트가 모두 변환 가능한 문자인지 확인"""
        allowed_special_chars = [
            "+", "-", "*", "/", "=", "<", ">", "%", "^", "±", "×", "÷", "°",
            "!", "?", ".", ",", ":", ";", "'", '"', "`",
            "(", ")", "[", "]", "{", "}",
            "@", "#", "$", "&", "|", "\\", "_", "~", "§", "©", "®", "™", "€", "£", "¥", "¢",
            "！", "？", "．", "，", "：", "；", "＇", "＂",
            "（", "）", "［", "］", "｛", "｝", "〈", "〉", "《", "》", "「", "」", "『", "』",
            "＠", "＃", "＄", "％", "＆", "＊", "＋", "－", "＝", "＼", "｜", "～", "＿",
            "※", "★", "☆", "♪", "♡", "♢", "♦", "♧", "♠"
        ]
        
        escaped_chars = ''.join(re.escape(char) for char in allowed_special_chars)
        number_pattern = '0-9' if include_numbers else ''
        allowed_pattern = re.compile(f'^[{number_pattern}a-zA-Z\\s{escaped_chars}]*$')
        return bool(allowed_pattern.match(text))
    
    def process_bold(match):
        """볼드체 처리 함수"""
        delimiter, content = match.groups()
        converted = convert_to_bold_special(content)
        return converted if is_all_convertible(content, True) else "❪" + converted + "❫"
    
    def process_italic(match):
        """이탤릭체 처리 함수"""
        delimiter, content = match.groups()
        converted = convert_to_italic_special(content)
        return converted if is_all_convertible(content, False) else "❬" + converted + "❭"
    
    def process_bold_italic(match):
        """볼드+이탤릭체 처리 함수"""
        delimiter, content = match.groups()
        converted = convert_to_bold_italic_special(content)
        return converted if is_all_convertible(content, True) else "❮" + converted + "❯"
    
    def process_code_block(match):
        """코드 블록 처리 함수"""
        lang, code = match.groups()
        token = TOKEN_START + TOKEN_CODE + index_char[len(code_blocks)] + TOKEN_END
        code_blocks.append({
            'lang': lang.strip() or "Code",
            'code': code.strip()
        })
        return token
    
    def process_inline_code(match):
        """1줄 내의 인라인 코드를 토큰으로 대체"""
        code = match.group(1)
        if '\n' in code:
            return match.group(0)
        
        token = TOKEN_START + TOKEN_INLINE + index_char[len(inline_codes)] + TOKEN_END
        inline_codes.append(code)
        return token
    
    def process_strikethrough(match):
        """취소선 처리"""
        text = match.group(1)
        result = ""
        for char in text:
            result += char + "\u0336"
        return result
    
    def process_table(match):
        """마크다운 테이블을 목록 형식으로 변환"""
        header_row = match.group(1)
        separator_row = match.group(2)
        data_rows = match.group(3)
        
        def parse_row(row):
            """셀 배열로 파싱"""
            cells = [cell.strip() for cell in row.split("|")]
            if cells[0] == "":
                cells.pop(0)
            if cells and cells[-1] == "":
                cells.pop()
            return cells
        
        headers = parse_row(header_row)
        data_row_lines = [line for line in data_rows.split("\n") if line.strip()]
        rows = [parse_row(line) for line in data_row_lines]
        
        # 첫 번째 열 빈 셀은 위의 값으로 채움
        for n in range(len(rows)):
            if not rows[n][0] or rows[n][0] == "":
                if n > 0:
                    rows[n][0] = rows[n - 1][0]
        
        table_result = ""
        divider = "-------------------------\n"
        
        # 각 열별로 데이터를 번호와 함께 변환
        for col_index in range(len(headers)):
            table_result += "【" + headers[col_index] + "】\n"
            if headers[col_index] == "장르":
                for row_index in range(len(rows)):
                    cell_value = rows[row_index][col_index] if col_index < len(rows[row_index]) else ""
                    if row_index == 0 or cell_value != rows[row_index - 1][col_index]:
                        table_result += "    《" + str(row_index + 1) + "》 " + cell_value + "\n"
            else:
                item_counter = 0
                for row_index in range(len(rows)):
                    cell_value = rows[row_index][col_index] if col_index < len(rows[row_index]) else ""
                    item_counter += 1
                    table_result += "    《" + str(item_counter) + "》 " + cell_value + "\n"
            table_result += divider
        
        return table_result
    
    def process_heading(match):
        """제목 처리"""
        hashes, content = match.groups()
        level = len(hashes)
        indent = " " * max(0, 8 - level * 2)
        pure_content = content
        
        if ((pure_content and pure_content[0] == "❪" and pure_content[-1] == "❫") or
            (pure_content and pure_content[0] == "❮" and pure_content[-1] == "❯") or
            (pure_content and pure_content[0] == '❬' and pure_content[-1] == '❭')):
            pure_content = pure_content[1:-1]
            return "\n" + indent + "❰" + pure_content + "❱\n"
        return "\n" + indent + "【" + content + "】\n"
    
    def process_list(match):
        """리스트 처리"""
        spaces, marker, content = match.groups()
        level = len(spaces) // 2
        markers = ["⦁", "￮", "▸", "▹"]
        bullet = markers[min(level, len(markers) - 1)]
        return " " * (level * 2) + bullet + " " + content
    
    def process_blockquote(match):
        """인용문 처리"""
        quotes, content = match.groups()
        level = len(re.findall(r'>', quotes))
        return " " * (level * 2) + "‖ " * level + content
    
    def process_url_protection(match):
        """URL 보호"""
        url = match.group(0)
        token = TOKEN_START + TOKEN_URL + index_char[len(protected_urls)] + TOKEN_END
        protected_urls.append(url)
        return token
    
    def process_image(match):
        """이미지 처리"""
        img_flag, text, url = match.groups()
        if text.strip().lower() == url.strip().lower():
            return url + " "
        return text + "( " + url + " )"
    
    # =========================== 변환 시작 ===========================
    
    result = markdown
    
    # URL 보호
    result = URL_REGEX.sub(process_url_protection, result)
    
    # 마크다운 변환 로직
    # 코드 블록, 인라인 코드 토큰화
    result = MD_PATTERNS['CODE_BLOCK'].sub(process_code_block, result)
    result = re.compile(r'`([^\n`]+)`').sub(process_inline_code, result)
    
    # 줄 단위 요소 처리
    result = MD_PATTERNS['HORIZONTAL_LINE'].sub("━" * 20, result)
    result = MD_PATTERNS['HEADING'].sub(process_heading, result)
    result = MD_PATTERNS['LIST'].sub(process_list, result)
    result = MD_PATTERNS['BLOCKQUOTE'].sub(process_blockquote, result)
    
    # 인라인 요소 처리
    result = MD_PATTERNS['BOLD_ITALIC'].sub(process_bold_italic, result)
    result = MD_PATTERNS['BOLD'].sub(process_bold, result)
    result = MD_PATTERNS['ITALIC'].sub(process_italic, result)
    result = MD_PATTERNS['STRIKETHROUGH'].sub(process_strikethrough, result)
    
    # 마크다운 표 변환
    TABLE_REGEX = re.compile(r'(^\|.*\|[ \t]*\n)(^\|[ \t]*[-:| \t]+[ \t]*\n)((?:^\|.*\|[ \t]*\n?)+)', re.MULTILINE)
    result = TABLE_REGEX.sub(process_table, result)
    
    # 토큰 복원: 인라인 코드
    for n, code in enumerate(inline_codes):
        result = result.replace(TOKEN_START + TOKEN_INLINE + index_char[n] + TOKEN_END, "⦗ " + code + " ⦘")
    
    # 토큰 복원: 코드 블록
    for n, obj in enumerate(code_blocks):
        border = "━" * 5
        lang_text = obj['lang'].strip() or "Code"
        formatted_block = f"\n┏{border} {lang_text} {border}┓\n{obj['code'].strip()}\n┗{'━' * (10 + len(lang_text) // 2)}┛\n"
        result = result.replace(TOKEN_START + TOKEN_CODE + index_char[n] + TOKEN_END, formatted_block)
    
    # URL 복원
    for i, url in enumerate(protected_urls):
        result = result.replace(TOKEN_START + TOKEN_URL + index_char[i] + TOKEN_END, url)
    
    # 이미지 처리
    result = MD_PATTERNS['IMAGE'].sub(process_image, result)
    
    return result


if __name__ == "__main__":
    # 테스트 코드
    example_markdown = """
# 제목 1
## 제목 2

이것은 **볼드체** 텍스트입니다.
이것은 *이탤릭체* 텍스트입니다.
이것은 ***볼드+이탤릭*** 텍스트입니다.
이것은 ~~취소선~~ 텍스트입니다.

## 리스트

- 항목 1
- 항목 2
  - 중첩 항목 2-1
  - 중첩 항목 2-2
- 항목 3

## 코드

인라인 코드: `console.log("Hello")`

코드 블록:
```python
def hello():
    print("Hello, World!")
```

## 링크와 이미지

[링크 텍스트](https://example.com)
![이미지 설명](https://example.com/image.png)

## 인용문

> 이것은 인용문입니다.
> > 중첩된 인용문입니다.

## 구분선

---

## 표

| 항목 | 설명 | 가격 |
|------|------|------|
| 사과 | 빨간 과일 | 1000원 |
| 바나나 | 노란 과일 | 1500원 |
"""
    
    print("=== 원본 마크다운 ===")
    print(example_markdown)
    print("\n\n=== 변환된 평문 ===")
    plain_text = md_to_text(example_markdown)
    print(plain_text)


