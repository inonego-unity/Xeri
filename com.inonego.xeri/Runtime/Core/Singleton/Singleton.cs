/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : Singleton.cs
수정일 : 2026-12-09

# 설명
순수 C# 슬롯 싱글톤 기반 클래스.
T마다 독립된 InstanceRegistry<T>를 static으로 보유하며, 슬롯 로직은 모두 레지스트리에 위임한다.
Register / TryRegister / Unregister / Current / Named 정적 API를 제공한다.

# 특이사항, 제약사항
코드 재로드를 끈 Editor 에서는 Play 에 들어가거나 나올 때 등록을 비운다.
========================================================================= BLOCK_HEADER_END */

using Unity;
using Unity.Scripting;
using Unity.Scripting.LifecycleManagement;

namespace inonego.Xeri
{
    // ======================================================================
    /// <summary>
    /// <br/> 슬롯 기반 싱글톤 기본 클래스.
    /// <br/> Register로 슬롯에 인스턴스를 등록하고, Current와 Named로 가져온다.
    /// </summary>
    // ======================================================================
    public abstract partial class Singleton<T>
    where T : Singleton<T>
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
        /// 기본 슬롯의 인스턴스. 미등록 슬롯이면 예외.
        /// </summary>
        // ------------------------------------------------------------
        public static T Current => registry.Current;

        // ------------------------------------------------------------
        /// <summary>
        /// 이름으로 슬롯에 직접 접근한다.
        /// </summary>
        // ------------------------------------------------------------
        public static InstanceRegistry<T>.NamedAccessor Named => registry.Named;

    #endregion

    #region 메서드

        // ------------------------------------------------------------
        /// <summary>
        /// 기본 슬롯의 인스턴스를 가져온다. 없으면 false.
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
            registry.Register(instance);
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

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> DEFAULT_SLOT 등록을 시도한다.
        /// <br/> 다른 인스턴스가 점유 중이면 기존 소유자를 유지하고 false를 반환한다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static bool TryRegister(T instance)
        {
            return registry.TryRegister(instance);
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> 지정한 슬롯 등록을 시도한다.
        /// <br/> 다른 인스턴스가 점유 중이면 기존 소유자를 유지하고 false를 반환한다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static bool TryRegister(string slot, T instance)
        {
            return registry.TryRegister(slot, instance);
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

    }
}
