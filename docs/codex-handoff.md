# Potfilo .NET 서버 Codex 작업 인수인계

이 프로젝트는 Unreal 게임의 백엔드다. 타이틀에서 로그인하고, 캐릭터 선택창에 들어갈 때 내 캐릭터들의 외형을 한 번에 가져온다. 실제 게임에 진입할 때는 선택한 캐릭터의 장착품, 가방 아이템과 스탯을 받는 흐름을 설계했다. 현재 작업 범위는 이 .NET 서버 저장소다.

## 현재 구현

- 솔루션은 `Potfilo_WebServer.sln`이고, `Potfilo.Web`과 `Potfilo.Tcp`는 .NET 8을 대상으로 한다. 솔루션 루트에서 `dotnet run --project .\Potfilo.Web`으로 실행한다. 기본 HTTP 주소는 `http://127.0.0.1:18080`, 개발 Swagger는 `/swagger`다.
- [Program.cs](../Potfilo.Web/Program.cs)에서 `ApplicationDbContext`는 랭킹용 SQLite `game_results.db`를, `GameDbContext`는 게임용 SQLite `game.db`를 사용한다. 각 경로는 `DatabasePath`와 `GameDatabasePath`로 지정할 수 있다. 기존 게임 DB는 데이터 보존을 전제로 갱신한다. 현재 초기화는 `EnsureCreatedAsync`와 기존 DB에 필요한 스키마 갱신을 조합한다.
- [AuthController.cs](../Potfilo.Web/Controllers/AuthController.cs)에 회원가입, 로그인, 리프레시 토큰 갱신, 회원 탈퇴가 있다. 액세스 토큰은 30분, 리프레시 세션은 최초 로그인부터 14일이다. 갱신할 때는 저장된 리프레시 토큰 해시를 교체한다. 클라이언트는 일반 요청에 액세스 토큰을, 갱신 요청에 리프레시 토큰을 사용한다.
- [CharactersController.cs](../Potfilo.Web/Controllers/CharactersController.cs)의 `GET /api/characters`는 토큰에서 계정 ID를 읽고 자기 계정의 삭제되지 않은 캐릭터만 반환한다. 각 항목은 `characterId`, `displayName`, `level`, `className`, `equipment`로 구성된다. 장비는 왼손 무기, 오른손 무기, 헬멧의 `slotKey`, `definitionKey`, `twoHanded`를 포함한다. Unreal은 공통 마네킹을 사용하고 장비 메시와 소켓은 원형 Data Asset에서 읽는다. 보유 캐릭터가 0명이면 `200 OK`와 `[]`가 반환된다.
- 같은 컨트롤러의 `POST /api/characters`는 액세스 토큰과 `{"displayName":"아린","classKey":"warrior"}`를 받는다. 서버 시작 시 warrior(전사), rouge(도적), mage(마법사)를 등록한다. 요청이 성공하면 레벨 1 캐릭터와 오른손에 장착된 레벨 1 일반 한손검 `OneHandedSword_1`이 한 트랜잭션에서 저장되고, 목록과 같은 형식의 캐릭터 객체를 `201 Created`로 반환한다. 계정에 삭제되지 않은 캐릭터가 4명이면 `409 Conflict`를 반환한다.
- `DELETE /api/characters/{characterId}`는 액세스 토큰으로 확인한 계정의 캐릭터에 UTC 삭제 시각을 기록하고 `204 No Content`를 반환한다. 캐릭터가 없거나 이미 삭제됐거나 다른 계정 소유면 `404 Not Found`를 반환한다. 삭제된 캐릭터는 목록과 생성 한도 집계에서 제외되고, 장착 아이템과 확정 접사 행은 DB에 보존한다.
- [TcpGameServer.cs](../Potfilo.Tcp/TcpGameServer.cs)는 웹 앱이 함께 실행하는 루프백 TCP 리스너다. 기본 포트는 `18081`이다. 지금 구현된 명령은 `ping`에 `pong`을 돌려주는 연결 확인이다.

## 아이템 카탈로그와 SQLite

[카탈로그 목록](../Potfilo.Web/Data/ItemCatalog/catalog.json)에 Unreal MCP로 내보낸 원형, 기본 스탯, 접사 후보, 드랍 테이블, 품질 규칙, 무기 동작 JSON의 위치가 있다. 새 환경은 이 파일들로 카탈로그 DB를 채울 수 있다.

- `ItemCatalogSeeder`는 원형 139개와 허용 슬롯 198쌍 중 DB에 없는 행을 등록한다. 벨트 원형 3개의 서버 가방 크기는 가로 2칸, 세로 1칸이다.
- `AffixCatalogSeeder`는 접사 정의 85개와 효과 범위 120개를 등록한다. `item_affixes.affix_row_key`는 `affix_definitions.affix_key`를 참조한다. 드랍에서 실제로 뽑힌 값은 `affix_modifiers.stat_value`에 보관한다. 예를 들어 `Damage_T1`의 추첨 범위는 `+2~4`이고 한 아이템에 뽑힌 값 `+3`은 패치 이후에도 유지한다.
- 서버 시작 시 `game.db`에 누락된 기본 직업을 등록한다. 첫 캐릭터가 저장되기 전에는 빈 목록이 정상이다. 실행 데이터와 계정은 PC마다 달라질 수 있다.
- 장비 프리뷰는 `definitionKey`를 Unreal 로컬 카탈로그에 연결한다. 양손 무기는 오른손 슬롯에 둔다. 일부 무기와 헬멧에는 장착용 메시가 비어 있다. 드랍 원본에는 빈 아이템 참조 57개가 있고 카탈로그의 `validation`에 기록돼 있다. 상세 설계는 [아이템 데이터 설계](item-data-design.html)를 참고한다.

## 다음 구현을 시작할 때

가장 최근에 완료한 범위는 캐릭터 선택창의 목록 조회, 생성, 소프트 삭제 API다. 그다음 사용자가 인게임 진입 데이터를 요청하면, 선택한 캐릭터 한 명의 전체 상태를 돌려주는 별도 API를 검토한다. 이때 토큰의 계정 소유권과 캐릭터의 삭제 여부를 확인하고, 장착품과 가방 아이템 및 확정 접사를 같은 캐릭터 상태로 읽어야 한다. 최종 스탯의 기준과 HP·스태미나를 재입장 시 복원할지는 구현 전에 정할 사항이다. 멀티플레이에서는 검증된 서버 상태를 게임 서버가 사용하도록 설계한다.

마지막 검증에서 빌드와 캐릭터 목록 HTTP 테스트를 통과했다. 빈 목록, 계정별 접근 제한, 삭제 캐릭터 제외, 양손 무기와 헬멧 응답을 임시 DB에서 확인했다. 기존 `tests/smoke_test.py`는 `/`에서 “웹서버 공부중”을 기대하지만 현재 앱은 “웹서버 실행중”을 반환해 실패한다.

## 새 Codex에 보낼 시작 메시지

> 이 작업 폴더의 `docs/codex-handoff.md`를 읽고 현재 .NET 서버 구현과 설계 결정을 파악해 줘. 문서의 상태는 실제 코드와 DB에서 확인하고, 내가 요청하는 작업부터 이어서 진행해 줘.
