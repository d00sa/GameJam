# Unity Starter Template

Unity 기반 2D·3D 게임 개발을 위한 공용 프로젝트 템플릿입니다. Unity 초기 설정, Git 버전 관리, 자동 테스트 및 Windows 빌드 환경을 재사용하여 게임 개발에 집중할 수 있도록 구성했습니다.

**Unity 6000.7.0f1 · URP · GitHub Actions · GameCI · Windows x64**

> 새 프로젝트를 시작한다면 아래 **Quick Start**를 순서대로 진행하세요. 기존 CI/CD Workflow를 다시 작성할 필요가 없습니다.

## 1. Quick Start — 신규 프로젝트 생성

### 1.1. 템플릿으로 GitHub 저장소 생성

[Unity Starter Template](https://github.com/d00sa/unity-starter-template)에 접속한 뒤 `Use this template` → `Create a new repository`를 선택합니다.

| 항목 | 권장 설정 |
| --- | --- |
| Repository name | 새 게임 프로젝트 이름 |
| Visibility | Private |
| Include all branches | 비활성화 |

기존 템플릿을 수정하거나 Clone한 뒤 원격 주소만 변경하는 대신, 템플릿으로 독립된 저장소를 생성합니다.

### 1.2. 로컬 프로젝트 Clone 및 Git LFS 초기화

Git, Git LFS 및 Unity Hub를 설치합니다. Unity Hub에서 Unity 6000.7.0f1을 설치하고, 로컬 Windows 빌드를 사용할 경우 필요한 Windows Build Support 모듈도 설치합니다.

Windows PowerShell에서 프로젝트를 저장할 위치로 이동한 뒤 실행합니다. 아래의 `OWNER`와 `REPOSITORY`는 새 저장소의 실제 이름으로 바꿉니다.

```powershell
git clone https://github.com/OWNER/REPOSITORY.git
cd REPOSITORY
git lfs install
git lfs pull
git status
```

### 1.3. Unity Hub에서 프로젝트 열기

1. Unity Hub에서 `Add` → `Add project from disk`를 선택합니다.
2. Clone한 프로젝트 루트 폴더를 선택합니다.
3. Unity 6000.7.0f1로 프로젝트를 엽니다.
4. 패키지 설치와 에셋 임포트가 완료되면 Console에서 컴파일 오류가 없는지 확인합니다.
5. `Window → General → Test Runner`에서 EditMode 및 PlayMode 테스트를 실행합니다. 초기 템플릿은 각각 3개, 총 6개 테스트가 통과해야 합니다.

### 1.4. GitHub Secrets 등록

**새로 생성한 저장소**에서 `Settings → Secrets and variables → Actions → New repository secret`으로 이동하여 다음 3개의 Repository Secrets를 등록합니다.

| Secret 이름 | 입력할 값 |
| --- | --- |
| `UNITY_LICENSE` | 유효한 Unity `.ulf` 라이선스 파일의 전체 내용 |
| `UNITY_EMAIL` | Unity 계정 이메일 |
| `UNITY_PASSWORD` | Unity 계정 비밀번호 |

기존에 검증한 Unity Personal 라이선스 정보를 유효한 상태로 재사용할 수 있습니다. Secrets 값은 템플릿에서 자동 복사되지 않습니다. 라이선스 파일과 계정 정보를 Git에 커밋하거나 로그에 출력하지 마세요.

> 저장소 생성 직후 Secrets 없이 Windows Build가 자동 실행되어 `Missing Unity License File` 오류가 발생할 수 있습니다. 이 경우 Secrets 등록 후 해당 빌드를 재실행하거나 1.7단계에서 새로 수동 실행합니다.

### 1.5. Unity CI 최초 실행 및 공용 캐시 생성

새 저장소에서 `Actions → Unity CI → Run workflow`를 선택하고 브랜치를 `main`으로 지정한 뒤 실행합니다. Actions가 비활성화되어 있다면 저장소의 Actions 설정을 먼저 확인합니다.

다음 결과를 확인합니다.

- `Unity Tests` 작업 성공 및 EditMode / PlayMode 테스트 6/6 통과
- `unity-test-results` Artifact 업로드
- main 브랜치의 `Library` 캐시 저장 (`Cache saved with key` 로그)

최초 실행에서는 기존 캐시가 없으므로 시간이 더 오래 걸릴 수 있습니다. main에서 생성한 캐시는 조건이 일치하는 이후 PR에서 복원할 수 있습니다.

### 1.6. Classic Branch Protection 설정

`Settings → Branches → Add classic branch protection rule`로 이동합니다. 개인 소유 Private 저장소에서 브랜치 보호를 강제하려면 GitHub Pro 등 지원되는 요금제가 필요합니다.

| 설정 | 권장값 |
| --- | --- |
| Branch name pattern | `main` |
| Require a pull request before merging | 활성화 |
| Require approvals | 개인 개발: 비활성화 / 팀 개발: 1명 이상 권장 |
| Require status checks to pass before merging | 활성화 |
| Required status check | `Unity Tests` (GitHub Actions) |
| Require branches to be up to date before merging | 활성화 |
| Require conversation resolution before merging | 활성화 |
| Do not allow bypassing the above settings | 활성화 |
| Allow force pushes | 비활성화 |
| Allow deletions | 비활성화 |

`Unity Tests`는 1.5단계의 CI 실행 이후 검색하여 추가합니다. `Unity Test Results`는 별도의 테스트 결과 표시용 Check이며, 필수 검사는 실제 작업 이름인 `Unity Tests`로 지정합니다. `Windows x64 Build`는 main에 병합한 뒤 실행되므로 필수 PR 검사로 지정하지 않습니다.

### 1.7. Windows 빌드 및 초기 환경 확인

첫 PR을 병합하여 Windows 빌드를 확인하거나, `Actions → Unity Windows Build → Run workflow → main`으로 수동 실행합니다.

빌드 성공 후 실행 결과 페이지의 `Artifacts`에서 `Windows-x64-<commit SHA>`를 다운로드하고 압축을 풉니다. `UnityGame.exe`를 실행하여 화면 표시와 종료가 정상인지 확인합니다. EXE와 함께 생성된 데이터 폴더 및 DLL은 같은 위치에 유지합니다.

### 1.8. 게임 개발 시작

새 프로젝트의 루트에서 작업 브랜치를 생성합니다.

```powershell
git status
git switch main
git pull --ff-only
git switch -c feature/initial-gameplay
```

이후 작업 브랜치에서 기능을 개발하고 Pull Request를 생성합니다. CI를 통과한 변경만 main에 병합합니다.

### 신규 프로젝트 설정 체크리스트

- [ ] 템플릿으로 새 Private 저장소 생성
- [ ] Git Clone 및 Git LFS 초기화
- [ ] Unity 프로젝트 실행 및 로컬 테스트 6/6 통과
- [ ] GitHub Secrets 3개 등록
- [ ] main에서 Unity CI 실행 성공 및 공용 Library 캐시 생성
- [ ] Classic Branch Protection 및 필수 검사 `Unity Tests` 설정
- [ ] Windows 빌드 성공 및 EXE 실행 확인
- [ ] 작업 브랜치 생성 후 게임 개발 시작

## 2. 템플릿 상속 범위

| 항목 | 자동 복사 여부 |
| --- | --- |
| Assets, Packages, ProjectSettings | 자동 복사 |
| URP 2D·3D 환경 및 Input System | 자동 복사 |
| `.gitignore`, `.gitattributes` | 자동 복사 |
| EditMode / PlayMode 테스트 | 자동 복사 |
| GitHub Actions CI/CD Workflow 및 캐시 로직 | 자동 복사 |
| README.md / AGENTS.md | 자동 복사 |
| Repository Secrets | 새 저장소에서 등록 |
| Branch Protection 및 저장소별 권한 | 새 저장소에서 설정 |
| Library 캐시 및 기존 Actions 실행 결과 | 새 저장소에서 생성 |
| 기존 Git 커밋 이력 | 복사되지 않음 |

템플릿의 이후 변경 사항은 이미 생성된 프로젝트에 자동 반영되지 않습니다. 각 프로젝트에서 필요한 변경을 별도로 적용하고 검증합니다.

## 3. 개발 환경 및 주요 기능

| 항목 | 설정 |
| --- | --- |
| Unity | 6000.7.0f1 |
| Language | C# |
| Render Pipeline | URP |
| Renderer | Universal Renderer / 2D Renderer |
| Input | Unity Input System |
| Color Space | Linear |
| Scripting Backend | Mono |
| Build Platform | Windows x64 |
| Version Control | Git / Git LFS |
| CI/CD | GitHub Actions / GameCI |
| Development OS | Windows |
| CI Runner | Ubuntu 24.04 |

- 2D·3D 공용 렌더링 및 초기 Smoke Test 환경
- PR 자동 컴파일 검증과 EditMode / PlayMode 테스트
- Windows x64 자동 빌드 및 결과물 저장
- Unity Library 캐싱, 테스트·빌드 캐시 분리, 중복 Workflow 실행 취소
- 불필요한 기본 패키지를 제거한 경량 프로젝트 구성
- AI 코딩 에이전트를 위한 [AGENTS.md](AGENTS.md) 개발 지침

## 4. 프로젝트 구조

```text
Project Root/
├── .github/
│   └── workflows/
│       ├── ci.yml
│       └── build.yml
├── Assets/
│   └── Tests/
│       ├── EditMode/
│       └── PlayMode/
├── Packages/
│   ├── manifest.json
│   └── packages-lock.json
├── ProjectSettings/
├── .gitattributes
├── .gitignore
├── AGENTS.md
└── README.md
```

게임 콘텐츠와 프로젝트별 시스템은 `Assets/` 하위에 구성합니다. 위 트리는 핵심 파일 및 폴더만 표시합니다.

## 5. Git Workflow

GitHub Flow 기반의 브랜치 전략을 사용합니다.

| 브랜치 | 용도 |
| --- | --- |
| `main` | 검증된 프로젝트 상태 |
| `feature/*` | 신규 기능 개발 |
| `fix/*` | 버그 수정 |
| `refactor/*` | 코드 구조 개선 |
| `chore/*` | 환경 및 설정 변경 |
| `docs/*` | 문서 수정 |

```text
main 동기화 → 작업 브랜치 생성 → 기능 개발 → 로컬 테스트
    → Commit & Push → Pull Request → Unity CI → Merge
    → Windows 자동 빌드 → Artifact 다운로드
```

main에 직접 Push하거나 Force Push하지 않습니다. 변경한 에셋에 대응하는 `.meta` 파일도 함께 관리하며, `Library/`, `Temp/`, `Logs/` 등 생성 파일은 커밋하지 않습니다.

## 6. CI/CD 동작 방식

| 항목 | Unity CI | Unity Windows Build |
| --- | --- | --- |
| Workflow | `.github/workflows/ci.yml` | `.github/workflows/build.yml` |
| 실행 조건 | main 대상 PR / 수동 실행 | main Push (PR 병합 포함) / 수동 실행 |
| 작업 이름 | `Unity Tests` | `Windows x64 Build` |
| 수행 작업 | 컴파일, EditMode 및 PlayMode 테스트 | Windows x64 플레이어 빌드 |
| Artifact | `unity-test-results` | `Windows-x64-<commit SHA>` |
| Artifact 보관 기간 | 14일 | 14일 |
| 작업 제한 시간 | 60분 | 60분 |

CI는 테스트 실패 및 컴파일 오류를 실패 상태로 보고합니다. 테스트 결과는 실패 시에도 업로드를 시도합니다. Branch Protection의 필수 검사와 함께 사용하면 실패한 PR의 병합을 제한할 수 있습니다. Windows 빌드는 성공한 경우 Artifact를 업로드합니다.

Windows 빌드의 기본 설정은 `StandaloneWindows64`, 빌드 이름 `UnityGame`, 출력 폴더 `build`입니다. 현재 테스트는 Linux Runner에서 수행하며 Windows 플레이어 빌드는 별도로 검증합니다. Windows 전용 플러그인이나 플랫폼 의존 기능을 도입하면 추가 테스트가 필요할 수 있습니다.

### GameCI 호환성

| 구성 | 검증된 버전 |
| --- | --- |
| Unity Test Runner | `v4.3.2` |
| Unity Builder | `v5.0.1` |
| Container Registry Image Version | `4` |
| Runner | `ubuntu-24.04` |

Unity 버전은 `ProjectSettings/ProjectVersion.txt`에서 자동 감지합니다. Unity 및 GameCI 버전 변경은 별도의 PR에서 라이선스 인증, 테스트, 빌드까지 검증한 후 적용합니다.

## 7. 자동 테스트 및 프로젝트 설정 변경

Unity Editor의 `Window → General → Test Runner`에서 EditMode / PlayMode 테스트를 실행합니다.

| 테스트 종류 | 초기 검증 항목 |
| --- | --- |
| EditMode (3개) | 기본 Render Pipeline 설정, SmokeTest2D 씬 존재, SmokeTest3D 씬 존재 |
| PlayMode (3개) | GameObject 생성 및 제거, SmokeTest2D 씬 로드, SmokeTest3D 씬 로드 |

게임 기능을 추가하거나 버그를 수정할 때 관련 테스트를 작성합니다. 초기 6개 테스트는 템플릿 환경을 확인하는 Smoke Test이며 실제 게임 기능 전체를 검증하지는 않습니다.

`SmokeTest2D` 또는 `SmokeTest3D`를 삭제하거나 이름을 변경하는 경우 Build Scenes 설정과 관련 테스트도 함께 수정하거나 동등한 검증으로 대체합니다. 프로젝트 이름, 회사 이름, 해상도, Renderer 선택, 폴더 구성 및 빌드 이름은 실제 게임 요구사항에 맞게 변경할 수 있습니다.

## 8. 성능 및 캐싱

CI/CD 실행 시간 단축을 위해 다음 방식을 사용합니다.

- Runner에서 불필요한 SDK 제거로 디스크 공간 확보
- Unity 버전 및 패키지 잠금 파일 해시 기반 Library 캐시
- CI 테스트용 캐시와 Windows 빌드용 캐시 분리
- 같은 브랜치/PR의 중복 Workflow 실행 취소
- 불필요한 기본 Unity 패키지 제거

main에서 Unity CI를 수동 실행하면 이후 PR에서 사용할 수 있는 공용 캐시를 생성합니다. Unity 버전 또는 패키지 구성이 바뀌거나 캐시가 만료된 경우 main CI를 다시 수동 실행하여 새 캐시를 생성할 수 있습니다. 매번 병합할 때 main CI가 자동 실행되는 구성은 아닙니다.

템플릿 개발 당시 성공한 실행에서 PR 검증은 약 9분대, 캐시가 적용된 Windows 빌드는 약 6분대까지 단축되었습니다. 이는 빈 템플릿의 측정 사례이며, 실제 실행 시간은 에셋 규모, 캐시 적중, Runner 성능 등에 따라 달라집니다.

프로젝트가 커지면 디스크·메모리 사용량, Git LFS 및 Actions 사용량, 작업 제한 시간(60분)을 확인하고 필요한 경우 Runner 및 캐시 전략을 조정합니다.

## 9. 문제 해결

| 증상 | 확인 및 조치 |
| --- | --- |
| `Missing Unity License File` | 새 저장소의 Secrets 3개 등록 여부 및 라이선스 유효성 확인 후 재실행 |
| 라이선스 인증 오류 | 계정 및 라이선스 유효성, GameCI 버전 호환성 확인 |
| `manifest.json is not valid JSON` | JSON 문법 및 쉼표 확인 후 Unity 재실행 |
| 패키지 다운로드 HTTP 503 | 패키지 서버 또는 네트워크 문제 가능성 확인 후 재실행; 반복 시 로그 분석 |
| 디스크 공간 부족 | Runner 디스크 정리 로그, Docker·Library·프로젝트 용량 확인 |
| `Unity Tests` 실패 | Unity Test Results, 컴파일 로그 및 테스트 Artifact 확인 |
| 필수 상태 검사 검색 불가 | main에서 Unity CI가 성공적으로 실행됐는지 확인 |
| Windows 빌드 실패 | `Build Windows player` 로그 확인 |
| 분홍색 머티리얼 | URP Asset 및 Renderer 설정 확인 |
| Git LFS 오류 | Git LFS 설치, `.gitattributes` 추적 설정 및 LFS 객체 확인 |

PowerShell에서 패키지 manifest의 JSON 문법을 검사할 수 있습니다.

```powershell
Get-Content Packages/manifest.json -Raw | ConvertFrom-Json -ErrorAction Stop | Out-Null
```

## 10. 템플릿 유지보수 및 보안

- 템플릿에는 게임 프로젝트에 종속적인 콘텐츠를 포함하지 않습니다. Git LFS 추적 규칙은 유지하되, 템플릿 저장소에는 실제 LFS 관리 파일을 포함하지 않습니다.
- Unity 버전, 패키지, Renderer 및 Workflow 변경은 별도의 작업 브랜치에서 테스트와 빌드를 검증합니다. `packages-lock.json`은 Unity가 의존성을 갱신하도록 합니다.
- Unity 라이선스 및 계정 인증 정보는 Repository Secrets로만 관리하고 Git, 로그, Artifact, 캐시에 저장하지 않습니다.
- 현재 Workflow는 신뢰할 수 있는 저장소 내부 브랜치 기반 개발을 전제로 합니다. 신뢰할 수 없는 외부 PR 코드에 Secrets를 제공하지 않으며, 인증이 필요한 Workflow의 실행 권한을 주의하여 관리합니다.
- Codex 등 AI 코딩 에이전트는 [AGENTS.md](AGENTS.md)의 개발 및 변경 검증 규칙을 따릅니다.
- 템플릿 변경 이후에는 새 저장소 생성, 로컬 테스트, CI, Windows 빌드 등 필요한 재현성 검증을 진행합니다.
