---
name: so-flyweight
description: 이 Unity 프로젝트에서 수치를 ScriptableObject 로 뺄지 판단하고, 뺀다면 프로젝트 형식에 맞게 작성할 때 사용. "SO 로 빼줘", "공용으로 빼자", "FlyWeight 적용하자", 또는 MonoBehaviour 에 [SerializeField] 튜닝 수치가 여러 개 쌓였을 때 트리거.
---

# ScriptableObject 플라이웨이트

## 뺄지 말지

기준은 하나다. **같은 설정을 공유하는 인스턴스가 여러 개인가.**

하나뿐이면 빼지 않는다. 간접 참조만 늘고 `AGENTS.md` 의 오버엔지니어링 금지에 걸린다.

| 뺀다 | 두지 않는다 |
|---|---|
| 튜닝 수치 (속도, 각도, 지속시간, 배율) | 씬 참조 (`Transform`, `SpriteRenderer`, 다른 컴포넌트) |
| 여러 인스턴스가 같아야 하는 값 | 인스턴스마다 달라야 하는 값 |
| 기획이 한 곳에서 돌리고 싶어할 값 | 레벨·아트가 정하는 기하 값 (길이, 크기, 위치) |
| 아트 프리셋 (스프라이트 쌍, 이펙트) | 고유 식별자 (`pickupId` 등) |

판단이 애매하면 **인스턴스 수를 세어본다.** 플레이어에 하나뿐인 모듈은 빼지 않는다.

### 실제 판정 기록

- `SwingRope` 튜닝 7개 → **뺐다**. 덩굴·밧줄·종줄이 같은 조작을 써야 하는데 인스턴스마다 박혀 있었다. `length` 는 레벨이 정하므로 컴포넌트에 남겼다.
- `Hazard` 의 damage·cooldown → **뺐다**. 2개뿐이라 효과는 작지만, 전 가시가 **에셋 1개를 공유**해 기획이 한 번에 돌린다.
- `LeverVisual` 의 스프라이트 2개 + 트윈 4개 → **뺐다**. 구역별 아트가 다르면 에셋을 여러 개 만든다.
- `SafeGroundTracker` 수치 3개 → **안 뺐다**. 플레이어에 단 하나라 공유 상대가 없었다.
- `Lever.startOn` → **안 뺐다**. 레버마다 달라야 하는 값이다.
- `EnemySO` 의 `possessSpeed`·`possessJump`·`possessedSpeedScale` → **지웠다**. 빙의 전후 값은 무조건 같아서 `moveSpeed`·`jumpPower` 하나로 쓴다. 상태별로 따로 필드를 만들지 말 것. 단 `walkSpeed` 처럼 빙의 후 시간이 지나 바뀌는 값은 다른 값이라 남긴다.

## 작성 형식

`Assets/WorkFolder/LSO/_Scripts/Enemy/Data/EnemySO.cs` 가 원형이다.

```csharp
[CreateAssetMenu(fileName = "New Hazard SO", menuName = "SO/Gimmick/Hazard", order = 0)]
public sealed class HazardSO : ScriptableObject
{
    [field: SerializeField] public float damage { get; private set; } = 1f;
    [field: SerializeField] public float cooldown { get; private set; } = .5f;
}
```

- `sealed`
- `[field: SerializeField] public ... { get; private set; }`
- **필드 이름은 소문자 시작.** (`HealthItemRuleSO.Amount` 만 예외로 남아 있다)
- `[Min(0f)]` 같은 검증 어트리뷰트는 `[field: SerializeField, Min(0f)]` 로 함께 넘긴다
- 기본값을 반드시 적는다. 에셋을 안 만들어도 의도가 읽힌다

컴포넌트 쪽 필드 이름은 **`data`** 로 통일한다 (`Enemy.cs` 가 `EnemySO` 를 `data` 로 들고 있다).

```csharp
[SerializeField] private HazardSO data;
```

`data` 에 null 체크를 하지 말 것 — `AGENTS.md` 의 방어적 null 체크 금지.

## setter 가 private 이어야 하는 이유

**SO 는 런타임에 써도 에디터에 영구히 남는다.** 플레이 종료 후에도 값이 돌아오지 않는다.

더 위험한 건 공유다. `EnemySO` 하나를 같은 종류의 적 전부가 본다. 적 하나를 느리게 하려고 SO 를 수정하면 **맵 전체의 같은 적이 느려지고 그대로 저장된다.**

그래서 **인스턴스별로 변하는 값은 SO 가 아니라 컴포넌트 필드**에 둔다.

```csharp
private float _speedScale = 1f;

public void SetSpeedScale(float scale) => _speedScale = scale;
```

## 생성 메뉴 경로

**최상위는 무조건 `SO/` 다.** 새 최상위 메뉴를 만들지 말 것 — 한때 LSO 것만 최상위를 7개 차지해서 정리한 적이 있다.

```
SO/
├── Camera/   Camera Feel
├── Enemy/    Enemy Data, Enemy Rule
├── Gimmick/  Hazard, Lever Visual, Rope
└── Item/     Health Piece
```

`Gimmick` 은 **레벨에 배치해서 플레이어와 상호작용하는 것 전부**다. 함정·지형·빙의 대상을 따로 나누지 않는다. 늪·얼음·발판·포탑도 여기 들어간다. **15개를 넘으면** 그때 `Gimmick/Trap`, `Gimmick/Terrain` 으로 쪼갠다. 미리 나누면 빈 서랍만 생긴다.

`Item` 은 먹으면 사라지고 영구 효과를 주는 것이라 배치물과 분리했다.

`menuName` 은 메뉴 경로일 뿐이고 에셋은 GUID 로 연결된다. **경로를 바꿔도 기존 에셋은 안 깨진다.**

LSO 밖 경로는 승인 없이 건드리지 않는다 — `Assets/DevLib/` 의 `Lib/...`·`SO/Pool/...`·`SO/Player Input SO`, Chaehee 의 `SO/Room Data`·`SO/Room Spawn Key`·`Scriptable Objects/RoomListSO`, `Assets/_Scripts/` 의 `Agent/Skill data`.

## 뺄 때의 절차

1. 컴포넌트에서 수치를 지우고 `[SerializeField] private XxxSO data;` 로 교체
2. 본문 참조를 `data.xxx` 로 변경
3. **인스펙터에 찍어둔 기존 값은 날아간다.** 기본값과 다르게 조정했다면 사용자에게 알리고 SO 에 다시 입력하게 할 것
4. 에셋 생성 경로(`Create > ...`)와 연결 대상을 보고할 것

## 함께 보기

- 기존 필드 정리·참조 교체·에셋 값 옮기기처럼 간단한 작업은 Claude 가 직접 한다. 새 SO 클래스 생성처럼 새 파일이 생기는 작업은 Codex 담당이다 (`AGENTS.md` 0번). 설계를 확정한 뒤 넘긴다
- 넘기기 전에 **대상 파일을 다시 읽을 것.** 다른 팀원이 바꿔놓은 걸 모르고 옛 내용으로 명세를 쓰면 작업이 한 번 되돌아온다
