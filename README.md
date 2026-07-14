# JPNGame

드라이브를 하며 만나는 시설에서 일본어 조사(助詞) 빈칸 채우기 퍼즐을 풀어 자원을 얻는 Unity 2D 학습형 게임입니다.

## 개요

플레이어는 차를 타고 이동하며(배경이 좌측으로 흐르는 사이드뷰), 일정 주기마다 화면 오른쪽에서 다가오는 편의시설(주유소 / 편의점 / 레스토랑 / 은행)과 접촉합니다. 시설에 진입하면 그 시설 상황에 맞는 일본어 문장이 제시되고, 문장 중간의 빈칸에 손패의 조사 카드(は, が, を, に, で, へ, と, の, も)를 드래그&드롭해서 채워야 합니다.

정답을 맞히면 다음 문장으로 넘어가고, 오답이면 체력이 깎이며 카메라 흔들림 연출이 발생합니다. 한 대화(문장 묶음)를 모두 끝내면 정답률에 비례한 보상이 해당 시설 종류에 맞는 자원(기름/음식/물/돈)으로 지급됩니다. 자원 상태(기름 부족, 배고픔 등)에 따라 다음에 등장할 시설 종류가 결정되는 구조입니다.

## 기술 스택

- **엔진**: Unity **2022.3.62f2** (2D, Built-in Render Pipeline)
- **언어**: C# (MonoBehaviour / ScriptableObject 기반)
- **주요 패키지**
  - `com.unity.feature.2d` 2.0.1
  - `com.unity.textmeshpro` 3.0.7 (일본어/한국어 폰트 SDF, 후리가나 표기)
  - `com.unity.splines` 2.8.2 (손패 카드의 곡선 배치)
  - `com.unity.shadergraph` 14.0.12, `com.unity.timeline`, `com.unity.ugui`
- **서드파티**: DOTween (`Assets/Plugins/Demigiant`) — 카드/문장/시설 이동 및 연출 전반
- **빌드 타깃**: Windows 스탠드얼론 (1920x1080 기본 해상도, `BUILD/JPNGame.exe` 산출물 존재)

## 주요 기능 / 시스템

### 게임 루프 & 자원 (`Script/Core`, `Script/Data`)
- `GameManager` — 싱글톤. 시설 스폰 타이머, 플레이어 이동 연출, 퍼즐 세션 시작/종료, 보상 정산을 총괄
- `Resources` — 기름/돈/음식/물/체력 5종 자원을 관리하고, 값 변경 시 `Action<int>` 이벤트로 UI에 통지
- `SpawnConfig` (ScriptableObject) — 스폰 주기·오차, 플레이어 이동 속도, 자원 임계 비율, 문제당 기본 보상량 등 밸런싱 데이터를 에셋으로 분리
- **자원 기반 적응형 스폰**: 기름이 임계치 미만이면 주유소, 음식/물 부족이면 편의점, 돈 부족이면 은행이 우선 등장. 모두 충분하면 랜덤

### 조사 퍼즐 (`Script/Puzzle`)
- `PuzzleData` (문장 1개 = `SentenceSegment` 리스트, 각 세그먼트는 일반 텍스트 또는 빈칸 슬롯)
- `DialogueData` (문장 여러 개 = 하나의 대화 세션), `PuzzleDatabase` (시설 타입별 대화 세트 → 랜덤 선택)
- `PuzzleManager` — 문장을 큐로 관리하며 순차 출제, 슬롯 정답/오답 집계, 마지막에 `OnDialogueSequenceComplete(총 문제수, 실수 횟수)` 호출
- `Card` / `Hand` — 드래그&드롭 카드. Spline을 따라 부채꼴로 정렬되고, 호버 시 떠오르는 애니메이션, 대기 시 둥둥 뜨는 idle 트윈
- **정답 보장 손패**: `Hand.GenerateNewHand(guaranteedParticles)`가 해당 문장의 정답 조사를 반드시 포함시킨 뒤 나머지를 랜덤 조사로 채우고 셔플
- `PuzzleSlot` — 드롭된 카드의 조사와 정답을 비교. 정답이면 슬롯에 고정, 오답이면 `TakeDamage` 유발
- `TextChunk` — 본문 / 후리가나 / 한국어 해석 3단 텍스트 표시

### 스토리 & 대화 (`Script/Dialogue`)
- `StoryData` / `StoryDatabase` — 시설 타입 + 상황 태그(`Intro_LackOil`, `Intro_Hungry` 등)별 대사 시퀀스
- 시설 진입 전 **인트로 대사**, 퍼즐 클리어 후 **아웃트로 대사**를 각각 재생 (`DialogueUI.StartDialogue(대사배열, 콜백)`)
- 대사 한 줄은 화자 이름 / 본문 / 화자 스프라이트로 구성

### UI & 연출 (`Script/UI`)
- `UIManager` — 시설 진입 프롬프트(Yes/No), 시설별 패널, 시설 진입/퇴장 연출(플레이어 이미지·직원·내부 배경이 화면 밖에서 슬라이드 인), 피격 흔들림
- `ResourceUI` — 자원 이벤트 구독형 게이지/수치 표시
- `MovingBackGround` — 무한 스크롤 배경
- `ProTextAnimator` — TextMeshPro 문자 단위 애니메이터(타입라이터/슬라이드/이징 옵션 등, 1200줄 규모의 자체 구현)
- `AnimationConfig` — 모든 트윈의 지속시간·이징 값을 static 상수로 중앙 관리

### 에디터 툴 (`Script/Editor`)
- `Tools > Puzzle Importer` — `Data/PuzzleID.txt` CSV(`DialogueID, FacilityType, SentenceIndex, SegmentIndex, Text, IsSlot, Furigana, Translation`)를 읽어 `PuzzleData` / `DialogueData` 에셋을 자동 생성
- `Tools > Story Importer` — `Data/Intro_StoryData.txt`, `Data/Outro_StoryData.txt` CSV를 읽어 `StoryData` 에셋 생성

## 프로젝트 구조

```
JPNGame/
├─ Assets/
│  ├─ Scenes/SampleScene.unity      # 유일한 플레이 씬
│  ├─ Script/
│  │  ├─ Core/                      # GameManager, SpawnConfig, SoundManager, AnimationConfig
│  │  ├─ Data/Resources.cs          # 자원/체력 모델 + 변경 이벤트
│  │  ├─ Facility/                  # FacilityType enum, Facilities(좌측 이동), FacilityBuilder
│  │  ├─ Puzzle/
│  │  │  ├─ Data/                   # PuzzleData, DialogueData, PuzzleDatabase
│  │  │  ├─ GamePlay/               # Card, Hand, PuzzleSlot, TextChunk
│  │  │  └─ Manager/PuzzleManager.cs
│  │  ├─ Dialogue/                  # StoryData, StoryDatabase, DialogueUI
│  │  ├─ UI/                        # UIManager, ResourceUI, MovingBackGround, ProTextAnimator
│  │  └─ Editor/                    # PuzzleImporter, StoryImporter (CSV → ScriptableObject)
│  ├─ Data/
│  │  ├─ PuzzleID.txt               # 퍼즐(조사 문장) 원본 CSV
│  │  ├─ Intro_StoryData.txt        # 시설 진입 대사 CSV
│  │  ├─ Outro_StoryData.txt        # 시설 이용 후 대사 CSV
│  │  ├─ Puzzles/                   # 임포터가 생성한 시설별 퍼즐 에셋
│  │  ├─ SCObj/                     # Intro/Outro StoryDatabase 에셋
│  │  ├─ PP/                        # 프리팹 (Card, PuzzleSlot, TextChunk, Dialogue, Facilities 등)
│  │  ├─ Font/                      # 일본어(WafuPop) / 한국어 TMP SDF 폰트
│  │  └─ Image/
│  ├─ Plugins/Demigiant/            # DOTween
│  └─ TextMesh Pro/
├─ Packages/manifest.json
├─ ProjectSettings/                 # ProjectVersion.txt: 2022.3.62f2
├─ BUILD/JPNGame.exe                # 빌드된 Windows 실행 파일
└─ JPNGame.sln
```

## 실행 방법

### 빌드된 게임 실행
```
BUILD/JPNGame.exe
```

### 에디터에서 실행
1. Unity Hub에서 **Unity 2022.3.62f2** 를 설치합니다.
2. `JPNGame` 폴더를 프로젝트로 열면 `Packages/manifest.json` 기준으로 패키지가 자동 복원됩니다.
3. `Assets/Scenes/SampleScene.unity` 를 열고 Play 버튼을 누릅니다.
   - `GameManager` 인스펙터에 `SpawnConfig`, `PuzzleDatabase`, `Intro/Outro StoryDatabase`, `PuzzleManager`, 시설 프리팹 목록이 할당되어 있어야 합니다 (미할당 시 에러 로그 출력).

### 퍼즐/대사 데이터 추가
1. `Assets/Data/PuzzleID.txt` (또는 `Intro_StoryData.txt` / `Outro_StoryData.txt`)에 CSV 행을 추가합니다.
2. Unity 메뉴에서 `Tools > Puzzle Importer` 또는 `Tools > Story Importer` 를 열고 임포트를 실행하면 ScriptableObject 에셋이 갱신/생성됩니다.

### 빌드
`File > Build Settings` → Windows 플랫폼 → Build (기본 해상도 1920x1080).

## 개발 현황

- git 히스토리는 `Initial commit` 단일 커밋으로, 기존 작업물을 일괄 커밋한 스냅샷 상태입니다.
- 핵심 루프(시설 스폰 → 인트로 대사 → 조사 퍼즐 → 보상 정산 → 아웃트로 대사)는 코드상 완결되어 있고, Windows 빌드 산출물도 존재합니다.
- 콘텐츠 분량은 시설 4종 × 대화 1세트(문장 2~3개) 수준으로 프로토타입 단계입니다.
- 미구현/TODO
  - 체력 0 시 게임 오버 처리 (`Resources.UseHealth`에 `TODO: 게임 오버` 주석만 존재)
  - `FacilityBuilder`의 시설 건설 자원 소모 로직 (`TODO` 주석)
  - `DialogueData.perfectBonusMultiplier`(퍼펙트 보너스 배율)는 정의되어 있으나 보상 계산에 아직 반영되지 않음
- 일부 소스 파일(`Resources.cs`, `PuzzleSlot.cs`, `FacilityBuilder.cs` 등)의 한글 주석이 인코딩 깨짐 상태로 저장되어 있어 정리가 필요합니다.
