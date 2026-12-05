/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : TEST_ValueEventFailure.cs
수정일 : 2026-12-09

# 설명
Value·MValue·RangeValue·Modifier·ValueRegistry의 변경 이벤트에서 구독자 하나가 실패해도 나머지가 알림을 받는지 검증한다.

# 테스트 구성
 V: Value·MValue (Base·Modified, 묶음 범위, 여러 실패)
 G: RangeValue (범위 변경, 직렬화 변경 확정)
 M: Modifier (여러 MValue가 공유, LambdaModifier 복제)
 R: ValueRegistry
========================================================================= BLOCK_HEADER_END */

using System;

using NUnit;
using NUnit.Framework;

using inonego;
using inonego.Xeri;
using inonego.Xeri.Serializable;

namespace inonego.Xeri.TEST.Serializable._Value
{
    // ============================================================
    /// <summary>
    /// 값 변경 이벤트의 구독자 실패 격리 테스트.
    /// </summary>
    // ============================================================
    public class TEST_ValueEventFailure
    {

    #region V: Value와 MValue

        // ------------------------------------------------------------
        /// <summary>
        /// Value의 앞 구독자가 던져도 뒤 구독자는 알림을 받는다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ValueEventFailure_Value_뒤구독자_통지()
        {
            var value = new Value<int>(0);
            var events = 0;

            value.OnBaseChange += (_, _) => throw new InvalidOperationException("BASE");
            value.OnBaseChange += (_, _) => events++;

            Assert.Throws<InvalidOperationException>(() => value.Base = 1);
            Assert.AreEqual(1, value.Base);
            Assert.AreEqual(1, events);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// Base 구독자가 던져도 Modified까지 통지한다. 묶음 범위 종료도 같다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ValueEventFailure_MValue_Base실패에도_Modified통지()
        {
            var value = new MValue<int>(0);
            var baseEvents = 0;
            var modifiedEvents = 0;

            value.OnBaseChange += (_, _) => throw new InvalidOperationException("BASE");
            value.OnBaseChange += (_, _) => baseEvents++;
            value.OnModifiedChange += (_, _) => modifiedEvents++;

            Assert.Throws<InvalidOperationException>(() => value.Base = 1);
            Assert.AreEqual(1, baseEvents);
            Assert.AreEqual(1, modifiedEvents);

            Assert.Throws<InvalidOperationException>
            (
                () =>
                {
                    using (value.BeginBatch())
                    {
                        value.Base = 2;
                    }
                }
            );

            Assert.AreEqual(2, baseEvents);
            Assert.AreEqual(2, modifiedEvents);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 실패가 둘 이상이면 AggregateException으로 묶어 던진다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ValueEventFailure_MValue_여러실패_AggregateException()
        {
            var value = new MValue<int>(0);

            value.OnBaseChange += (_, _) => throw new InvalidOperationException("BASE");
            value.OnModifiedChange += (_, _) => throw new InvalidOperationException("MODIFIED");

            var thrown = Assert.Throws<AggregateException>(() => value.Base = 1);

            Assert.AreEqual(2, thrown.InnerExceptions.Count);
            Assert.AreEqual("BASE", thrown.InnerExceptions[0].Message);
            Assert.AreEqual("MODIFIED", thrown.InnerExceptions[1].Message);
        }

    #endregion

    #region G: RangeValue

        // ----------------------------------------------------------------------
        /// <summary>
        /// 범위 변경으로 잘린 Base의 구독자가 던져도 Range 구독자는 알림을 받는다.
        /// </summary>
        // ----------------------------------------------------------------------
        [Test]
        public void TEST_ValueEventFailure_RangeValue_Base실패에도_Range통지()
        {
            var value = new RangeValue<int>(5, (0, 10));
            var rangeEvents = 0;

            value.OnBaseChange += (_, _) => throw new InvalidOperationException("BASE");
            value.Range.OnBaseChange += (_, _) => rangeEvents++;

            Assert.Throws<InvalidOperationException>(() => value.Range.Base = (0, 3));
            Assert.AreEqual(3, value.Base);
            Assert.AreEqual(1, rangeEvents);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 직렬화 변경 확정에서도 Base와 Range의 실패를 모두 모은 뒤 던진다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ValueEventFailure_RangeValue_직렬화확정_두이벤트_통지()
        {
            var value = new RangeValue<int>(5, (0, 10));
            var rangeEvents = 0;

            value.OnBaseChange += (_, _) => throw new InvalidOperationException("BASE");
            value.Range.OnBaseChange += (_, _) => throw new InvalidOperationException("RANGE");
            value.Range.OnBaseChange += (_, _) => rangeEvents++;

            var thrown = Assert.Throws<AggregateException>(() => value.FinalizeSerializedChange(7, (0, 20)));

            Assert.AreEqual(2, thrown.InnerExceptions.Count);
            Assert.AreEqual(1, rangeEvents);
        }

    #endregion

    #region M: Modifier

        // ------------------------------------------------------------
        /// <summary>
        /// 공유 Modifier는 한 MValue가 실패해도 다른 MValue를 갱신한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ValueEventFailure_공유Modifier_다른MValue_갱신()
        {
            var shared = new NumericIModifier(NumericIOperation.ADD, 1);
            var failing = new MValue<int>(0);
            var healthy = new MValue<int>(0);
            var events = 0;

            failing.AddModifier("SHARED", shared);
            healthy.AddModifier("SHARED", shared);
            failing.OnModifiedChange += (_, _) => throw new InvalidOperationException("FAILING");
            healthy.OnModifiedChange += (_, _) => events++;

            Assert.Throws<InvalidOperationException>(() => shared.Value = 5);
            Assert.AreEqual(5, failing.Modified);
            Assert.AreEqual(5, healthy.Modified);
            Assert.AreEqual(1, events);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// LambdaModifier의 복제 알림도 뒤 구독자까지 전달한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ValueEventFailure_LambdaModifier_복제알림_뒤구독자()
        {
            var source = new LambdaModifier<int>(value => value + 1);
            var target = new LambdaModifier<int>(value => value);
            var events = 0;

            target.OnChange += () => throw new InvalidOperationException("FIRST");
            target.OnChange += () => events++;

            Assert.Throws<InvalidOperationException>(() => target.CloneFrom(source));
            Assert.AreEqual(1, events);
        }

    #endregion

    #region R: ValueRegistry

        // ------------------------------------------------------------
        /// <summary>
        /// 값 설정·제거·비우기 알림은 앞 구독자가 던져도 전달한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ValueEventFailure_ValueRegistry_뒤구독자_통지()
        {
            var registry = new ValueRegistry();
            var events = 0;

            registry.OnChange += () => throw new InvalidOperationException("FIRST");
            registry.OnChange += () => events++;

            Assert.Throws<InvalidOperationException>(() => registry.SetI("COUNT", 1));
            Assert.AreEqual(1, registry.GetI("COUNT"));
            Assert.AreEqual(1, events);

            Assert.Throws<InvalidOperationException>(() => registry.SetFlag("FLAG"));
            Assert.AreEqual(2, events);

            Assert.Throws<InvalidOperationException>(() => registry.Remove("FLAG"));
            Assert.IsFalse(registry.HasFlag("FLAG"));
            Assert.AreEqual(3, events);

            Assert.Throws<InvalidOperationException>(() => registry.Clear());
            Assert.IsFalse(registry.HasAny);
            Assert.AreEqual(4, events);
        }

    #endregion

    }
}
