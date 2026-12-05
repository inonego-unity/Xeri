# Singleton과 슬롯

Xeri Singleton은 하나의 전역 인스턴스만 강제하는 구조가 아니라, 이름이 붙은 여러 인스턴스를 등록하고 `Current`(기본 슬롯)와 `Named`(이름 슬롯)로 가져오는 Registry 기반 구조입니다.

## 왜 필요한가

전역 static 하나만 두면 테스트·미리보기·서브시스템별 인스턴스를 동시에 유지하기 어렵습니다. 슬롯 Registry는 여러 인스턴스를 이름으로 보관해 전역 접근 편의성과 다중 인스턴스를 함께 사용할 수 있게 합니다.

## 언제 사용하는가

- 기본 Runtime과 Preview/Test Runtime을 동시에 등록해야 할 때
- 이름으로 직접 접근하는 `Named`와 기본 대상을 가리키는 `Current`를 함께 제공하고 싶을 때

의존성을 생성자 주입으로 충분히 전달할 수 있는 로컬 객체에는 Singleton을 추가하지 않는 편이 좋습니다.

## 기본 사용

```csharp
SampleService.Register(new SampleService());
SampleService.Register("PREVIEW", new SampleService());

SampleService current = SampleService.Current;          // 기본 슬롯
SampleService preview = SampleService.Named["PREVIEW"]; // 이름 슬롯
```

## 핵심 구조

```text
InstanceRegistry<T>
├─ DEFAULT_SLOT → Current
└─ Named[slot]
```

`Singleton<T>`는 타입별 `InstanceRegistry<T>`를 정적 보유하고 등록·조회 API를 노출합니다.

## 등록

- `Register(instance)`, `Register(slot, instance)`: 등록합니다. 같은 슬롯의 기존 값은 교체합니다.
- `TryRegister()`: 다른 인스턴스가 이미 있으면 기존 값을 유지하고 false를 반환합니다.
- `Unregister(instance)`: 이 인스턴스를 모든 슬롯에서 해제합니다.
- `Unregister(slot)`: 그 슬롯을 비웁니다.
- `Clear()`: 모든 슬롯을 비웁니다. 주로 테스트에서 씁니다.
- null과 파괴된 Unity 객체는 등록할 수 없습니다.

파괴된 Unity 객체는 **없는 것으로 봅니다.** `Current`와 `Named[slot]`은 예외를 던지고 `TryCurrent()`, `Named.TryGet()`, `Named.Has()`는 false를 반환합니다. 조회는 저장소를 바꾸지 않으며, 그 슬롯은 `TryRegister()`가 빈자리로 취급합니다.

## 잠깐 바꾸기

기존 코드가 읽는 `Current`를 잠깐 다른 인스턴스로 바꾸려면 기본 슬롯을 다시 등록하고 되돌립니다. 바꾼 동안에는 모든 코드가 새 인스턴스를 봅니다.

```csharp
bool hasPrevious = MyService.TryCurrent(out MyService previous);
MyService.Register(preview);

try
{
    system.Play();   // system 안의 MyService.Current는 preview
}
finally
{
    if (hasPrevious)
    {
        MyService.Register(previous);
    }
    else
    {
        MyService.Unregister(MyService.DEFAULT_SLOT);
    }
}
```

## 스레드와 Play 경계

- `InstanceRegistry<T>`의 저장소 접근은 잠금으로 동기화합니다. 조회 직후 다른 스레드가 바꿀 수 있습니다.
- **`MonoSingleton<T>`의 등록·조회·파괴는 Unity 메인 스레드에서만 사용합니다.**
- 코드 재로드를 끈 Editor에서는 Play에 들어가거나 나올 때 `Singleton<T>`·`MonoSingleton<T>`의 등록을 비웁니다(`[AutoStaticsCleanup]`). Editor 도구가 Play 밖에서 등록한 값도 함께 비워집니다. Play 시작 중의 등록은 비운 뒤에 실행되어 남습니다. 직접 만든 `InstanceRegistry<T>`는 비우지 않으며, 필요하면 그 `static` 필드에 같은 어트리뷰트를 붙이고, 필드를 선언한 클래스를 `partial`로 만듭니다.

## MonoSingleton

- `OnDestroy()`에서 모든 슬롯을 해제합니다. 재정의하면 `base.OnDestroy()`를 호출합니다.
- `OnDestroy()`가 호출되지 않는 파괴(활성화된 적 없는 객체 등)는 참조가 남지만 조회에서는 없는 것으로 봅니다.
- `TryRegisterOrDestroy()`가 실패하면 **미등록 중복 컴포넌트만** 파괴합니다. GameObject와 다른 컴포넌트는 유지하며, GameObject의 종료는 만든 쪽이 담당합니다.
- 이미 다른 슬롯에 등록된 인스턴스는 파괴하지 않고 false를 반환합니다.

## 제약과 주의사항

- null 슬롯 이름은 허용하지 않습니다. 기본 슬롯은 `DEFAULT_SLOT`을 사용합니다.
- `Current`는 기본 슬롯이 비어 있으면 예외를 던집니다. 선택적인 환경에서는 `TryCurrent()`를 사용합니다.

`AudioManager` 같은 Xeri Runtime 서비스는 이 슬롯 패턴으로 기본 인스턴스와 이름 있는 인스턴스를 구분합니다.

## 관련 문서

- [Xeri Core](../../../Runtime/Core/README.md)
