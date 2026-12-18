\# AGENTS.md



\## 1. Purpose



이 문서는 Unity 프로젝트에서 작업하는 AI 코딩 에이전트의 공통 개발 지침을 정의합니다.



모든 작업은 프로젝트의 안정성, 유지보수성, 재사용성 및 기존 에셋과의 호환성을 우선합니다.



\## 2. Project Environment



\- Engine: Unity 6000.7.0f1

\- Language: C#

\- Render Pipeline: URP

\- Renderer: Universal Renderer / 2D Renderer

\- Input: Unity Input System

\- Target Platform: Windows x64

\- Scripting Backend: Mono

\- Version Control: Git / Git LFS

\- CI/CD: GitHub Actions / GameCI

\- Development Environment: Windows / PowerShell



별도의 요청 없이 Unity 버전, 렌더링 파이프라인, 빌드 플랫폼 또는 스크립팅 백엔드를 변경하지 않습니다.



\## 3. General Principles



\- 작업 전에 기존 프로젝트 구조와 구현을 확인합니다.

\- 사용자 요구사항에 직접 관련된 범위만 수정합니다.

\- 기존 시스템과 코드 스타일을 존중합니다.

\- 불필요한 리팩터링을 수행하지 않습니다.

\- 이미 존재하는 기능을 중복 구현하지 않습니다.

\- 단순하고 유지보수하기 쉬운 해결책을 우선합니다.

\- 필요하지 않은 외부 패키지나 프레임워크를 추가하지 않습니다.

\- 확인하지 않은 API나 기능이 존재한다고 가정하지 않습니다.

\- 실제로 수행하지 않은 테스트를 성공했다고 보고하지 않습니다.



\## 4. C# Coding Standards



\### Naming



\- Class, Struct, Enum: PascalCase

\- Method, Property: PascalCase

\- Parameter, Local Variable: camelCase

\- Private Field: camelCase 또는 기존 프로젝트 규칙

\- Interface: I 접두사 사용



\### Implementation



\- 하나의 클래스는 명확한 책임을 가집니다.

\- 필요한 경우 접근 제한자를 명시합니다.

\- 매직 넘버와 불필요한 하드코딩을 피합니다.

\- Inspector에서 설정해야 하는 비공개 필드는 `\[SerializeField]`를 활용합니다.

\- 기존 직렬화 필드의 이름 변경 시 데이터 손실 가능성을 검토합니다.

\- 불필요한 전역 상태와 Singleton 사용을 피합니다.

\- 상속보다 합성을 우선적으로 고려합니다.

\- 과도한 추상화와 설계 패턴 도입을 피합니다.



\## 5. Unity Development Rules



\### Lifecycle



\- Awake, OnEnable, Start, Update 등의 실행 순서를 고려합니다.

\- 이벤트 등록과 해제를 적절한 Lifecycle에서 관리합니다.

\- 불필요한 Update 호출을 피합니다.

\- 매 프레임 반복적인 GetComponent 및 객체 검색을 피합니다.

\- 필요한 경우 참조를 캐싱합니다.

\- Unity API의 메인 스레드 제약을 준수합니다.



\### Performance



\- 반복적인 메모리 할당을 최소화합니다.

\- 빈번한 Instantiate 및 Destroy가 실제 병목인 경우 Object Pooling을 고려합니다.

\- 과도한 최적화보다 측정 결과를 기반으로 개선합니다.

\- 성능 최적화 과정에서 기존 기능을 제거하지 않습니다.



\### Input



\- 새로운 입력 기능은 Unity Input System을 사용합니다.

\- 기존 Input Actions 및 입력 처리 구조를 우선 재사용합니다.



\### Rendering



\- 2D 및 3D 렌더링 환경을 유지합니다.

\- 기존 URP Asset과 Renderer 설정을 임의로 교체하지 않습니다.

\- 새로운 Shader 및 Material은 현재 렌더링 파이프라인과의 호환성을 확인합니다.



\## 6. Assets and Serialization



Unity 에셋의 참조 관계 및 직렬화 데이터를 보호합니다.



\- 기존 `.meta` 파일을 불필요하게 삭제하거나 재생성하지 않습니다.

\- 에셋 이동 및 이름 변경 시 대응하는 `.meta` 파일도 함께 관리합니다.

\- 기존 GUID를 임의로 변경하지 않습니다.

\- Scene, Prefab, Material 등의 참조 관계를 유지합니다.

\- 직렬화 필드 변경 시 기존 Inspector 데이터의 보존 여부를 확인합니다.

\- Scene 및 Prefab의 대규모 YAML 수정을 피합니다.

\- 가능한 경우 Unity Editor 또는 검증된 Unity 편집 도구를 사용합니다.

\- 프로젝트 에셋을 삭제하기 전에 사용처를 확인합니다.



\## 7. Project Organization



새로운 게임 콘텐츠는 기존 프로젝트 구조에 맞춰 배치합니다.



프로젝트 구조가 아직 정의되지 않았다면 다음 구성을 참고할 수 있습니다.



```text

Assets/

├── Scripts/

├── Scenes/

├── Prefabs/

├── Art/

├── Audio/

├── Animations/

├── Materials/

├── ScriptableObjects/

├── Settings/

└── Tests/

&#x20;   ├── EditMode/

&#x20;   └── PlayMode/

```



실제로 필요하지 않은 폴더를 일괄 생성하지 않습니다.



Runtime 코드와 Editor 전용 코드를 구분합니다.



Assembly Definition은 프로젝트 규모와 의존 관계를 고려하여 사용합니다.



\## 8. Package Management



\- Packages/manifest.json 및 packages-lock.json을 버전 관리합니다.

\- 새로운 패키지를 추가하기 전에 기존 기능으로 해결할 수 있는지 확인합니다.

\- 프리릴리스 패키지는 특별한 필요가 없는 한 사용하지 않습니다.

\- packages-lock.json을 임의로 수동 편집하지 않습니다.

\- 패키지 변경 이후 Unity의 의존성 갱신 및 컴파일 결과를 확인합니다.

\- 패키지 추가 또는 제거가 테스트 및 빌드에 미치는 영향을 검토합니다.



\## 9. Testing



\### EditMode



다음 항목에 적합합니다.



\- 순수 C# 로직

\- 데이터 검증

\- 계산 및 상태 처리

\- 프로젝트 설정 확인

\- Editor 기능



\### PlayMode



다음 항목에 적합합니다.



\- Unity Lifecycle

\- Scene 로딩

\- GameObject 및 Component 동작

\- 실제 Runtime 시스템

\- 게임플레이 통합 검증



\### Testing Rules



\- 새로운 기능 및 버그 수정에는 필요한 테스트를 추가합니다.

\- 테스트는 가능한 한 독립적이고 재현 가능하게 작성합니다.

\- 테스트에서 생성한 객체와 상태를 적절하게 정리합니다.

\- 테스트 통과만을 목적으로 기존 검증을 제거하거나 무력화하지 않습니다.

\- 초기 Smoke Test는 대체 검증 없이 삭제하지 않습니다.

\- Scene 이름 또는 Build Scene 구성을 변경하면 관련 테스트를 함께 수정합니다.

\- Unity를 실행할 수 없는 환경에서는 테스트 미실행 사실을 명시합니다.



\## 10. Git Workflow



GitHub Flow 기반의 작업 방식을 사용합니다.



\- main 브랜치 직접 수정 및 Push 금지

\- 작업 목적에 맞는 별도 브랜치 사용

\- 작업 시작 전 git status 확인

\- 기존 사용자 변경 사항 보존

\- 작업 범위에 해당하는 파일만 수정

\- 관련 파일만 Commit 대상에 포함

\- 사용자 승인 없이 Commit, Push 또는 Merge하지 않음

\- Force Push 및 파괴적인 Git 명령 사용 금지



권장 브랜치 이름:



```text

feature/<name>

fix/<name>

refactor/<name>

chore/<name>

docs/<name>

```



권장 Commit 유형:



```text

feat:

fix:

refactor:

perf:

test:

docs:

chore:

```



\## 11. Git LFS and Generated Files



기존 .gitattributes 및 .gitignore 설정을 존중합니다.



대용량 바이너리 에셋은 프로젝트의 Git LFS 규칙에 따라 관리합니다.



다음과 같은 Unity 생성 파일 및 디렉터리를 Git에 추가하지 않습니다.



```text

Library/

Temp/

Obj/

Logs/

UserSettings/

Build/

build/

```



Unity 라이선스, 계정 인증 정보, API Key 및 기타 비밀 정보는 커밋하거나 출력하지 않습니다.



\## 12. CI/CD Rules



다음 Workflow는 프로젝트의 핵심 개발 환경입니다.



```text

.github/workflows/ci.yml

.github/workflows/build.yml

```



현재 검증된 구성:



\- GameCI Unity Test Runner v4.3.2

\- GameCI Unity Builder v5.0.1

\- Container Registry Image Version 4

\- Ubuntu 24.04 Runner

\- Windows x64 Build

\- EditMode 및 PlayMode 자동 테스트

\- Unity Library 캐싱



CI/CD 관련 요청이 없는 경우 해당 Workflow를 변경하지 않습니다.



다음 행위를 금지합니다.



\- 테스트 실패 무시

\- 필수 상태 검사 우회

\- 테스트 삭제를 통한 CI 통과

\- 인증 정보 노출

\- 근거 없는 GameCI 버전 변경

\- 캐시 사용을 위한 비밀 정보 저장

\- 신뢰할 수 없는 PR 코드에 Secrets 제공



Workflow 변경이 필요한 경우 변경 이유와 영향 범위를 명시하고 별도의 PR에서 검증합니다.



\## 13. Protected Configuration



다음 파일 및 설정은 명확한 작업 목적이 있는 경우에만 변경합니다.



```text

ProjectSettings/

Packages/manifest.json

Packages/packages-lock.json

.github/workflows/

.gitattributes

.gitignore

```



특히 다음 항목의 변경에는 호환성 검토가 필요합니다.



\- Unity Editor 버전

\- URP Asset 및 Renderer

\- Input System

\- Build Platform 및 Build Scenes

\- Scripting Backend

\- Assembly Definition

\- Unity Serialization

\- CI/CD 인증 및 캐시 설정



\## 14. Task Completion Criteria



작업 완료 전 다음 사항을 확인합니다.



\- 사용자 요구사항 충족

\- 불필요한 파일 변경 없음

\- 기존 기능 및 참조 관계 유지

\- C# 컴파일 오류 여부 확인

\- 관련 테스트 실행 및 결과 확인

\- 필요한 경우 문서 갱신

\- 변경된 파일 및 Git Diff 검토

\- 잠재적인 문제 및 미검증 항목 정리



\## 15. Final Report



작업 완료 보고에는 다음 내용을 포함합니다.



1\. 작업 요약

2\. 수정된 주요 파일

3\. 구현 방식 및 변경 이유

4\. 테스트 실행 결과

5\. 발견된 문제 및 제한 사항

6\. 추가 작업이 필요한 항목



실행하지 않은 테스트나 확인하지 않은 동작을 성공으로 보고하지 않습니다.



사용자의 요청 없이 새로운 기능을 추가하거나 작업 범위를 확장하지 않습니다.

