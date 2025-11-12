# Claude AI 채팅 기능 사용 가이드

## 🎉 구현 완료!

MCP(Model Context Protocol) 스타일의 Claude AI 채팅 기능이 성공적으로 추가되었습니다!

---

## 📋 구현된 기능

### ✅ 기본 채팅
- Claude Sonnet 4 모델 사용
- 실시간 대화
- 대화 히스토리 관리 (창 닫으면 삭제)

### ✅ 파일 시스템 통합 (Tool Use)
- **파일 읽기**: 텍스트 파일 내용 읽기
- **파일 쓰기**: 내용을 파일로 저장
- **파일 검색**: 디렉토리에서 파일 검색 (와일드카드 지원)
- **디렉토리 탐색**: 폴더 내용 조회

### ✅ 보안 기능
- 허용된 디렉토리만 접근 (Documents, Desktop, Downloads, UserProfile)
- 파일 크기 제한 (10MB)
- 경로 검증 (악의적인 경로 차단)

---

## 🚀 설치 방법

### 1. .env 파일 생성

프로젝트 루트 디렉토리에 `.env` 파일을 생성하세요:

```bash
CLAUDE_API_KEY=your_api_key_here
```

**중요**: `.env` 파일은 이미 `.gitignore`에 추가되어 있으므로 Git에 커밋되지 않습니다.

### 2. 애플리케이션 실행

빌드하고 실행하세요:

```bash
dotnet build
dotnet run
```

또는 Visual Studio에서 F5를 눌러 실행하세요.

---

## 💬 사용 방법

### 채팅 시작

1. 에이전트 비서를 **우클릭**
2. **"💬 채팅하기 (AI)"** 클릭
3. 채팅 창이 열립니다!

### 대화 예시

#### 📂 파일 읽기
```
사용자: C:\Users\YourName\Documents\report.txt 읽어줘
AI: [파일 내용을 읽고 표시]
```

#### 💾 파일 쓰기
```
사용자: "안녕하세요, Claude!"를 greeting.txt로 저장해줘
AI: ✅ 파일 저장 완료: C:\Users\YourName\Documents\greeting.txt
```

#### 🔍 파일 검색
```
사용자: C:\Users\YourName\Documents에서 *.txt 파일 찾아줘
AI: 📂 검색 결과 (3개):
  - report.txt (1.5 KB)
  - memo.txt (512 B)
  - notes.txt (2.3 KB)
```

#### 📁 디렉토리 탐색
```
사용자: C:\Users\YourName\Documents 폴더 목록 보여줘
AI: 📂 C:\Users\YourName\Documents

📁 디렉토리:
  📁 Projects/
  📁 Work/

📄 파일:
  📄 report.txt (1.5 KB)
  📄 memo.txt (512 B)
```

#### 📊 파일 요약
```
사용자: C:\Users\YourName\Documents\report.txt 읽고 요약해줘
AI: [파일을 읽고 내용을 요약하여 제공]
```

#### 💡 일반 대화
```
사용자: Python으로 파일을 읽는 방법 알려줘
AI: [Python 파일 읽기 코드 예제 제공]
```

---

## 🛠️ 파일 구조

```
프로젝트루트/
├── .env                        # API 키 (수동 생성 필요)
├── .gitignore                  # .env 포함됨
├── EnvLoader.cs               # 환경변수 로더
├── FileSystemHelper.cs        # 안전한 파일 접근
├── ClaudeTools.cs             # Tool 정의 및 실행
├── ClaudeApiClient.cs         # Claude API 클라이언트
├── ChatWindow.xaml            # 채팅 UI
├── ChatWindow.xaml.cs         # 채팅 로직
├── MainWindow.xaml            # 메뉴 추가
├── MainWindow.xaml.cs         # 이벤트 핸들러
├── App.xaml.cs                # .env 로드
└── CLAUDE_CHAT_GUIDE.md       # 이 파일
```

---

## 🔐 보안 정보

### 허용된 디렉토리
- `C:\Users\YourName\Documents`
- `C:\Users\YourName\Desktop`
- `C:\Users\YourName\Downloads`
- `C:\Users\YourName` (UserProfile)

### 제한 사항
- 파일 크기: 최대 10MB
- System32, Windows 등 시스템 폴더 접근 불가
- 상위 디렉토리 탐색(`../`) 차단

### 추가 경로 허용 (필요시)
`FileSystemHelper.cs`의 `AddAllowedPath()` 메서드 사용:

```csharp
FileSystemHelper.AddAllowedPath(@"C:\Projects");
```

---

## ⚙️ 고급 설정

### Claude 모델 변경
`ClaudeApiClient.cs`의 `DefaultModel` 상수 수정:

```csharp
private const string DefaultModel = "claude-sonnet-4-20250514";
// 또는
private const string DefaultModel = "claude-opus-4-20250514";
```

### 토큰 제한 조정
`ClaudeApiClient.cs`의 `DefaultMaxTokens` 수정:

```csharp
private const int DefaultMaxTokens = 4096; // 기본값
// 또는
private const int DefaultMaxTokens = 8192; // 더 긴 응답
```

### 파일 크기 제한 변경
`FileSystemHelper.cs`의 `MaxFileSize` 수정:

```csharp
private const long MaxFileSize = 10 * 1024 * 1024; // 10MB
// 또는
private const long MaxFileSize = 50 * 1024 * 1024; // 50MB
```

---

## 🐛 문제 해결

### "Claude API 키가 설정되지 않았습니다"

**원인**: `.env` 파일이 없거나 API 키가 잘못됨

**해결**:
1. 프로젝트 루트에 `.env` 파일 생성
2. `CLAUDE_API_KEY=your-api-key-here` 입력
3. 애플리케이션 재시작

### "접근 거부: 허용되지 않은 경로입니다"

**원인**: 보안상의 이유로 일부 디렉토리는 접근 불가

**해결**:
- Documents, Desktop, Downloads 폴더 사용
- 또는 `FileSystemHelper.AddAllowedPath()`로 경로 추가

### "파일이 너무 큽니다"

**원인**: 10MB 이상의 파일

**해결**:
- 더 작은 파일 사용
- 또는 `FileSystemHelper.cs`의 `MaxFileSize` 증가

### "네트워크 오류"

**원인**: 인터넷 연결 또는 Claude API 서버 문제

**해결**:
- 인터넷 연결 확인
- https://status.anthropic.com 에서 API 상태 확인
- API 키 유효성 확인

---

## 📚 추가 정보

### Claude API 문서
- https://docs.anthropic.com/

### Tool Use (Function Calling)
- https://docs.anthropic.com/claude/docs/tool-use

### API 키 발급
- https://console.anthropic.com/

---

## 🎯 다음 단계 (선택사항)

### 향상 가능한 기능
- [ ] 대화 히스토리 파일 저장/불러오기
- [ ] 이미지 분석 (Claude Vision)
- [ ] 웹 검색 통합
- [ ] 코드 실행 도구
- [ ] 데이터베이스 연동
- [ ] Excel/PDF 파일 처리

---

## ✅ 체크리스트

설정 완료 확인:
- [x] EnvLoader.cs 생성
- [x] FileSystemHelper.cs 생성
- [x] ClaudeTools.cs 생성
- [x] ClaudeApiClient.cs 생성
- [x] ChatWindow.xaml/.cs 생성
- [x] MainWindow에 메뉴 추가
- [x] App.xaml.cs에 .env 로드 추가
- [ ] `.env` 파일 생성 (사용자가 수동 생성 필요)
- [ ] API 키 입력 (사용자가 수동 입력 필요)

---

**즐거운 AI 채팅 되세요! 💬✨**




