/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : MonoSingleton.cs
수정일 : 2026-12-09

# 설명
Singleton<T>와 구조·API 동일한 MonoBehaviour 슬롯 싱글톤 기반 클래스.
MonoBehaviour 단일 상속 제약으로 Singleton<T>를 상속할 수 없어 독립 구현한다.
Register / TryRegister / Unregister / Current / Named 정적 API를 제공한다.

# 특이사항, 제약사항
OnDestroy 에서 모든 슬롯을 해제한다. 재정의하면 base 를 호출한다.
OnDestroy 가 호출되지 않은 파괴 객체는 조회에서 없는 것으로 본다.
중복 등록 실패 시 미등록 컴포넌트만 파괴하며 GameObject 는 생성·소유자가 관리한다.
등록·조회·파괴는 메인 스레드에서만 사용한다.
코드 재로드를 끈 Editor 에서는 Play 에 들어가거나 나올 때 등록을 비운다.
========================================================================= BLOCK_HEADER_END */

using Unity;
using Unity.Scripting;
using Unity.Scripting.LifecycleManagement;

using UnityEngine;

namespace inonego.Xeri
{
    // ======================================================================
    /// <summary>
    /// <br/> 슬롯 기반 MonoBehaviour 싱글톤 기본 클래스.
    /// <br/> Register로 수동 등록하며, OnDestroy 시 모든 슬롯에서 자동 해제된다.
    /// </summary>
    // ======================================================================
    public abstract partial class MonoSingleton<T> : MonoBehaviour
    where T : MonoSingleton<T>
    {

    #region 필드

        // T마다 독립된 레지스트리 인스턴스
        [AutoStaticsCleanup]
        private static readonly InstanceRegistry<T> registry = new();

        // ------------------------------------------------------------
        /// <summary>
        /// 기본 슬롯 이름.
        /// </summary>
        // ------------------------------------------------------------
        public const string DEFAULT_SLOT = InstanceRegistry<T>.DEFAULT_SLOT;

        // ------------------------------------------------------------
        /// <summary>
        /// 기본 슬롯의 인스턴스. 미등록이거나 파괴됐으면 예외.
        /// </summary>
        // ------------------------------------------------------------
        public static T Current => registry.Current;

        // ------------------------------------------------------------
        /// <summary>
        /// 이름으로 슬롯에 접근한다. 파괴된 객체는 없는 것으로 본다.
        /// </summary>
        // ------------------------------------------------------------
        public static InstanceRegistry<T>.NamedAccessor Named => registry.Named;

    #endregion

    #region 메서드

        // ------------------------------------------------------------
        /// <summary>
        /// 기본 슬롯의 인스턴스를 가져온다. 파괴된 객체는 없는 것으로 본다.
        /// </summary>
        // ------------------------------------------------------------
        public static bool TryCurrent(out T instance) => registry.TryCurrent(out instance);

        // ------------------------------------------------------------
        /// <summary>
        /// DEFAULT_SLOT에 인스턴스를 등록한다.
        /// </summary>
        // ------------------------------------------------------------
        public static void Register(T instance)
        {
            Register(DEFAULT_SLOT, instance);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 지정한 슬롯에 인스턴스를 등록한다.
        /// </summary>
        // ------------------------------------------------------------
        public static void Register(string slot, T instance)
        {
            registry.Register(slot, instance);
        }

        // --------------------------------------------------------------------------------
        /// <summary>
        /// <br/> DEFAULT_SLOT 등록을 시도한다.
        /// <br/> 살아 있는 다른 인스턴스가 점유 중이면 기존 소유자를 유지하고 false를 반환한다.
        /// </summary>
        // --------------------------------------------------------------------------------
        public static bool TryRegister(T instance)
        {
            return TryRegister(DEFAULT_SLOT, instance);
        }

        // --------------------------------------------------------------------------------
        /// <summary>
        /// <br/> 지정한 슬롯 등록을 시도한다.
        /// <br/> 살아 있는 다른 인스턴스가 점유 중이면 기존 소유자를 유지하고 false를 반환한다.
        /// </summary>
        // --------------------------------------------------------------------------------
        public static bool TryRegister(string slot, T instance)
        {
            return registry.TryRegister(slot, instance);
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> DEFAULT_SLOT에 등록을 시도하고, 등록 실패 시 미등록 컴포넌트만 파괴한다.
        /// <br/> 이미 다른 슬롯에 등록된 인스턴스와 GameObject는 보존한다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static bool TryRegisterOrDestroy(T instance)
        {
            return TryRegisterOrDestroy(DEFAULT_SLOT, instance);
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> 지정한 슬롯에 등록을 시도하고, 등록 실패 시 미등록 컴포넌트만 파괴한다.
        /// <br/> 다른 슬롯의 등록 인스턴스와 GameObject는 보존한다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static bool TryRegisterOrDestroy(string slot, T instance)
        {
            if (TryRegister(slot, instance))
            {
                return true;
            }

            // 다른 슬롯의 등록 소유자는 실패한 등록 때문에 파괴하지 않는다.
            if (registry.ContainsInstance(instance))
            {
                return false;
            }

            // 인스턴스만 정리하며 GameObject의 수명은 소유자에게 남겨둔다.
            if (UnityEngine.Application.isPlaying)
            {
                Destroy(instance);
            }
            else
            {
                DestroyImmediate(instance);
            }

            return false;
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 지정한 슬롯 등록을 해제한다.
        /// </summary>
        // ------------------------------------------------------------
        public static void Unregister(string slot)
        {
            registry.Unregister(slot);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 인스턴스가 등록된 모든 슬롯을 해제한다.
        /// </summary>
        // ------------------------------------------------------------
        public static void Unregister(T instance)
        {
            registry.Unregister(instance);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 모든 슬롯을 초기화한다.
        /// </summary>
        // ------------------------------------------------------------
        public static void Clear()
        {
            registry.Clear();
        }

    #endregion

    #region 유니티 이벤트

        // ------------------------------------------------------------
        /// <summary>
        /// 등록된 모든 슬롯에서 자동 해제한다.
        /// </summary>
        // ------------------------------------------------------------
        protected virtual void OnDestroy()
        {
            registry.Unregister(this as T);
        }

    #endregion

    }
}
