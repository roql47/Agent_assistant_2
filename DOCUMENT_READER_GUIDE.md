# 📄 문서 읽기 기능 가이드

## 🎉 구현 완료!

모든 주요 문서 형식을 읽을 수 있는 기능이 추가되었습니다!

---

## 📊 지원 파일 형식

| 형식 | 확장자 | 추출 가능 내용 | 품질 |
|------|--------|---------------|------|
| **Excel** | .xlsx, .xls | 시트, 표, 데이터, 수식 | ⭐⭐⭐ 완벽 |
| **Word** | .docx | 텍스트, 표, 서식 | ⭐⭐⭐ 완벽 |
| **PowerPoint** | .pptx | 슬라이드 텍스트, 발표자 노트 | ⭐⭐⭐ 완벽 |
| **PDF** | .pdf | 텍스트 (이미지 제외) | ⭐⭐ 좋음 |
| **한글** | .hwp | 기본 텍스트 | ⭐ 제한적 |

---

## 🚀 사용 방법

### 1. 채팅 창에서 사용

에이전트 비서 우클릭 → **"💬 채팅하기 (AI)"** → 메시지 입력

### 2. 사용 예시

#### 📊 Excel 파일 읽기
```
"C:\Users\Documents\sales.xlsx 읽어줘"
"sales.xlsx 파일 분석해줘"
"매출 데이터.xlsx 요약해줘"
```

**AI가 할 수 있는 것:**
- 모든 시트 데이터 추출
- 표 형식으로 표시
- 데이터 분석 및 요약
- 통계 제공
- 차트 데이터 해석

#### 📝 Word 문서 읽기
```
"C:\Users\Documents\report.docx 읽어줘"
"보고서.docx 요약해줘"
"계약서.docx의 주요 내용 알려줘"
```

**AI가 할 수 있는 것:**
- 전체 텍스트 추출
- 표 내용 읽기
- 문서 요약
- 핵심 내용 추출
- 특정 정보 검색

#### 📊 PowerPoint 읽기
```
"C:\Users\Documents\presentation.pptx 읽어줘"
"발표자료.pptx 내용 정리해줘"
"프레젠테이션.pptx 슬라이드별 요약해줘"
```

**AI가 할 수 있는 것:**
- 모든 슬라이드 텍스트 추출
- 발표자 노트 읽기
- 슬라이드별 요약
- 프레젠테이션 구조 파악
- 핵심 메시지 추출

#### 📄 PDF 읽기
```
"C:\Users\Documents\manual.pdf 읽어줘"
"논문.pdf 요약해줘"
"계약서.pdf의 핵심 조항 알려줘"
```

**AI가 할 수 있는 것:**
- 텍스트 추출 (최대 50페이지)
- 내용 요약
- 특정 정보 검색
- 문서 구조 파악

⚠️ **제한사항:**
- 이미지 속 텍스트는 추출 불가 (OCR 미지원)
- 암호화된 PDF는 불가

#### 📃 한글 파일 읽기
```
"C:\Users\Documents\문서.hwp 읽어줘"
"보고서.hwp 내용 확인해줘"
```

**AI가 할 수 있는 것:**
- 기본 텍스트 추출
- 단순한 문서 요약

⚠️ **제한사항:**
- 한글 파일은 독점 포맷이라 완벽한 지원 어려움
- 복잡한 서식, 표, 이미지 추출 불가
- 텍스트가 제대로 추출되지 않을 수 있음

**권장 대안:**
1. 한글 프로그램에서 파일 열기
2. "다른 이름으로 저장" → .docx 또는 .txt 선택
3. 변환된 파일로 다시 시도

---

## 💬 실제 대화 예시

### 예시 1: Excel 데이터 분석

**사용자:** "C:\Users\Documents\monthly_sales.xlsx 읽고 분석해줘"

**AI:** 
```
📊 엑셀 파일: monthly_sales.xlsx
시트 개수: 2

📄 시트: 2024년 매출
크기: 13행 x 5열

월	제품A	제품B	제품C	합계
---------------------------------
1월	1,200,000	850,000	650,000	2,700,000
2월	1,350,000	920,000	700,000	2,970,000
...

분석 결과:
- 총 매출: 32,540,000원
- 평균 월 매출: 2,711,667원
- 최고 매출 월: 12월 (3,450,000원)
- 제품A가 전체 매출의 42% 차지
```

### 예시 2: Word 문서 요약

**사용자:** "project_proposal.docx 주요 내용 3줄로 요약해줘"

**AI:**
```
1. 새로운 모바일 앱 개발 프로젝트로 예산 5,000만원, 기간 6개월 예상
2. 주요 기능은 실시간 채팅, 파일 공유, 일정 관리
3. 예상 수익은 연간 2억원, ROI 300% 기대
```

### 예시 3: PowerPoint 내용 정리

**사용자:** "quarterly_review.pptx 슬라이드별로 정리해줘"

**AI:**
```
📊 PowerPoint: quarterly_review.pptx
슬라이드 개수: 8

--- 슬라이드 1 ---
2024 Q1 실적 보고
분기별 성과 리뷰

--- 슬라이드 2 ---
주요 성과
• 매출 전년 대비 15% 증가
• 신규 고객 200명 확보
...
```

---

## 🔧 기술 정보

### 사용된 NuGet 패키지

```xml
<PackageReference Include="EPPlus" Version="7.5.0" />
<PackageReference Include="DocumentFormat.OpenXml" Version="3.2.0" />
<PackageReference Include="itext7" Version="8.0.5" />
```

### 구현된 클래스

1. **DocumentReader.cs** - 문서 읽기 핵심 로직
2. **ClaudeTools.cs** - Tool Use 통합
3. **FileSystemHelper.cs** - 안전한 파일 접근

### Claude Tools

- `read_document` - 자동 형식 감지
- `read_excel` - Excel 전용
- `read_word` - Word 전용
- `read_powerpoint` - PowerPoint 전용
- `read_pdf` - PDF 전용
- `read_hwp` - 한글 전용

---

## 📁 제한 사항

### 파일 크기
- **최대 10MB** (FileSystemHelper 설정)
- 더 큰 파일이 필요하면 `FileSystemHelper.cs` 수정

### 접근 가능 경로
- Documents
- Desktop
- Downloads
- UserProfile (Home)

### Excel 제한
- 최대 100행 표시 (더 많으면 생략)
- 최대 20열 표시

### PDF 제한
- 최대 50페이지 표시
- 이미지 속 텍스트는 추출 불가
- 암호화된 PDF 불가

---

## 🎯 고급 사용법

### 1. 다중 파일 분석

**사용자:** "Documents 폴더에서 .xlsx 파일 찾고, 각각 요약해줘"

**AI가 자동으로:**
1. 파일 검색 (search_files)
2. 각 파일 읽기 (read_excel)
3. 통합 요약 제공

### 2. 문서 비교

**사용자:** "report_v1.docx와 report_v2.docx 차이점 알려줘"

**AI가 자동으로:**
1. 두 파일 읽기
2. 내용 비교
3. 변경사항 설명

### 3. 데이터 추출 및 저장

**사용자:** "sales.xlsx에서 12월 데이터만 추출해서 december.txt로 저장해줘"

**AI가 자동으로:**
1. Excel 읽기
2. 12월 데이터 필터링
3. 새 파일로 저장

---

## 🐛 문제 해결

### "파일을 찾을 수 없습니다"

**원인:** 경로가 잘못되었거나 파일이 없음

**해결:**
1. 전체 경로 사용 (예: `C:\Users\YourName\Documents\file.xlsx`)
2. 역슬래시 `\` 사용 (Windows)
3. 파일 존재 여부 확인

### "접근 거부: 허용되지 않은 경로"

**원인:** Documents, Desktop, Downloads 외 폴더 접근

**해결:**
1. 허용된 폴더로 파일 이동
2. 또는 `FileSystemHelper.AddAllowedPath()` 사용

### "Excel 읽기 오류"

**가능한 원인:**
- 손상된 파일
- 매크로 포함 파일 (.xlsm)
- 암호 보호

**해결:**
1. 파일을 Excel에서 열어 확인
2. .xlsx로 다시 저장
3. 암호 제거

### "PDF 텍스트 추출 안 됨"

**원인:** 이미지 기반 PDF (스캔본)

**해결:**
- OCR 도구로 텍스트 인식 후 재시도
- 또는 원본 문서를 Word/Text로 변환

### "한글 파일 텍스트 깨짐"

**원인:** 한글 파일의 복잡한 포맷

**해결:**
1. 한글 프로그램에서 열기
2. "다른 이름으로 저장" → .docx 선택
3. 변환된 파일로 재시도

---

## ✅ 테스트 완료

- [x] Excel (.xlsx, .xls) 읽기
- [x] Word (.docx) 읽기
- [x] PowerPoint (.pptx) 읽기
- [x] PDF (.pdf) 읽기
- [x] 한글 (.hwp) 읽기 (제한적)
- [x] 파일 크기 제한
- [x] 경로 보안 검증
- [x] Claude Tool Use 통합
- [x] 에러 처리

---

## 🎓 EPPlus 라이센스

EPPlus는 **비상업적 용도**로 무료입니다.

상업적 사용 시 라이센스 구매 필요:
- https://epplussoftware.com/

현재 설정:
```csharp
ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
```

---

## 📚 추가 리소스

- EPPlus 문서: https://github.com/EPPlusSoftware/EPPlus
- OpenXML SDK: https://github.com/OfficeDev/Open-XML-SDK
- iText7 문서: https://itextpdf.com/

---

**문서 분석 기능을 즐기세요! 📄✨**




