# SmartFactory CMMS · Blazor Web App Tutorial (.NET 10) 개발 가이드

본 프로젝트는 **`rules.md` 엔터프라이즈 개발 지침**을 준수하여 구축된 **C# 단일 스택 기반 Blazor Web App (.NET 10 LTS)** 튜토리얼 및 스마트팩토리 설비보전(CMMS/MES) 웹 애플리케이션입니다.

---

## 1. 핵심 요구사항 및 아키텍처 특징

| 구분 | 적용 기술 및 설계 내용 |
| :--- | :--- |
| **SDK & Runtime** | **.NET 10 (LTS)** (`net10.0`), C# 최신 문법 (Primary Constructors, Pattern Matching, File-scoped Namespaces, Nullable Reference Types) |
| **렌더링 아키텍처** | **Blazor Web App 하이브리드 렌더링** — 로그인(`/login`)은 정적 **SSR**, 업무 화면(`/dashboard`, `/assets`, `/workorders`, `/telemetry`, `/tutorial`)은 **InteractiveServer** 모드 적용 |
| **시작 페이지 정책** | 웹사이트 루트(`/`) 및 미인증 접근 시 자동으로 **로그인 페이지(`/login`)**로 진입하도록 라우팅 및 쿠키 인증 가드 구성 |
| **UI 프레임워크** | **MudBlazor 9** (`MudLayout`, `MudTable`, `MudDialog`, `MudChart`, `MudTabs`, `MudSnackbar` 등 반응형 엔터프라이즈 디자인) |
| **Hybrid Data Access** | **Dapper** (대용량 다중 조인 조회 및 대시보드 집계) + **Entity Framework Core 10** (CUD 비즈니스 트랜잭션 및 감사 로그 기록) |
| **동시성/수명주기 격리** | Blazor Server Circuit 간 멀티스레딩 충돌 방지를 위해 `IDbConnectionFactory` 및 `IDbContextFactory<AppDbContext>` 패턴 적용 |
| **실시간 통신** | **ASP.NET Core SignalR** (`/hubs/factory`) 허브를 통한 실시간 IoT 센서 측정값 스트리밍 및 임계치 초과 경보 브로드캐스트 |
| **인코딩 & 컨테이너** | 전 소스 파일 **UTF-8 한글 인코딩** 적용 및 **Linux Docker Container** 멀티스테이지 배포(`Dockerfile`) 지원 |

---

## 2. Clean Architecture 솔루션 구조

비즈니스 도메인과 인프라, UI 계층의 결합도를 낮추기 위해 4개의 프로젝트로 엄격히 분리되어 있습니다.

```mermaid
flowchart TD
    Web["BlazorTutorial.Web (Presentation / UI)<br/>MudBlazor Razor Components · ViewModels · SignalR Hub"]
    App["BlazorTutorial.Application (Application Layer)<br/>DTOs · Service Interfaces · IDbConnectionFactory"]
    Infra["BlazorTutorial.Infrastructure (Infrastructure Layer)<br/>EF Core 10 AppDbContext · Dapper Services · Oracle 21c"]
    Domain["BlazorTutorial.Domain (Domain Layer)<br/>14 Oracle Entities (SYS_USERS, ASSETS, WORK_ORDERS 등)"]

    Web --> App
    Web --> Infra
    Infra --> App
    App --> Domain
    Infra --> Domain
```

### 계층별 주요 파일 안내
1. **`BlazorTutorial.Domain`**
   - `Entities/DomainEntities.cs`: Oracle 21c 데모 DB의 14개 핵심 테이블과 1:1 매핑되는 순수 도메인 엔티티 정의
2. **`BlazorTutorial.Application`**
   - `DTOs/AppDtos.cs`: 화면 및 계층 간 데이터 전송 객체(DTO)
   - `Interfaces/AppInterfaces.cs`: `IDbConnectionFactory`, `IAuthService`, `IDashboardService`, `IAssetService`, `IWorkOrderService`, `ITelemetryService` 인터페이스
3. **`BlazorTutorial.Infrastructure`**
   - `Persistence/OracleDbConnectionFactory.cs`: Dapper 전용 격리 `OracleConnection` 생성 팩토리
   - `Persistence/AppDbContext.cs`: EF Core 10 `DbContext` 및 Oracle `GENERATED ALWAYS AS IDENTITY` 컬럼 Fluent API 매핑
   - `Services/InfrastructureServices.cs`: Dapper(조회)와 EF Core 10(CUD/트랜잭션)을 결합한 하이브리드 서비스 구현체
   - `DependencyInjection.cs`: Infrastructure DI 컨테이너 등록 확장 메서드
4. **`BlazorTutorial.Web`**
   - `Program.cs`: 쿠키 인증, MudBlazor, SignalR, DI 및 `/auth/login`, `/auth/logout` 엔드포인트 구성
   - `ViewModels/PageViewModels.cs`: Razor 뷰의 `@code` 비대화를 방지하기 위한 화면별 ViewModel 계층
   - `Hubs/FactoryHub.cs`: 실시간 텔레메트리 및 알림 브로드캐스트용 SignalR 허브
   - `Components/Pages/`:
     - `Login.razor`: 웹사이트 시작 로그인 페이지 (SSR + 원클릭 데모 계정 선택기)
     - `Dashboard.razor`: 통합 관제 대시보드 (Dapper 다중 집계 + `MudChart`)
     - `AssetManagement.razor` & `AssetDialog.razor`: Step 1 설비 자산 CRUD
     - `WorkOrderManagement.razor` & `WorkOrderDialog.razor`: Step 2 정비 작업 오더 및 예비부품 관리
     - `RealtimeTelemetry.razor`: Step 3 IoT 센서 시뮬레이터 및 SignalR 실시간 경보 센터
     - `BlazorTutorialGuide.razor`: Step 4 Blazor 상태 바인딩 실습실 및 감사 로그(`SYS_AUDIT_LOGS`) 뷰어

---

## 3. 데모 DB 접속 정보 및 테스트 계정

### 3.1 Oracle 21c 접속 설정
DB 연결 문자열은 저장소에 커밋하지 않습니다. 접속 정보(호스트·계정·비밀번호)는 담당자에게 별도로 받으세요.

**개발 환경 (User Secrets)**
```bash
dotnet user-secrets set "ConnectionStrings:OracleConnection" "Data Source=<host>:1521/<service>;User Id=<user>;Password=<password>;" --project BlazorTutorial.Web
```

**운영 / Docker (환경변수)**
```bash
docker run -e ConnectionStrings__OracleConnection="Data Source=<host>:1521/<service>;User Id=<user>;Password=<password>;" ...
```

연결 문자열이 없으면 앱 시작 시 `Connection string 'OracleConnection' is not configured.` 오류가 발생합니다.

> 데모 비밀번호(`1234`) 우회 로그인은 `appsettings.Development.json`의 `Authentication:EnableDemoPasswordBypass: true` 설정이 있는 **개발 환경에서만** 동작합니다.

### 3.2 데모 로그인 계정 (`SYS_USERS` & `SYS_ROLES` 연동)
로그인 화면(`/login`) 좌측의 **원클릭 데모 계정 버튼**을 클릭하면 즉시 자동 입력 및 로그인이 수행됩니다. 직접 입력 시 기본 데모 비밀번호는 `1234`입니다.

| 로그인 ID (`LOGIN_ID`) | 이름 (`USER_NAME`) | 직책 / 부서 | 권한 코드 (`ROLE_CODE`) | 설명 |
| :--- | :--- | :--- | :--- | :--- |
| **`admin`** | 김철수 관리자 | 시스템총괄이사 / 스마트제조총괄본부 | `ROLE_ADMIN`, `ROLE_MAINTENANCE` | 시스템 전체 제어 및 설비/작업오더 관리 |
| **`kwon_jm`** | 권진명 팀장 | 설비보전팀장 / 설비보전기술팀 | `ROLE_MAINTENANCE` | 작업 오더 생성·수행 및 설비 상태 변경 |
| **`choi_wh`** | 최원호 반장 | 생산1라인직장 / 생산운영팀 | `ROLE_OPERATOR` | 설비 실시간 모니터링 및 작업 오더 요청 |
| **`yoon_sy`** | 윤서연 과장 | 품질검사파트장 / 스마트품질보증팀 | `ROLE_AUDITOR` | 전체 감사 로그 조회 및 센서 이력 분석 |
| **`viewer_guest`** | 게스트 관람자 | 방문객/뷰어 / 스마트제조총괄본부 | `ROLE_VIEWER` | 대시보드 및 설비 현황 단순 조회 |

---

## 4. 단계별 튜토리얼 개발 가이드 (Step-by-Step)

### Step 0 · SSR 로그인 및 Claims 기반 쿠키 인증 (`Login.razor` & `Program.cs`)
- **핵심 원리**: Blazor Web App에서 암호화된 인증 쿠키(`Set-Cookie` HTTP 헤더)를 발급하려면 정적 SSR 또는 HTTP 엔드포인트 요청/응답 사이클이 필요합니다.
- **구현 방식**:
  1. `App.razor`에서 요청 경로가 `/login`일 때 `PageRenderMode`를 `null`(SSR)로 지정합니다.
  2. `/auth/login` POST 엔드포인트에서 `IAuthService.AuthenticateAsync`를 호출해 Dapper로 `SYS_USERS`와 `SYS_USER_ROLES`를 조회하고, EF Core 10으로 `LAST_LOGIN_AT` 갱신 및 `SYS_AUDIT_LOGS`에 `LOGIN` 이력을 기록합니다.
  3. `HttpContext.SignInAsync`로 `ClaimTypes.Name`, `ClaimTypes.Role`, `Department`, `Position` 클레임이 담긴 쿠키를 발급한 뒤 `/dashboard`로 리다이렉트합니다.

### Step 1 · Hybrid Data Access 설비 자산 CRUD (`AssetManagement.razor`)
- **핵심 원리**: 그리드 검색·필터링은 **Dapper**로 빠르게 패칭하고, 엔티티 생성·수정·삭제는 **EF Core 10**으로 트랜잭션 무결성을 보장합니다.
- **구현 방식**:
  - 조회(`AssetService.GetAssetsAsync`): `IDbConnectionFactory`로 연결을 열어 `ASSETS`, `ASSET_CATEGORIES`, `SYS_USERS`를 조인 조회합니다.
  - 저장(`AssetService.SaveAssetAsync`): `IDbContextFactory<AppDbContext>`로 독립된 `DbContext`를 생성하여 `ASSETS` CUD와 `SYS_AUDIT_LOGS` 기록을 단일 `SaveChangesAsync()` 트랜잭션으로 커밋합니다.
  - UI 피드백: `MudDialog`(`AssetDialog.razor`)를 통해 모달 폼 검증을 수행하고, 완료 또는 비즈니스 예외(작업 오더가 존재하는 설비 삭제 방지 등)를 `MudSnackbar`로 안내합니다.

### Step 2 · 정비 작업 오더 상태 워크플로우 (`WorkOrderManagement.razor`)
- **핵심 원리**: 현업 정비 프로세스(`REQUESTED → ASSIGNED → IN_PROGRESS → COMPLETED`)를 원클릭 액션 버튼과 모달 다이얼로그로 제어합니다.
- **구현 방식**:
  - `WORK_ORDERS` 테이블의 `CLOB` 컬럼(`DESCRIPTION`)은 Dapper 조회 시 `DBMS_LOB.SUBSTR`로 안전하게 매핑합니다.
  - 두 번째 탭(`SPARE_PARTS`)에서는 현재고(`STOCK_QTY`)가 안전재고(`SAFETY_QTY`) 이하인 품목을 자동 감지해 발주 경고를 표시합니다.

### Step 3 · SignalR 실시간 IoT 텔레메트리 & 경보 (`RealtimeTelemetry.razor`)
- **핵심 원리**: 설비의 온도(`TEMPERATURE`), 진동(`VIBRATION`), 압력(`PRESSURE`), 전류(`CURRENT`) 측정값을 실시간으로 수집하고 임계치 초과 시 경보를 전파합니다.
- **구현 방식**:
  - 측정값 송신 시 `TelemetryService.RecordSimulatedTelemetryAsync`가 임계치를 판별하여 `WARNING` 또는 `CRITICAL` 상태일 때 `REALTIME_NOTIFICATIONS` 테이블에 경보 데이터를 자동 생성합니다.
  - `IHubContext<FactoryHub>`를 통해 `/hubs/factory`에 연결된 모든 브라우저로 `ReceiveTelemetry` 이벤트를 즉시 브로드캐스트하여 화면 새로고침 없이 테이블과 스낵바 알림을 갱신합니다.

### Step 4 · Blazor 상태 바인딩 실습실 & 감사 로그 (`BlazorTutorialGuide.razor`)
- **핵심 원리**: ViewModel 기반 상태 관리(`InteractiveCounter`), 실시간 양방향 바인딩(`@bind-Value` + `Immediate="true"`), 그리고 `SYS_AUDIT_LOGS` 테이블에 기록된 모든 사용자 활동 이력을 실시간으로 검증합니다.

---

## 5. 빌드 및 실행 방법

### 5.1 로컬 개발 환경 실행 (.NET 10 CLI)
```powershell
# 1. 솔루션 전체 빌드
dotnet build

# 2. 웹 애플리케이션 실행
dotnet run --project BlazorTutorial.Web
```
실행 후 브라우저에서 표시되는 주소(예: `http://localhost:5000` 또는 `launchSettings.json`에 지정된 포트)로 접속하면 자동으로 `/login` 페이지가 열립니다.

### 5.2 Linux Docker 컨테이너 빌드 및 실행
```bash
# 1. Docker 이미지 빌드
docker build -t smartfactory-blazor-tutorial:1.0 .

# 2. 컨테이너 실행 (포트 8080)
docker run -d -p 8080:8080 --name blazor-tutorial smartfactory-blazor-tutorial:1.0
```
