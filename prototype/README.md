# 「소를 찾아서」 시제품 (Unity)

`시제품기획서_1-4-8장.md`의 시제품입니다. 지금은 **1장(심우)**만 들어 있습니다. 4장과 8장은 같은 구조로 이어서 추가합니다.

## 폴더 구조

| 경로 | 내용 |
| :-- | :-- |
| `Assets/Scripts/Core/` | 게임 규칙(순수 C#). Unity에 의존하지 않음(`noEngineReferences`) |
| `Assets/Scripts/Prototype/` | Unity 화면·터치·진동·소리·진행자 설정 화면 |
| `CoreBuild/` | Core를 Unity 밖에서 Unity와 같은 조건(netstandard2.1, C# 9)으로 빌드하는 파일 |
| `CoreTests/` | Core 자동 테스트(xUnit) |

## Unity에서 여는 법

1. Unity Hub에서 **Add → Add project from disk**로 이 `prototype` 폴더를 고릅니다. 처음 열 때 Unity가 `ProjectSettings`, `Packages` 등을 만듭니다.
   - 권장 버전: Unity 6 LTS (추정, 이 버전으로 실행해 보지는 않았습니다)
2. **Edit → Project Settings → Player → Active Input Handling**을 **Both** 또는 **Input Manager (Old)**로 바꿉니다. 이 시제품은 예전 입력 방식(`Input`)을 씁니다.
3. 아무 빈 장면에서 **Play**를 누르면 1장이 시작됩니다. 장면에 따로 무엇을 놓을 필요는 없습니다(코드가 전부 만듭니다).
4. 처음 연 뒤 Unity가 만든 `.meta` 파일과 `ProjectSettings/`, `Packages/`는 커밋해 둡니다.

## 조작

| 누구 | 조작 | 결과 |
| :-- | :-- | :-- |
| 플레이어 | 좌우 스와이프(에디터에서는 마우스 끌기) | 풍경이 넘어가고 기력이 1 줄어듦 |
| 플레이어 | 기력 0 이후 손대지 않고 기다리기 | 대기 시간이 지나면 매미 소리 + 약한 진동, 1장 성공 |
| 진행자 | 세 손가락으로 동시에 탭(에디터에서는 F1) | 설정 화면 열기. 열려 있는 동안 시간과 입력이 멈춤 |

설정 화면에서 바꿀 수 있는 값: 기력 총량, 대기 시간, A/B안, B안 안내까지 깨는 횟수, 기력 0 이후 스와이프 반응, 존재 진동 간격·세기, 대기 진행 표시.

## 로그

- 앱이 내려갈 때, 종료할 때, 설정 화면의 **로그 내보내기**를 누를 때 CSV로 저장됩니다.
- 위치: `Application.persistentDataPath/oxsearch_log_<시작시각>.csv`
- 열: `time,chapter,event,detail` (time은 장 시작 후 초, 앱이 내려가 있던 시간은 빠짐)

## 검증 상태

| 항목 | 상태 | 근거 |
| :-- | :-- | :-- |
| Core 규칙 (1장) | 확인됨 | `dotnet test CoreTests` 21개 통과 |
| Core가 Unity 조건에서 컴파일되는지 | 확인됨 | `dotnet build CoreBuild` (netstandard2.1, C# 9, 경고를 오류로) 경고·오류 0 |
| Unity 쪽 스크립트 | 문법만 확인 | Unity API 모양만 흉내 낸 임시 대역과 함께 컴파일해 오타·문법 오류 0 (에디터, 안드로이드, iOS 조건 각각). 실제 Unity API와 맞는지는 확인 불가 |
| Unity에서 실제 실행, 휴대폰 빌드 | 확인 불가 | 작성 환경에 Unity가 없음 |

Core 테스트 실행:

```bash
dotnet test prototype/CoreTests
```

## 알려진 한계 (시험 전에 처리)

1. **iOS 진동 세기**: Unity 기본 기능으로는 세기 조절이 안 되어 iOS에서는 모든 진동이 같은 기본 진동으로 납니다. 시험 전에 Core Haptics를 쓰는 플러그인(예: Nice Vibrations/Feel, RichHaptic)으로 `Haptics.Play`를 바꿔야 합니다.
2. **안드로이드 진동**: `VibrationEffect`로 세기를 조절합니다(안드로이드 8 이상). 실패하면 기본 진동으로 대신합니다.
3. **한글 글자**: Unity 기본 글꼴을 쓰므로 기기에 따라 한글이 안 보일 수 있습니다(추정). 안 보이면 한글 글꼴 파일을 넣고 `ProceduralArt.LoadBuiltinFont`를 바꿉니다.
4. **원 테두리 셰이더**: `Sprites/Default`를 찾고, 없으면 URP 2D 셰이더를 씁니다. 둘 다 없으면 테두리가 안 보입니다.
5. **그림과 소리**: 모두 코드로 만든 임시 자료입니다(회색 상자 수준, 매미 소리는 합성음).
6. 세 손가락 탭의 첫 손가락은 1장에서 "화면을 건드림"으로 기록됩니다(진행자 조작만 해당).
