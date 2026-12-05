# Xeri Serializable

Xeri Serializable은 Unity 직렬화 환경에서 일반 C# 모델을 다루기 위한 보조 컬렉션, nullable/wrapper, serializer와 값 모델을 제공합니다.

## 개요

이 모듈은 직렬화 가능한 자료구조와 값 표현, managed reference 선택 보조, serializer adapter를 한 영역에 모읍니다. 저장 위치를 읽고 쓰는 책임은 별도 저장/접근 계층과 분리합니다.

## 왜 필요한가

Unity 직렬화 규칙과 일반 C# 자료구조 사이에는 Dictionary, 다형 reference, nullable, 값 wrapper처럼 반복되는 간극이 있습니다. Serializable은 이 간극을 보조하되 파일 위치나 프로젝트 저장 workflow까지 소유하지 않습니다.

## 언제 사용하는가

- Unity에 저장 가능한 Dictionary/Ordered Collection이 필요할 때
- `SerializeReference` 타입 선택과 authoring을 편하게 만들 때
- 객체↔JSON/XML 문자열 변환을 저장 위치에서 분리할 때
- Base 값과 Modifier가 합성된 최종 값을 관리할 때

문제에 따라 [Collections](../../Documentation~/modules/serialization/collections.md), [Serializer](../../Documentation~/modules/serialization/serializer.md), [Value](../../Documentation~/modules/serialization/value.md), [Managed Reference](../../Documentation~/modules/serialization/managed-reference.md)에서 시작합니다.

## 어디서 시작하는가

- 여러 효과가 하나의 값을 합성하면 [MValue 사용 가이드](../../Documentation~/guides/serialization/use-mvalue.md)
- 목록을 바꾸지 않고 Modifier를 교체·추가·제외한 값을 계산해 보려면 [계산만 해 보기](../../Documentation~/modules/serialization/value.md#계산만-해-보기)
- Unity에 저장할 Collection이면 [Serializable Collections](../../Documentation~/modules/serialization/collections.md)
- Inspector에서 컬렉션 행을 직접 편집하려면 [Collection Editor 가이드](../../Documentation~/guides/serialization/edit-collections-in-inspector.md)
- JSON/XML 변환이면 [Serializer](../../Documentation~/modules/serialization/serializer.md)
- 다형 `SerializeReference` authoring이면 [Managed Reference](../../Documentation~/modules/serialization/managed-reference.md)

저장 위치나 외부 데이터 접근은 Serializable의 책임이 아니며 별도 저장/접근 계층에서 조립합니다.

## 책임 범위

### 담당하는 것

- `XDictionary`, `XHashSet`, queue/stack과 ordered/priority collection
- `XNullable`, `XType`, `SerializeReferenceWrapper` 같은 직렬화 보조 타입
- `ISerializer`, `UnityJsonSerializer`, `XeriXmlSerializer`
- `XVec`의 Unity·XML 직렬화와, Newtonsoft.Json 3.0.0 이상 설치 시 자동 활성화되는 `[JsonProperty]` 필드명 어트리뷰트
- `Value`, `MValue`, `RangeValue`와 modifier 기반 값 모델
- Key·Order를 가진 수정자 목록 `ModifierChain`과 목록에 값을 적용하는 `Apply`
- managed reference와 일부 inspector/editor 보조 구현

### 담당하지 않는 것

- 파일·Addressables 등 저장 위치 접근
- 특정 게임 도메인의 save/load workflow
- 모든 C# 타입을 Unity가 자동 직렬화할 수 있게 만드는 범용 대체 serializer

## 핵심 개념

| 개념 | 설명 |
|---|---|
| Serializable Collection | Unity 직렬화에 맞춘 collection 표현 |
| Serializer | 객체와 문자열/직렬화 표현 사이의 변환 계약 |
| Value Model | 읽기/쓰기 값과 modifier를 조합하는 Runtime 값 표현 |

## 관련 문서

- [Serializable Value와 Modifier](../../Documentation~/modules/serialization/value.md)
- [Serializable Collections](../../Documentation~/modules/serialization/collections.md)
- [Serializer](../../Documentation~/modules/serialization/serializer.md)
- [Managed Reference와 SerializeReference Picker](../../Documentation~/modules/serialization/managed-reference.md)
- [확장 계약](../../Documentation~/concepts/extension-contracts.md)
