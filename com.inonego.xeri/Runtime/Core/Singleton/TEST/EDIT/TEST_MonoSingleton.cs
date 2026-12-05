/* BLOCK_HEADER_BEGIN ===================================================================================
파일명 : TEST_MonoSingleton.cs
수정일 : 2026-12-06

# 설명
MonoSingleton<T> 정적 API 위임 스모크 테스트.
슬롯 로직은 InstanceRegistry<T> 가 보유하며 별도 테스트가 존재한다.

# 테스트 구성
 E: 정적 API 위임 (Register/TryRegister/Current/TryCurrent/Named/Scope/Clear)
 R: TryRegisterOrDestroy (슬롯 점유 / 중복 시 자기 파괴)

# 특이사항
MonoSingleton<T> 의 static 레지스트리는 T 별로 영속 상태이다.
테스트 간 격리를 위해 [SetUp] 에서 Clear() 를, [TearDown] 에서 GameObject 를 정리한다.
OnDestroy 자동 해제는 EditMode 에서 MonoBehaviour 콜백이 호출되지 않아 검증 불가하므로 본 파일 범위 외이다.
===================================================================================== BLOCK_HEADER_END */

using System;
using System.Collections;
using System.Collections.Generic;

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
        /// 각 테스트 전 정적 레지스트리를 초기화한다.
        /// </summary>
        // ------------------------------------------------------------
        [SetUp]
        public void SetUp()
        {
            MonoSingleton<MonoSingletonDummy>.Clear();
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

            using (MonoSingleton<MonoSingletonDummy>.Scope("SUB"))
            {
                Assert.AreSame(sub, MonoSingleton<MonoSingletonDummy>.Current);
            }

            Assert.AreSame(main, MonoSingleton<MonoSingletonDummy>.Current);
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

    #region R-2: TryRegisterOrDestroy — 중복 시 자기 GameObject 파괴

        [Test]
        public void TEST_MonoSingleton_TryRegisterOrDestroy_중복_시_자기_파괴()
        {
            var first  = CreateDummy("First");
            var second = CreateDummy("Second");
            var secondGo = second.gameObject;

            MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(first);

            // EditMode 라서 DestroyImmediate 경로 — 즉시 파괴되어야 한다.
            bool registered = MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(second);
            spawned.Remove(secondGo);

            Assert.IsFalse(registered, "이미 다른 인스턴스가 점유했으면 false 를 반환해야 합니다");
            Assert.IsTrue (secondGo == null, "second.gameObject 는 파괴되어 fake-null 이어야 합니다");
            Assert.AreSame(first, MonoSingleton<MonoSingletonDummy>.Current, "Current 는 first 그대로여야 합니다");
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

    }

}
