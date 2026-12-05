/* BLOCK_HEADER_BEGIN ===================================================================================
파일명 : TEST_MonoSingleton.cs
수정일 : 2026-12-09

# 설명
MonoSingleton<T> 정적 API 위임 스모크 테스트.
슬롯 로직은 InstanceRegistry<T> 가 보유하며 별도 테스트가 존재한다.

# 테스트 구성
 E: 정적 API 위임 (Register/TryRegister/Current/TryCurrent/Named/Clear/유효성 검사·파괴된 등록 정리)
 R: TryRegisterOrDestroy (슬롯 점유 / 미등록 컴포넌트 정리 / 교차 슬롯·타입 소유자 보호)

# 특이사항
MonoSingleton<T> 의 static 레지스트리는 T 별로 영속 상태이다.
테스트 간 격리를 위해 [SetUp] 에서 Clear() 를, [TearDown] 에서 GameObject 를 정리한다.
OnDestroy 자동 해제는 EditMode 에서 MonoBehaviour 콜백이 호출되지 않아 검증 불가하므로 본 파일 범위 외이다.
=================================================================================== BLOCK_HEADER_END */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

using UnityEngine;

using NUnit;
using NUnit.Framework;

namespace inonego.Xeri.TEST.Core._Singleton
{

    // ============================================================
    /// <summary>
    /// MonoSingleton&lt;T&gt; 정적 API 위임 동작 테스트 클래스.
    /// </summary>
    // ============================================================
    public class TEST_MonoSingleton
    {

    #region 헬퍼

        // ============================================================
        /// <summary>
        /// 테스트 전용 MonoSingleton 파생 더미 타입.
        /// </summary>
        // ============================================================
        private class MonoSingletonDummy : MonoSingleton<MonoSingletonDummy>
        {
            public string Name;
        }

        private class OtherSingletonDummy : MonoSingleton<OtherSingletonDummy>
        {
            // NONE
        }

    #endregion

    #region 픽스처

        private readonly List<GameObject> spawned = new();

        // ------------------------------------------------------------
        /// <summary>
        /// 헬퍼 — GameObject 와 MonoSingletonDummy 컴포넌트를 생성한다.
        /// </summary>
        // ------------------------------------------------------------
        private MonoSingletonDummy CreateDummy(string name)
        {
            var go = new GameObject(name);
            spawned.Add(go);

            var dummy = go.AddComponent<MonoSingletonDummy>();
            dummy.Name = name;
            return dummy;
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 활성화되지 않은 객체를 등록한 뒤 파괴해 잔여 등록 상황을 만든다.
        /// </summary>
        // ------------------------------------------------------------
        private MonoSingletonDummy RegisterInactiveThenDestroy(string slot)
        {
            var go = new GameObject("InactiveRegistered");
            go.SetActive(false);
            spawned.Add(go);

            var dummy = go.AddComponent<MonoSingletonDummy>();
            MonoSingleton<MonoSingletonDummy>.Register(slot, dummy);

            UnityEngine.Object.DestroyImmediate(go);
            spawned.Remove(go);

            // OnDestroy 없이 파괴된 등록이 남은 상황이어야 조회 처리를 확인할 수 있다.
            Assert.IsTrue(IsStillRegistered(dummy), "파괴된 등록이 남아 있어야 합니다");

            return dummy;
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 파괴 여부와 관계없이 저장소에 참조가 남아 있는지 확인한다.
        /// </summary>
        // ------------------------------------------------------------
        private static bool IsStillRegistered(MonoSingletonDummy dummy)
        {
            var field    = typeof(MonoSingleton<MonoSingletonDummy>).GetField("registry", BindingFlags.NonPublic | BindingFlags.Static);
            var registry = (InstanceRegistry<MonoSingletonDummy>)field.GetValue(null);

            return registry.ContainsInstance(dummy);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 각 테스트 전 정적 레지스트리를 초기화한다.
        /// </summary>
        // ------------------------------------------------------------
        [SetUp]
        public void SetUp()
        {
            MonoSingleton<MonoSingletonDummy>.Clear();
            MonoSingleton<OtherSingletonDummy>.Clear();
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 각 테스트 후 생성한 GameObject 를 정리한다.
        /// </summary>
        // ------------------------------------------------------------
        [TearDown]
        public void TearDown()
        {
            foreach (var go in spawned)
            {
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
            spawned.Clear();

            MonoSingleton<MonoSingletonDummy>.Clear();
            MonoSingleton<OtherSingletonDummy>.Clear();
        }

    #endregion

    #region E-1: 정적 API 위임 스모크

        [Test]
        public void TEST_MonoSingleton_정적_위임_스모크()
        {
            var main = CreateDummy("Main");
            var sub  = CreateDummy("Sub");
            var contender = CreateDummy("Contender");

            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.TryCurrent(out _), "등록 전에는 false이어야 합니다");

            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegister(main));
            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.TryRegister(contender));
            Assert.IsTrue(contender != null, "비파괴 등록 실패는 호출자의 GameObject를 유지해야 합니다");
            MonoSingleton<MonoSingletonDummy>.Register("SUB", sub);

            Assert.AreSame(main, MonoSingleton<MonoSingletonDummy>.Current);

            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryCurrent(out var current));
            Assert.AreSame(main, current);

            Assert.AreSame(sub, MonoSingleton<MonoSingletonDummy>.Named["SUB"]);
            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.Named.Has("SUB"));
        }

    #endregion

    #region E-2: TryRegister — 파괴된 소유자 교체

        [Test]
        public void TEST_MonoSingleton_TryRegister_파괴된소유자_재점유()
        {
            var previous = CreateDummy("Previous");
            var previousGo = previous.gameObject;
            var next = CreateDummy("Next");

            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegister(previous));

            UnityEngine.Object.DestroyImmediate(previousGo);
            spawned.Remove(previousGo);

            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegister(next));
            Assert.AreSame(next, MonoSingleton<MonoSingletonDummy>.Current);
        }

    #endregion

    #region E-3: Clear 위임

        [Test]
        public void TEST_MonoSingleton_Clear_모든_슬롯_제거()
        {
            MonoSingleton<MonoSingletonDummy>.Register(CreateDummy("Main"));
            MonoSingleton<MonoSingletonDummy>.Register("SLOT", CreateDummy("Slot"));

            MonoSingleton<MonoSingletonDummy>.Clear();

            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.TryCurrent(out _));
            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.Named.Has("SLOT"));
        }

    #endregion

    #region E-4: null 및 파괴된 컴포넌트 등록 거부

        // ------------------------------------------------------------
        /// <summary>
        /// MonoSingleton의 정적 등록 API에서 null을 거부한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_MonoSingleton_정적_등록_null_예외()
        {
            var main = CreateDummy("Main");
            MonoSingleton<MonoSingletonDummy>.Register(main);

            Assert.Throws<ArgumentNullException>(() => MonoSingleton<MonoSingletonDummy>.Register(null));
            Assert.Throws<ArgumentNullException>(() => MonoSingleton<MonoSingletonDummy>.TryRegister(null));
            Assert.Throws<ArgumentNullException>(() => MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(null));

            Assert.AreSame(main, MonoSingleton<MonoSingletonDummy>.Current);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 파괴된 Unity 컴포넌트는 어떤 등록 API로도 저장하지 못한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_MonoSingleton_파괴된컴포넌트_등록거부()
        {
            var main = CreateDummy("Main");
            MonoSingleton<MonoSingletonDummy>.Register(main);

            var destroyed = CreateDummy("Destroyed");
            var destroyedGo = destroyed.gameObject;

            UnityEngine.Object.DestroyImmediate(destroyedGo);
            spawned.Remove(destroyedGo);

            Assert.IsTrue(destroyed == null, "파괴된 Unity 객체는 fake-null이어야 합니다");
            Assert.IsFalse(ReferenceEquals(destroyed, null), "관리 참조는 실제 null이 아니어야 합니다");

            Assert.Throws<ArgumentException>(() => MonoSingleton<MonoSingletonDummy>.Register(destroyed));
            Assert.Throws<ArgumentException>(() => MonoSingleton<MonoSingletonDummy>.Register("TEST", destroyed));
            Assert.Throws<ArgumentException>(() => MonoSingleton<MonoSingletonDummy>.TryRegister(destroyed));
            Assert.Throws<ArgumentException>(() => MonoSingleton<MonoSingletonDummy>.TryRegister("TEST", destroyed));
            Assert.Throws<ArgumentException>(() => MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(destroyed));
            Assert.Throws<ArgumentException>(() => MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy("TEST", destroyed));

            Assert.AreSame(main, MonoSingleton<MonoSingletonDummy>.Current);
            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.Named.Has("TEST"));
        }

    #endregion

    #region E-5: 파괴된 인스턴스의 조회

        // ----------------------------------------------------------------------
        /// <summary>
        /// TryCurrent는 파괴된 등록을 false와 실제 null로 반환하고 저장소는 그대로 둔다.
        /// </summary>
        // ----------------------------------------------------------------------
        [Test]
        public void TEST_MonoSingleton_TryCurrent_파괴된등록_없음처리()
        {
            var dummy = RegisterInactiveThenDestroy(MonoSingleton<MonoSingletonDummy>.DEFAULT_SLOT);

            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.TryCurrent(out var current));
            Assert.IsTrue(ReferenceEquals(current, null), "실패한 조회는 실제 null을 반환해야 합니다");
            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.Named.Has(MonoSingleton<MonoSingletonDummy>.DEFAULT_SLOT));
            Assert.IsTrue(IsStillRegistered(dummy), "조회는 저장소를 바꾸지 않아야 합니다");
        }

        // ------------------------------------------------------------
        /// <summary>
        /// Current는 파괴된 인스턴스를 반환하지 않고 미등록 예외를 발생시킨다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_MonoSingleton_Current_파괴된등록_예외()
        {
            RegisterInactiveThenDestroy(MonoSingleton<MonoSingletonDummy>.DEFAULT_SLOT);

            void ReadCurrent()
            {
                var _ = MonoSingleton<MonoSingletonDummy>.Current;
            }

            Assert.Throws<InvalidOperationException>(ReadCurrent);

            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.Named.Has(MonoSingleton<MonoSingletonDummy>.DEFAULT_SLOT));
        }

        // ------------------------------------------------------------
        /// <summary>
        /// Named의 세 조회 API가 파괴된 슬롯을 동일하게 미등록 처리한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_MonoSingleton_Named_파괴된등록_없음처리()
        {
            var alive = CreateDummy("Alive");
            MonoSingleton<MonoSingletonDummy>.Register("ALIVE", alive);

            RegisterInactiveThenDestroy("TRY");
            RegisterInactiveThenDestroy("HAS");
            RegisterInactiveThenDestroy("INDEX");

            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.Named.TryGet("TRY", out var missing));
            Assert.IsTrue(ReferenceEquals(missing, null));
            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.Named.Has("HAS"));

            void ReadMissingNamed()
            {
                var _ = MonoSingleton<MonoSingletonDummy>.Named["INDEX"];
            }

            Assert.Throws<KeyNotFoundException>(ReadMissingNamed);

            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.Named.Has("TRY"));
            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.Named.Has("INDEX"));
            Assert.AreSame(alive, MonoSingleton<MonoSingletonDummy>.Named["ALIVE"]);
        }

    #endregion

    #region R-1: TryRegisterOrDestroy — 빈 슬롯에 점유 성공

        [Test]
        public void TEST_MonoSingleton_TryRegisterOrDestroy_빈_슬롯_점유_성공()
        {
            var dummy = CreateDummy("Main");

            bool registered = MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(dummy);

            Assert.IsTrue (registered, "빈 슬롯에는 점유 성공해야 합니다");
            Assert.AreSame(dummy, MonoSingleton<MonoSingletonDummy>.Current, "Current 가 등록한 인스턴스를 반환해야 합니다");
            Assert.IsTrue (dummy != null, "GameObject 는 살아있어야 합니다");
        }

    #endregion

    #region R-2: TryRegisterOrDestroy — 중복 시 컴포넌트만 파괴

        // ------------------------------------------------------------
        /// <summary>
        /// 중복 등록 실패 시 컴포넌트만 제거하고 GameObject는 유지한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_MonoSingleton_TryRegisterOrDestroy_중복_시_컴포넌트_파괴()
        {
            var first    = CreateDummy("First");
            var second   = CreateDummy("Second");
            var secondGo = second.gameObject;

            MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(first);

            bool registered = MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(second);

            Assert.IsFalse(registered, "이미 다른 인스턴스가 점유했으면 false를 반환해야 합니다");
            Assert.IsTrue(second == null, "EditMode에서는 중복 컴포넌트가 즉시 파괴되어야 합니다");
            Assert.IsTrue(secondGo != null, "GameObject는 생성·소유자가 정리할 수 있도록 유지해야 합니다");
            Assert.AreSame(first, MonoSingleton<MonoSingletonDummy>.Current);
        }

    #endregion

    #region R-3: TryRegisterOrDestroy — 같은 인스턴스 재등록은 통과

        [Test]
        public void TEST_MonoSingleton_TryRegisterOrDestroy_같은_인스턴스_재등록_통과()
        {
            var dummy = CreateDummy("Main");

            bool first  = MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(dummy);
            bool second = MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(dummy);

            Assert.IsTrue (first,  "첫 등록 성공");
            Assert.IsTrue (second, "같은 인스턴스 재등록은 자기 파괴 없이 통과해야 합니다");
            Assert.IsTrue (dummy != null, "동일 인스턴스는 파괴되지 않아야 합니다");
        }

    #endregion

    #region R-4: 중복 정리의 기존 소유자 보호

        // ------------------------------------------------------------
        /// <summary>
        /// 같은 GameObject의 정상 소유자를 보존하고 중복 컴포넌트만 정리한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_MonoSingleton_같은GameObject_중복소유자보존()
        {
            var go = new GameObject("Shared");
            spawned.Add(go);

            var owner = go.AddComponent<MonoSingletonDummy>();
            var duplicate = go.AddComponent<MonoSingletonDummy>();

            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegister(owner));
            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(duplicate));

            Assert.IsTrue(go != null, "기존 소유자의 GameObject는 살아 있어야 합니다");
            Assert.IsTrue(owner != null, "기존 등록 소유자는 파괴되지 않아야 합니다");
            Assert.IsTrue(duplicate == null, "같은 GameObject의 중복 컴포넌트만 제거해야 합니다");
            Assert.AreSame(owner, MonoSingleton<MonoSingletonDummy>.Current);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 다른 슬롯에 등록된 인스턴스는 등록 실패로 파괴하지 않는다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_MonoSingleton_다른슬롯_등록소유자보존()
        {
            var owner = CreateDummy("Owner");
            var registered = CreateDummy("Registered");

            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegister(owner));
            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegister("OTHER", registered));

            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(registered));

            Assert.IsTrue(registered != null, "다른 슬롯의 등록 인스턴스는 파괴되지 않아야 합니다");
            Assert.AreSame(owner, MonoSingleton<MonoSingletonDummy>.Current);
            Assert.AreSame(registered, MonoSingleton<MonoSingletonDummy>.Named["OTHER"]);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 다른 슬롯의 소유자와 GameObject를 공유해도 등록 소유자를 보존한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_MonoSingleton_다른슬롯_공유GameObject_소유자보존()
        {
            var owner = CreateDummy("Owner");
            var sharedGo = new GameObject("SharedOtherSlot");
            spawned.Add(sharedGo);

            var registered = sharedGo.AddComponent<MonoSingletonDummy>();
            var duplicate  = sharedGo.AddComponent<MonoSingletonDummy>();

            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegister(owner));
            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegister("OTHER", registered));

            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(duplicate));

            Assert.IsTrue(sharedGo != null, "공유 GameObject는 살아 있어야 합니다");
            Assert.IsTrue(registered != null, "다른 슬롯의 정상 소유자는 보존해야 합니다");
            Assert.IsTrue(duplicate == null, "미등록 중복 컴포넌트만 정리해야 합니다");
            Assert.AreSame(registered, MonoSingleton<MonoSingletonDummy>.Named["OTHER"]);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 다른 싱글톤 타입이 소유한 GameObject를 파괴하지 않는다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_MonoSingleton_다른타입_공유GameObject_소유자보존()
        {
            var owner = CreateDummy("Owner");
            var sharedGo = new GameObject("SharedOtherType");
            spawned.Add(sharedGo);

            var other = sharedGo.AddComponent<OtherSingletonDummy>();
            var duplicate = sharedGo.AddComponent<MonoSingletonDummy>();

            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegister(owner));
            Assert.IsTrue(MonoSingleton<OtherSingletonDummy>.TryRegister(other));

            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(duplicate));

            Assert.IsTrue(sharedGo != null, "공유 GameObject는 살아 있어야 합니다");
            Assert.IsTrue(other != null, "다른 타입의 정상 소유자는 보존해야 합니다");
            Assert.IsTrue(duplicate == null, "미등록 중복 컴포넌트만 정리해야 합니다");
            Assert.AreSame(other, MonoSingleton<OtherSingletonDummy>.Current);
        }

    #endregion

    }

}
