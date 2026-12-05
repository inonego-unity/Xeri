/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : Value.cs
수정일 : 2026-12-09

# 설명
단일 값을 관리하며 변경 이벤트를 발행하는 제네릭 클래스.
ProcessBase 오버라이드로 값 전처리를 확장할 수 있다.
IDeepCloneable로 같은 구체 타입 사이의 상태를 복제한다.

# 특이사항, 제약사항
CloneFrom은 상태 복사이며 상태 전이가 아니므로 ProcessBase를 거치지 않고 외부 이벤트를 발행하지 않는다.
invokeEvent: false 변경과 같이 내부 동기화(OnBaseApplied)는 수행한다.
CloneFrom은 같은 구체 타입의 source만 받는다.
모든 파생 타입은 상태가 없어도 @new를 재정의해 자기 타입을 만든다. 재정의하지 않으면 Clone이 타입 불일치로 실패한다.
상태를 추가한 파생 타입은 CloneState도 재정의한다.
OnBaseChange는 구독자를 하나씩 통지해 한 구독자가 던져도 나머지에게 알린 뒤 예외를 전달한다(하나면 원래 예외, 둘 이상이면 AggregateException).
OnBaseApplied에서 실패가 나도 OnBaseChange를 통지한 뒤 전달한다.
========================================================================= BLOCK_HEADER_END */

using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;

namespace inonego.Xeri.Serializable
{
    using Primitive; // inonego.Xeri.Primitive

    // ============================================================
    /// <summary>
    /// 값을 관리하는 클래스.
    /// </summary>
    // ============================================================
    [Serializable]
    public class Value<T> : IValue<T>, IDeepCloneable<Value<T>>
    {

    #region 필드

        protected static readonly EqualityComparer<T> comparer = EqualityComparer<T>.Default;

        // ------------------------------------------------------------
        /// <summary>
        /// 현재 값.
        /// </summary>
        // ------------------------------------------------------------
        [SerializeField]
        protected T @base;

        // ------------------------------------------------------------
        /// <summary>
        /// 현재 값. 설정은 Set을 통해 이루어진다.
        /// </summary>
        // ------------------------------------------------------------
        public T Base
        {
            get => @base;
            set => Set(value);
        }

    #endregion

    #region 이벤트

        // ------------------------------------------------------------
        /// <summary>
        /// 값이 변경될 때 발생하는 이벤트.
        /// </summary>
        // ------------------------------------------------------------
        [field: NonSerialized]
        public event ValueChangeEventHandler<T> OnBaseChange = null;

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> Base의 실제 변경을 내부 의존 객체 및 Editor 관찰자에 전달한다.
        /// <br/> invokeEvent는 외부 이벤트 발행 요청 여부이며 발행 완료 여부는 아니다.
        /// <br/> invokeEvent가 false여도 내부 상태 동기화를 위해 호출된다.
        /// </summary>
        // ----------------------------------------------------------------------
        [field: NonSerialized]
        internal event Action<T, T, bool> OnBaseApplied;

        // ------------------------------------------------------------
        /// <summary>
        /// 이미 확정된 Base 변경을 변경 당시 값으로 통지한다.
        /// </summary>
        // ------------------------------------------------------------
        protected void RaiseBaseChange(T previous, T current)
        {
            var failures = new ExceptionBuffer();

            RaiseBaseChange(previous, current, ref failures);

            failures.ThrowWhenAny("Base 변경 이벤트 구독자 여러 개가 실패했습니다.");
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> 이미 확정된 Base 변경을 구독자마다 통지하고 실패는 failures에 모은다.
        /// <br/> 한 구독자가 실패해도 나머지 구독자는 통지를 받는다.
        /// </summary>
        // ----------------------------------------------------------------------
        private protected void RaiseBaseChange(T previous, T current, ref ExceptionBuffer failures)
        {
            OnBaseChange.InvokeEach(this, new ValueChangeEventArgs<T>(previous, current), static (handler, sender, args) => handler(sender, args), ref failures);
        }

    #endregion

    #region 생성자

        // ------------------------------------------------------------
        /// <summary>
        /// 기본값을 보관한다.
        /// </summary>
        // ------------------------------------------------------------
        public Value() : this(default)
        {
            // NONE
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 초기값을 저장한다. 파생 타입의 초기 정규화는 초기화 완료 후 수행한다.
        /// </summary>
        // ------------------------------------------------------------
        public Value(T value)
        {
            @base = value;
        }

    #endregion

    #region 복제

        // ------------------------------------------------------------
        /// <summary>
        /// <br/> 복제에 사용할 같은 구체 타입의 빈 인스턴스를 만든다.
        /// <br/> 모든 파생 타입은 자기 타입을 만들도록 재정의한다.
        /// </summary>
        // ------------------------------------------------------------
        public virtual Value<T> @new() => new Value<T>();

        // ------------------------------------------------------------
        /// <summary>
        /// <br/> source의 상태를 외부 이벤트 없이 복사한다.
        /// <br/> 같은 구체 타입만 받으며 자기 자신이면 아무 일도 하지 않는다.
        /// </summary>
        // ------------------------------------------------------------
        public void CloneFrom(Value<T> source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (source.GetType() != GetType())
            {
                throw new ArgumentException
                (
                    $"같은 구체 타입에서만 복제할 수 있습니다. ({source.GetType().Name} → {GetType().Name}) 파생 타입이 @new를 재정의했는지 확인하세요.",
                    nameof(source)
                );
            }

            if (ReferenceEquals(source, this)) return;

            CloneState(source);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 타입 검사를 마친 source의 상태를 복사한다.
        /// </summary>
        // ------------------------------------------------------------
        protected virtual void CloneState(Value<T> source)
        {
            var (prev, next) = (@base, source.@base);

            if (comparer.Equals(prev, next)) return;

            @base = next;
            OnBaseApplied?.Invoke(prev, next, false);
        }

    #endregion

    #region 값 설정

        // ----------------------------------------------------------------------
        /// <summary>
        /// 값을 설정한다. invokeEvent 가 false 이면 이벤트를 발행하지 않는다.
        /// </summary>
        // ----------------------------------------------------------------------
        public virtual void Set(T value, bool invokeEvent = true)
        {
            var (prev, next) = (@base, value);

            ProcessBase(prev, ref next);

            if (comparer.Equals(prev, next)) return;

            @base = next;

            var failures = new ExceptionBuffer();

            // 내부 연동(RangeValue의 Base 제한 등)에서 구독자가 실패해도 이 값의 변경은 통지한다.
            OnBaseApplied.InvokeEach(prev, next, invokeEvent, ref failures);

            if (invokeEvent)
            {
                RaiseBaseChange(prev, next, ref failures);
            }

            failures.ThrowWhenAny("Base 변경 이벤트 구독자 여러 개가 실패했습니다.");
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 값을 설정하기 전에 처리하는 훅. 서브클래스에서 오버라이드한다.
        /// </summary>
        // ------------------------------------------------------------
        protected virtual void ProcessBase(in T prev, ref T next)
        {
            // NONE
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// 파생 타입이 준비된 뒤 초기값을 정규화한다. 외부 이벤트는 발생시키지 않는다.
        /// </summary>
        // ----------------------------------------------------------------------
        protected void InitializeBase(T value)
        {
            ProcessBase(default, ref value);
            @base = value;
        }

    #endregion

    #region 직렬화 변경 확정

        // ------------------------------------------------------------
        /// <summary>
        /// 직렬화로 적용된 Base와 이전 상태를 비교해 변경을 통지한다.
        /// </summary>
        // ------------------------------------------------------------
        internal void FinalizeSerializedChange(T previous)
        {
            if (!comparer.Equals(previous, Base))
            {
                RaiseBaseChange(previous, Base);
            }
        }

        // --------------------------------------------------------------------------------
        /// <summary>
        /// 직렬화로 이미 변경된 상태를 고정된 값 스냅샷으로 통지하고 실패는 failures에 모은다.
        /// </summary>
        // --------------------------------------------------------------------------------
        internal void RaiseSerializedChange(T previous, T current, ref ExceptionBuffer failures)
        {
            if (!comparer.Equals(previous, current))
            {
                RaiseBaseChange(previous, current, ref failures);
            }
        }

    #endregion

    #region 암시적 변환

        // ------------------------------------------------------------
        /// <summary>
        /// Value&lt;T&gt;에서 T로의 암시적 변환.
        /// </summary>
        // ------------------------------------------------------------
        public static implicit operator T(Value<T> wrapper)
        {
            return wrapper != null ? wrapper.@base : default;
        }

    #endregion

    #region Object 오버라이드

        // ------------------------------------------------------------
        /// <summary>
        /// 같은 구체 타입의 값 또는 T 값과 Base를 비교한다.
        /// </summary>
        // ------------------------------------------------------------
        public override bool Equals(object obj)
        {
            if (obj is Value<T> other && other.GetType() == GetType())
                return comparer.Equals(@base, other.@base);
            if (obj is T directValue)
                return comparer.Equals(@base, directValue);
            return false;
        }

        // ------------------------------------------------------------
        /// <summary>
        /// Base의 해시 코드를 반환한다.
        /// </summary>
        // ------------------------------------------------------------
        public override int GetHashCode() => comparer.GetHashCode(@base);

        // ------------------------------------------------------------
        /// <summary>
        /// Base를 문자열로 표현한다.
        /// </summary>
        // ------------------------------------------------------------
        public override string ToString() => @base != null ? @base.ToString() : string.Empty;

    #endregion

    }
}
