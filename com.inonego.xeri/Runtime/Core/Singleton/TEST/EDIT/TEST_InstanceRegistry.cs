/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : TEST_InstanceRegistry.cs
수정일 : 2026-12-09

# 설명
InstanceRegistry<T> 핵심 슬롯 로직 테스트.

# 테스트 구성
 E: 기본 기능 (등록/조회/해제/동시 접근)
 U: 파괴된 Unity 객체 처리
 X: 예외 처리 (null 슬롯·인스턴스/미등록 슬롯)
========================================================================= BLOCK_HEADER_END */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using UnityEngine;

using NUnit;
using NUnit.Framework;

namespace inonego.Xeri.TEST.Core._Singleton
{

    // ============================================================
    /// <summary>
    /// <br/> InstanceRegistry 슬롯 로직의 핵심 기능 테스트 클래스.
    /// </summary>
    // ============================================================
    public class TEST_InstanceRegistry
    {

    #region 헬퍼

        // ============================================================
        /// <summary>
        /// 테스트용 더미 클래스.
        /// </summary>
        // ============================================================
        private class Dummy
        {
            public string Name;
            public Dummy(string name) { Name = name; }
        }

    #endregion

    #region 픽스처

        private InstanceRegistry<Dummy> registry;

        // ------------------------------------------------------------
        /// <summary>
        /// 각 테스트 전 새로운 레지스트리 인스턴스를 생성한다.
        /// </summary>
        // ------------------------------------------------------------
        [SetUp]
        public void SetUp()
        {
            registry = new InstanceRegistry<Dummy>();
        }

    #endregion

    #region E-1-1: Register / Current 기본

        [Test]
        public void TEST_InstanceRegistry_Register_DEFAULT_SLOT_Current_접근()
        {
            var dummy = new Dummy("Main");

            registry.Register(dummy);

            Assert.AreEqual(dummy, registry.Current);
        }

    #endregion

    #region E-1-2: TryRegister 비파괴 점유

        [Test]
        public void TEST_InstanceRegistry_TryRegister_기존소유자유지와동일인스턴스허용()
        {
            var owner = new Dummy("Owner");
            var contender = new Dummy("Contender");

            Assert.IsTrue(registry.TryRegister(owner));
            Assert.IsTrue(registry.TryRegister(owner), "같은 인스턴스의 재등록은 성공해야 합니다");
            Assert.IsFalse(registry.TryRegister(contender), "다른 인스턴스는 기존 슬롯을 덮어쓰지 않아야 합니다");
            Assert.AreSame(owner, registry.Current);

            Assert.IsTrue(registry.TryRegister("SUB", contender));
            Assert.IsFalse(registry.TryRegister("SUB", owner));
            Assert.AreSame(contender, registry.Named["SUB"]);
        }

    #endregion

    #region E-2: TryCurrent

        [Test]
        public void TEST_InstanceRegistry_TryCurrent_등록전후()
        {
            Assert.IsFalse(registry.TryCurrent(out var none), "등록 전에는 false이어야 합니다");
            Assert.IsNull(none);

            var main = new Dummy("Main");
            registry.Register(main);

            Assert.IsTrue(registry.TryCurrent(out var current));
            Assert.AreSame(main, current);
        }

    #endregion

    #region E-3-1: Named 인덱서 — Register/Unregister 통합 흐름

        [Test]
        public void TEST_InstanceRegistry_Register_Named_Unregister_통합()
        {
            var main = new Dummy("Main");
            var test = new Dummy("Test");

            // Register — 기본 슬롯과 명시적 슬롯
            registry.Register(main);
            registry.Register("TEST", test);

            Assert.AreEqual(main, registry.Current, "기본 슬롯은 main이어야 합니다");

            // Named — 이름으로 직접 접근
            Assert.AreEqual(test, registry.Named["TEST"]);

            // Unregister — 해제 후 Named 접근 시 예외
            registry.Unregister("TEST");
            Assert.Throws<KeyNotFoundException>(() => { var _ = registry.Named["TEST"]; });
        }

    #endregion

    #region E-3-2: Named.TryGet

        [Test]
        public void TEST_InstanceRegistry_Named_TryGet_등록_미등록_null키()
        {
            var test = new Dummy("Test");
            registry.Register("TEST", test);

            Assert.IsTrue(registry.Named.TryGet("TEST", out var got));
            Assert.AreSame(test, got);

            Assert.IsFalse(registry.Named.TryGet("NONE", out var missing));
            Assert.IsNull(missing);

            Assert.Throws<ArgumentNullException>(() => registry.Named.TryGet(null, out _));
        }

    #endregion

    #region E-3-3: Named.Contains

        [Test]
        public void TEST_InstanceRegistry_Named_Contains_등록_미등록_Unregister후()
        {
            var test = new Dummy("Test");

            Assert.IsFalse(registry.Named.Has("TEST"));

            registry.Register("TEST", test);
            Assert.IsTrue(registry.Named.Has("TEST"));

            registry.Unregister("TEST");
            Assert.IsFalse(registry.Named.Has("TEST"));

            Assert.Throws<ArgumentNullException>(() => registry.Named.Has(null));
        }

    #endregion

    #region E-4: Unregister(instance) — 다중 슬롯 해제

        [Test]
        public void TEST_InstanceRegistry_Unregister_instance_모든_슬롯_해제()
        {
            var dummy = new Dummy("Multi");

            registry.Register(dummy);
            registry.Register("A", dummy);
            registry.Register("B", dummy);

            registry.Unregister(dummy);

            Assert.Throws<InvalidOperationException>(() => { var _ = registry.Current; });
            Assert.Throws<KeyNotFoundException>(() => { var _ = registry.Named["A"]; });
            Assert.Throws<KeyNotFoundException>(() => { var _ = registry.Named["B"]; });
        }

    #endregion

    #region E-5: Clear — 모든 슬롯 초기화

        [Test]
        public void TEST_InstanceRegistry_Clear_모든_슬롯_제거()
        {
            registry.Register(new Dummy("Main"));
            registry.Register("SLOT", new Dummy("Slot"));

            registry.Clear();

            Assert.Throws<InvalidOperationException>(() => { var _ = registry.Current; });

            Assert.IsFalse(registry.Named.Has("SLOT"));
        }

    #endregion

    #region E-8: 병렬 슬롯 등록과 해제

        // ----------------------------------------------------------------------
        /// <summary>
        /// 서로 다른 슬롯의 병렬 등록·조회·해제를 하나의 저장소에서 안전하게 수행한다.
        /// </summary>
        // ----------------------------------------------------------------------
        [Test]
        public void TEST_InstanceRegistry_병렬등록조회해제_저장소일관성()
        {
            var target = new InstanceRegistry<Dummy>();

            Parallel.For
            (
                0,
                8,
                worker =>
                {
                    for (var i = 0; i < 250; i++)
                    {
                        var key = worker + "_" + i;
                        var dummy = new Dummy(key);

                        target.Register(key, dummy);

                        if (!target.Named.TryGet(key, out var registered) || !ReferenceEquals(dummy, registered))
                        {
                            throw new InvalidOperationException("병렬 등록 후 같은 슬롯을 조회하지 못했습니다.");
                        }

                        target.Unregister(key);

                        if (target.Named.Has(key))
                        {
                            throw new InvalidOperationException("등록 해제된 슬롯이 남았습니다.");
                        }
                    }
                }
            );

            Assert.IsFalse(target.Named.Has("0_0"));
            Assert.IsFalse(target.Named.Has("7_249"));
        }

    #endregion

    #region U: 파괴된 Unity 객체

        // ------------------------------------------------------------
        /// <summary>
        /// 파괴된 객체는 없는 것으로 보되 조회가 저장소를 바꾸지 않는다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_InstanceRegistry_파괴된객체_없음처리_저장소유지()
        {
            var target    = new InstanceRegistry<ScriptableObject>();
            var destroyed = ScriptableObject.CreateInstance<ScriptableObject>();
            var next      = ScriptableObject.CreateInstance<ScriptableObject>();

            target.Register(destroyed);
            UnityEngine.Object.DestroyImmediate(destroyed);

            Assert.IsFalse(target.TryCurrent(out var current));
            Assert.IsTrue(ReferenceEquals(current, null));
            Assert.IsFalse(target.Named.Has(InstanceRegistry<ScriptableObject>.DEFAULT_SLOT));
            Assert.IsTrue(target.ContainsInstance(destroyed), "조회는 저장소를 바꾸지 않아야 합니다");
            Assert.Throws<ArgumentException>(() => target.Register(destroyed));

            Assert.IsTrue(target.TryRegister(next), "파괴된 객체가 있던 자리는 비어 있어야 합니다");
            Assert.AreSame(next, target.Current);

            UnityEngine.Object.DestroyImmediate(next);
        }

    #endregion

    #region X-1: null 키 예외

        [Test]
        public void TEST_InstanceRegistry_null_키_ArgumentNullException()
        {
            var dummy = new Dummy("Main");

            Assert.Throws<ArgumentNullException>(() => registry.Register(null, dummy));
            Assert.Throws<ArgumentNullException>(() => registry.TryRegister(null, dummy));
            Assert.Throws<ArgumentNullException>(() => registry.Unregister((string)null));
            Assert.Throws<ArgumentNullException>(() => { var _ = registry.Named[null]; });
        }

    #endregion

    #region X-1-2: null 인스턴스 등록 예외

        // ------------------------------------------------------------
        /// <summary>
        /// null 등록은 예외를 내고 기존 슬롯을 유지한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_InstanceRegistry_Register_TryRegister_null인스턴스_예외()
        {
            var main = new Dummy("Main");
            registry.Register(main);

            Assert.Throws<ArgumentNullException>(() => registry.Register((Dummy)null));
            Assert.Throws<ArgumentNullException>(() => registry.Register("TEST", null));
            Assert.Throws<ArgumentNullException>(() => registry.TryRegister((Dummy)null));
            Assert.Throws<ArgumentNullException>(() => registry.TryRegister("TEST", null));

            Assert.AreSame(main, registry.Current, "실패한 등록 시도는 기존 슬롯을 유지해야 합니다");
            Assert.IsFalse(registry.Named.Has("TEST"), "실패한 등록 시도는 새 슬롯을 만들지 않아야 합니다");
        }

    #endregion

    #region X-2: 미등록 슬롯 접근 예외

        [Test]
        public void TEST_InstanceRegistry_미등록_슬롯_Current_InvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => { var _ = registry.Current; });
        }

    #endregion

    }

}
