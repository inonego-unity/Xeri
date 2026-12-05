/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : TEST_ModifierChain.cs
수정일 : 2026-12-08

# 설명
수정자 목록의 Apply와, MValue의 목록을 옮겨 담아 고치는 CopyFrom·Replace를 검증한다.

# 특이사항, 제약사항
적용 순서가 결과에 남도록 문자열 뒤에 글자를 붙이는 수정자를 쓴다. 할당 검증은 TEST_ValueAllocation에 있다.

# 테스트 구성
 A: 적용 (Order 순서, null 수정자, MValue 목록)
 C: 옮겨 담기 (순서·공유, 원본 비변경, 인덱스 갱신, 자기 자신·null)
 R: 교체 (위치 유지, 없는 key, 인덱스 갱신)
 S: 복제와 직렬화 (구체 타입 유지, 왕복)
========================================================================= BLOCK_HEADER_END */

using System;

using UnityEngine;

using NUnit;
using NUnit.Framework;

using inonego;
using inonego.Xeri;
using inonego.Xeri.Serializable;

namespace inonego.Xeri.TEST.Serializable._Value
{
    // ============================================================
    /// <summary>
    /// ModifierChain 테스트.
    /// </summary>
    // ============================================================
    public class TEST_ModifierChain
    {

    #region 헬퍼

        // ============================================================
        /// <summary>
        /// 직렬화 왕복에 쓰는 보관 객체.
        /// </summary>
        // ============================================================
        [Serializable]
        private class Holder
        {
            // ------------------------------------------------------------
            /// <summary>
            /// 왕복할 수정자 목록.
            /// </summary>
            // ------------------------------------------------------------
            public ModifierChain<float> Chain = new();
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 입력 뒤에 text를 붙이는 수정자를 만든다.
        /// </summary>
        // ------------------------------------------------------------
        private static IModifier<string> Append(string text)
        {
            return new LambdaModifier<string>(value => value + text);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// A(Order 0)와 B(Order 10)를 가진 대상을 만든다.
        /// </summary>
        // ------------------------------------------------------------
        private static MValue<string> CreateTarget()
        {
            var target = new MValue<string>("");
            var first = Append("A");
            var second = Append("B");

            target.AddModifier("A", first, order: 0);
            target.AddModifier("B", second, order: 10);

            return target;
        }

    #endregion

    #region A: 적용

        // ------------------------------------------------------------
        /// <summary>
        /// Order 순서로 적용하고 null 수정자는 건너뛴다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_Apply_Order순서와null()
        {
            var chain = new ModifierChain<string>();
            var late = Append("B");
            var early = Append("A");

            chain.Add(10, "B", late);
            chain.Add(0, "A", early);
            chain.Add(5, "EMPTY", null);

            Assert.AreEqual(">AB", chain.Apply(">"));
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// MValue의 목록을 다른 값에 적용하며, 묶음 범위 안에서도 현재 목록을 쓴다.
        /// </summary>
        // ----------------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_Apply_MValue목록()
        {
            var target = CreateTarget();
            var added = Append("C");

            Assert.AreEqual(">AB", target.Modifiers.Apply(">"));

            using (target.BeginBatch())
            {
                target.AddModifier("C", added, order: 20);

                Assert.AreEqual("AB", target.Modified);
                Assert.AreEqual(">ABC", target.Modifiers.Apply(">"));
            }
        }

    #endregion

    #region C: 옮겨 담기

        // ------------------------------------------------------------
        /// <summary>
        /// 순서와 Order를 그대로 옮기고 수정자 인스턴스를 공유한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_CopyFrom_순서와인스턴스공유()
        {
            var target = CreateTarget();
            var chain = new ModifierChain<string>();
            var stale = Append("Z");

            chain.Add(0, "STALE", stale);
            chain.CopyFrom(target.Modifiers);

            Assert.AreEqual(2, chain.Count);
            Assert.IsFalse(chain.ContainsKey("STALE"));
            Assert.AreEqual(10, chain[1].Order);
            Assert.AreSame(target.Modifiers[0].Value, chain[0].Value);
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// 옮겨 담은 목록을 고쳐도 MValue의 목록·Modified·이벤트·구독은 그대로다.
        /// </summary>
        // ----------------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_CopyFrom_편집해도원본불변()
        {
            var target = new MValue<float>(1f);
            var registered = new NumericFModifier(NumericFOperation.ADD, 2f);
            var temporary = new NumericFModifier(NumericFOperation.MUL, 10f);
            var chain = new ModifierChain<float>();
            var events = 0;

            target.AddModifier("ADD", registered);
            target.OnModifiedChange += (_, _) => events++;

            chain.CopyFrom(target.Modifiers);
            chain.Add(10, "MUL", temporary);

            Assert.AreEqual(30f, chain.Apply(target.Base));

            temporary.Value = 100f;
            chain.Remove("ADD");

            Assert.AreEqual(100f, chain.Apply(target.Base));
            Assert.AreEqual(3f, target.Modified);
            Assert.AreEqual(1, target.Modifiers.Count);
            Assert.AreEqual(0, events);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 인덱스를 쓰는 크기에서 다시 옮겨 담아도 Key 조회가 맞는다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_CopyFrom_인덱스갱신()
        {
            var first = new ModifierChain<string>();
            var second = new ModifierChain<string>();
            var chain = new ModifierChain<string>();
            var modifier = Append("X");

            for (var index = 0; index < 12; index++)
            {
                first.Add(index, "FIRST_" + index, modifier);
                second.Add(index, "SECOND_" + index, modifier);
            }

            chain.CopyFrom(first);
            Assert.IsTrue(chain.ContainsKey("FIRST_3"));

            chain.CopyFrom(second);
            Assert.IsFalse(chain.ContainsKey("FIRST_3"));
            Assert.IsTrue(chain.ContainsKey("SECOND_3"));
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 자기 자신은 그대로 두고 null은 거절한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_CopyFrom_자기자신과null()
        {
            var chain = new ModifierChain<string>();
            var modifier = Append("X");

            chain.Add(0, "X", modifier);
            chain.CopyFrom(chain);

            Assert.AreEqual(1, chain.Count);
            Assert.Throws<ArgumentNullException>(() => chain.CopyFrom(null));
            Assert.AreEqual(1, chain.Count);
        }

    #endregion

    #region R: 교체

        // ------------------------------------------------------------
        /// <summary>
        /// 같은 Order 안에서도 원래 위치를 지킨다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_Replace_위치유지()
        {
            var chain = new ModifierChain<string>();
            var first = Append("A");
            var second = Append("B");
            var replacement = Append("X");

            chain.Add(0, "A", first);
            chain.Add(0, "B", second);

            Assert.IsTrue(chain.Replace("A", replacement));
            Assert.AreEqual(">XB", chain.Apply(">"));
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 없는 key는 바꾸지 않고 false를 반환한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_Replace_없는key()
        {
            var chain = new ModifierChain<string>();
            var modifier = Append("X");

            Assert.IsFalse(chain.Replace("MISSING", modifier));
            Assert.AreEqual(0, chain.Count);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 인덱스를 쓰는 크기에서 교체한 뒤 조회하면 새 값이 나온다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_Replace_인덱스갱신()
        {
            var chain = new ModifierChain<string>();
            var modifier = Append("X");
            var replacement = Append("Y");

            for (var index = 0; index < 12; index++)
            {
                chain.Add(0, "KEY_" + index, modifier);
            }

            Assert.IsTrue(chain.ContainsKey("KEY_5"));
            Assert.IsTrue(chain.Replace("KEY_5", replacement));
            Assert.IsTrue(chain.TryGetValue("KEY_5", out var found));
            Assert.AreSame(replacement, found);
        }

    #endregion

    #region S: 복제와 직렬화

        // ------------------------------------------------------------
        /// <summary>
        /// Clone은 ModifierChain을 만들고 수정자까지 복제한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_Clone_타입유지와깊은복제()
        {
            var chain = new ModifierChain<float>();
            var added = new NumericFModifier(NumericFOperation.ADD, 2f);

            chain.Add(0, "ADD", added);

            var clone = ((IDeepCloneable<XOrdered<int, string, IModifier<float>>>)chain).Clone();

            Assert.IsInstanceOf<ModifierChain<float>>(clone);
            Assert.AreNotSame(added, clone[0].Value);
            Assert.AreEqual(3f, clone.Apply(1f));
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 직렬화 왕복 뒤에도 같은 값을 계산한다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_ModifierChain_직렬화_왕복()
        {
            var source = new Holder();
            var added = new NumericFModifier(NumericFOperation.ADD, 2f);
            var scale = new NumericFModifier(NumericFOperation.MUL, 5f);

            source.Chain.Add(10, "SCALE", scale);
            source.Chain.Add(0, "ADD", added);

            var json = JsonUtility.ToJson(source);
            var restored = JsonUtility.FromJson<Holder>(json);

            Assert.AreEqual(2, restored.Chain.Count);
            Assert.IsTrue(restored.Chain.ContainsKey("SCALE"));
            Assert.AreEqual(15f, restored.Chain.Apply(1f));
        }

    #endregion

    }
}
