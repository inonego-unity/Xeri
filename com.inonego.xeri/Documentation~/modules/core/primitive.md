# Core Primitive

Xeri Primitive는 Unity 환경에서 여러 Runtime 시스템이 공유하는 수치·범위·접근자 기반 값 계약을 제공합니다.

## 왜 필요한가

RangeValue처럼 값 타입을 제네릭으로 다루는 시스템은 범위 표현과 값 접근 계약을 공유해야 합니다. Primitive는 직렬화 가능한 범위 표현, 값 getter/setter 계약, 유한성 판정을 제공합니다.

제네릭 산술은 Primitive에 별도 계약을 두지 않고 `System.Numerics.INumber<T>`를 직접 사용합니다.

## 언제 사용하는가

- `Min ≤ Max` 불변 조건을 가진 직렬화 가능한 범위를 보관할 때
- 값 getter/setter 계약을 여러 시스템에서 공통으로 사용해야 할 때
- float·double·Unity 벡터 값이 유한한지 판정해야 할 때

일반 프로젝트 코드에서 단순 `float` 계산만 하는 경우에는 Primitive 타입을 억지로 감쌀 필요가 없습니다.

## 기본 사용

```csharp
var range = new Range<float>(0f, 1f);
float clamped = range.Clamp(1.5f); // 1.0
```

## Range

`Range<T>`는 `Min ≤ Max` 불변 조건을 강제하는 직렬화 가능한 값 타입입니다.

- `Clamp(value)`
- `Includes(value)`
- `Encloses(other)`
- `Begin` / `End`는 `Min` / `Max`의 도메인 별칭

잘못된 Min/Max 순서는 생성자와 setter에서 즉시 거부합니다.
## 사용 경계

Primitive는 도메인 상태를 소유하지 않습니다. `RangeValue`가 공통 Range 계약을 사용하는 식으로 상위 시스템의 기반 타입으로 사용합니다.

새 도메인 타입이 생성·종료 책임이나 정책을 갖기 시작하면 Primitive에 넣지 않습니다.

## 관련 문서

- [Serializable Value와 Modifier](../serialization/value.md)
- [Xeri Core](../../../Runtime/Core/README.md)
