# Potfilo WebServer

WepApiStudy의 ASP.NET Core 컨트롤러, EF Core DbContext, Swagger 구성을 .NET 8로 재구성했다. 게임 기록은 SQLite에 저장한다. 웹 프로젝트가 같은 솔루션의 TCP 리스너를 함께 실행한다.

## 로컬 실행

Visual Studio에서 `Potfilo_WebServer.sln`을 열고 `Potfilo.Web`을 시작하거나 루트의 `run.bat`을 실행한다. .NET 8 이상 SDK와 .NET 8 ASP.NET Core 런타임이 필요하다.

- 웹 기본 주소는 `http://127.0.0.1:18080`, Swagger UI는 개발 환경의 `/swagger`다.
- TCP 기본 주소는 `127.0.0.1:18081`이다. 4바이트 big-endian 길이 뒤에 UTF-8 본문을 보낸다. TCP 요청 본문 `ping`에 `pong`을 반환한다. 최대 본문은 4,096바이트다.
- SQLite 파일은 `Potfilo.Web/data/game_results.db`에 생성한다. 환경 변수 `DatabasePath`에 절대 경로를 지정해 별도 파일을 사용할 수 있다.
- 포트는 `Potfilo.Web/appsettings.json`의 `Urls`와 `GameTcp:Port`에서 바꾼다. Visual Studio 실행 시에는 launchSettings.json의 applicationUrl도 적용된다. 종료는 Ctrl+C다.

| 메서드 | 경로 | 응답 |
| --- | --- | --- |
| GET | / | 웹서버 공부중 |
| GET | /api/Values | 빨간색 Test1 HTML |
| GET | /api/Ranking | 점수 내림차순, 동점은 ID 오름차순 |
| GET | /api/Ranking/{id} | 기록 또는 JSON null |
| POST | /api/Ranking | 입력 ID를 무시하고 새 기록 생성, true |
| PUT | /api/Ranking | UserId가 일치하는 최소 ID 기록의 이메일·점수·날짜 수정, 성공 여부 |
| DELETE | /api/Ranking/{id} | ID 기준 삭제, 성공 여부 |
| GET | /WeatherForecast | 내일부터 5일간 날짜·섭씨·화씨·설명 |

POST와 PUT은 동일한 camelCase JSON 형식을 받는다. 날짜는 ISO 8601이고 SQLite에서 입력 오프셋을 저장한다. 모델 검증 오류는 422다.

```json
{"id":999,"userId":7,"userName":"Arin","userEmail":"arin@example.com","score":30,"date":"2026-12-02T14:00:00+09:00"}
```

이 솔루션은 게임 기록·랭킹, TCP 연결 기반과 UE 계정 인증을 구현한다. 캐릭터 선택과 아이템 드랍·지급 API는 후속 범위다.

## Unreal 아이템 카탈로그

`Potfilo.Web/Data/ItemCatalog/catalog.json`에서 Unreal MCP로 가져온 데이터의 출처, 파일 목록, 검증 결과를 볼 수 있다. 원형, 기본 스탯, 접사, 드랍, 품질, 무기 동작은 각각 별도 JSON에 있다.

서버 시작 시 `ItemCatalogSeeder`가 `item-definitions.json`을 읽어 가방 크기가 유효한 원형과 허용 슬롯 중 DB에 없는 행을 `game.db`에 한 트랜잭션으로 등록한다. 게임 DB의 위치는 `GameDatabasePath`로 지정할 수 있다.

`AffixCatalogSeeder`는 `affixes.json`의 접사 정의와 효과 범위를 `affix_definitions`, `affix_definition_effects`에 등록한다. 기존 DB에서는 저장된 접사와 확정 수치를 보존하면서 정의 외래 키를 적용한다. 기존 접사 정의의 밸런스 값과 활성 상태는 유지한다.

## 검증

솔루션을 빌드한 다음 `python tests/smoke_test.py`를 실행한다. 테스트는 임시 SQLite DB와 로컬 포트를 사용해 예제 응답, Swagger, 랭킹 CRUD, 재시작 영속성, 저장 실패 롤백, 동시 TCP 연결을 검증한다.
