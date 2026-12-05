/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : InstanceRegistry.cs
수정일 : 2026-12-09

# 설명
"이름표가 붙은 여러 인스턴스"를 보관하는 레지스트리.
- Register("SLOT", instance) 로 이름을 붙여 등록한다.
- TryRegister("SLOT", instance) 는 다른 인스턴스가 있으면 덮어쓰지 않는다.
- Current 는 기본 슬롯, Named["SLOT"] 은 이름 슬롯의 인스턴스를 가져온다.

# 특이사항, 제약사항
null 과 파괴된 Unity 객체는 등록할 수 없고, 파괴된 Unity 객체는 조회에서 없는 것으로 본다.
조회는 저장소를 바꾸지 않는다. 저장소 접근은 잠금으로 동기화한다.
Unity 객체를 담는 레지스트리는 메인 스레드에서만 사용한다.
========================================================================= BLOCK_HEADER_END */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;

namespace inonego.Xeri
{
    // ======================================================================
    /// <summary>
    /// <br/> 이름 기반 인스턴스 레지스트리.
    /// <br/> Register / TryRegister / Unregister / Current / Named /
    /// <br/> Clear 를 제공한다.
    /// </summary>
    // ======================================================================
    public class InstanceRegistry<T>
    where T : class
    {

    #region 내부 데이터

        // ============================================================
        /// <summary>
        /// 이름으로 슬롯에 접근하는 도우미.
        /// </summary>
        // ============================================================
        public class NamedAccessor
        {
            private readonly InstanceRegistry<T> owner;

            protected internal NamedAccessor(InstanceRegistry<T> owner)
            {
                this.owner = owner;
            }

            // ------------------------------------------------------------
            /// <summary>
            /// 지정한 슬롯의 인스턴스를 반환한다. 없으면 예외.
            /// </summary>
            // ------------------------------------------------------------
            public T this[string slot]
            {
                get
                {
                    if (!TryGet(slot, out var instance))
                    {
                        throw new KeyNotFoundException($"슬롯 '{slot}'가 등록되지 않았습니다.");
                    }

                    return instance;
                }
            }

            // ------------------------------------------------------------
            /// <summary>
            /// 지정한 슬롯의 인스턴스를 가져온다. 없으면 false.
            /// </summary>
            // ------------------------------------------------------------
            public bool TryGet(string slot, out T instance)
            {
                ArgumentNullException.ThrowIfNull(slot);
                return owner.TryGet(slot, out instance);
            }

            // ------------------------------------------------------------
            /// <summary>
            /// 지정한 슬롯에 인스턴스가 있는지 확인한다.
            /// </summary>
            // ------------------------------------------------------------
            public bool Has(string slot)
            {
                return TryGet(slot, out _);
            }
        }

    #endregion

    #region 필드

        // ------------------------------------------------------------
        /// <summary>
        /// 기본 슬롯 이름.
        /// </summary>
        // ------------------------------------------------------------
        public const string DEFAULT_SLOT = "";

        private readonly Dictionary<string, T> instances = new();
        private readonly Lock gate = new();
        private readonly List<string> removeBuffer = new();

        // ------------------------------------------------------------
        /// <summary>
        /// 기본 슬롯의 인스턴스. 없으면 예외.
        /// </summary>
        // ------------------------------------------------------------
        public T Current
        {
            get
            {
                if (!TryGet(DEFAULT_SLOT, out var instance))
                {
                    throw new InvalidOperationException("기본 슬롯에 등록된 인스턴스가 없습니다.");
                }

                return instance;
            }
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 이름으로 슬롯에 직접 접근한다.
        /// </summary>
        // ------------------------------------------------------------
        public NamedAccessor Named { get; }

    #endregion

    #region 생성자

        // ------------------------------------------------------------
        /// <summary>
        /// 빈 레지스트리를 만든다.
        /// </summary>
        // ------------------------------------------------------------
        public InstanceRegistry()
        {
            Named = new NamedAccessor(this);
        }

    #endregion

    #region 등록

        // ------------------------------------------------------------
        /// <summary>
        /// DEFAULT_SLOT 에 등록한다. 기존 인스턴스는 교체한다.
        /// </summary>
        // ------------------------------------------------------------
        public void Register(T instance)
        {
            Register(DEFAULT_SLOT, instance);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 지정한 슬롯에 등록한다. 기존 인스턴스는 교체한다.
        /// </summary>
        // ------------------------------------------------------------
        public void Register(string slot, T instance)
        {
            ArgumentNullException.ThrowIfNull(slot);
            ValidateInstance(instance);

            lock (gate)
            {
                instances[slot] = instance;
            }
        }

        // ------------------------------------------------------------
        /// <summary>
        /// DEFAULT_SLOT 에 다른 인스턴스가 없을 때만 등록한다.
        /// </summary>
        // ------------------------------------------------------------
        public bool TryRegister(T instance)
        {
            return TryRegister(DEFAULT_SLOT, instance);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 지정한 슬롯에 다른 인스턴스가 없을 때만 등록한다.
        /// </summary>
        // ------------------------------------------------------------
        public bool TryRegister(string slot, T instance)
        {
            ArgumentNullException.ThrowIfNull(slot);
            ValidateInstance(instance);

            // 점유 확인과 등록을 하나의 변경으로 수행한다.
            lock (gate)
            {
                if (TryGetLocked(slot, out var existing) && !ReferenceEquals(existing, instance))
                {
                    return false;
                }

                instances[slot] = instance;
                return true;
            }
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 지정한 슬롯을 비운다.
        /// </summary>
        // ------------------------------------------------------------
        public void Unregister(string slot)
        {
            ArgumentNullException.ThrowIfNull(slot);

            lock (gate)
            {
                instances.Remove(slot);
            }
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 인스턴스가 등록된 모든 슬롯을 비운다.
        /// </summary>
        // ------------------------------------------------------------
        public void Unregister(T instance)
        {
            lock (gate)
            {
                foreach (var (slot, registered) in instances)
                {
                    if (ReferenceEquals(registered, instance))
                    {
                        removeBuffer.Add(slot);
                    }
                }

                foreach (var slot in removeBuffer)
                {
                    instances.Remove(slot);
                }

                removeBuffer.Clear();
            }
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 모든 슬롯을 비운다.
        /// </summary>
        // ------------------------------------------------------------
        public void Clear()
        {
            lock (gate)
            {
                instances.Clear();
            }
        }

    #endregion

    #region 조회

        // ------------------------------------------------------------
        /// <summary>
        /// 기본 슬롯의 인스턴스를 가져온다. 없으면 false.
        /// </summary>
        // ------------------------------------------------------------
        public bool TryCurrent(out T instance)
        {
            return TryGet(DEFAULT_SLOT, out instance);
        }

        // 파괴 여부와 관계없이 저장소가 이 참조를 담고 있는지 확인한다.
        internal bool ContainsInstance(T instance)
        {
            lock (gate)
            {
                foreach (var registered in instances.Values)
                {
                    if (ReferenceEquals(registered, instance))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private bool TryGet(string slot, out T instance)
        {
            lock (gate)
            {
                return TryGetLocked(slot, out instance);
            }
        }

        private bool TryGetLocked(string slot, out T instance)
        {
            if (instances.TryGetValue(slot, out instance) && IsAlive(instance))
            {
                return true;
            }

            instance = null;
            return false;
        }

    #endregion

    #region 유효성

        // 파괴된 Unity 객체는 참조가 남아 있어도 없는 것으로 본다.
        private static bool IsAlive(T instance)
        {
            return instance is not UnityEngine.Object unityObject || unityObject != null;
        }

        private static void ValidateInstance(T instance)
        {
            ArgumentNullException.ThrowIfNull(instance);

            if (!IsAlive(instance))
            {
                throw new ArgumentException("파괴된 Unity 객체는 등록할 수 없습니다.", nameof(instance));
            }
        }

    #endregion

    }
}
