/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : TEST_QuaternionHelper.cs
수정일 : 2026-12-04

# 설명
QuaternionHelper.TryNormalize의 정규화 결과와 거절 조건, 회전 벡터 변환을 검증한다.
Unity Test Runner (Edit Mode) 에서 실행한다.
========================================================================= BLOCK_HEADER_END */

using System;

using UnityEngine;

using NUnit;
using NUnit.Framework;

namespace inonego.Xeri.TEST.Utility._QuaternionHelper
{
    using inonego;
    using inonego.Xeri;

    // ============================================================
    /// <summary>
    /// QuaternionHelper 정규화와 회전 벡터 변환 테스트.
    /// </summary>
    // ============================================================
    public class TEST_QuaternionHelper
    {
        private static void AssertUnit(Quaternion expected, Quaternion actual)
        {
            var dot = expected.x * actual.x + expected.y * actual.y + expected.z * actual.z + expected.w * actual.w;

            Assert.That(dot, Is.EqualTo(1f).Within(1e-6f), $"expected {expected} but was {actual}");
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 단위·크기가 다른·아주 작은·아주 큰 유한 값을 같은 단위 Quaternion으로 바꾼다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_QuaternionHelper_TryNormalize_유한값정규화()
        {
            var half = Mathf.Sqrt(0.5f);
            var quarter = new Quaternion(0f, half, 0f, half);

            Assert.That(quarter.TryNormalize(out var unit), Is.True);
            AssertUnit(quarter, unit);

            Assert.That(new Quaternion(0f, 2f * half, 0f, 2f * half).TryNormalize(out var scaled), Is.True);
            AssertUnit(quarter, scaled);

            Assert.That(new Quaternion(0f, 0f, 0f, 2e-6f).TryNormalize(out var tiny), Is.True);
            AssertUnit(Quaternion.identity, tiny);

            // float 제곱이 넘치는 크기도 double로 계산해 정규화한다.
            Assert.That(new Quaternion(1e20f, 0f, 0f, 1e20f).TryNormalize(out var large), Is.True);
            AssertUnit(new Quaternion(half, 0f, 0f, half), large);

            Assert.That(new Quaternion(3e38f, 3e38f, 3e38f, 3e38f).TryNormalize(out var diagonal), Is.True);
            AssertUnit(new Quaternion(0.5f, 0.5f, 0.5f, 0.5f), diagonal);
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 모든 성분이 0인 값과 유한하지 않은 값은 거절하고 회전 없음을 돌려준다.
        /// </summary>
        // ------------------------------------------------------------
        [Test]
        public void TEST_QuaternionHelper_TryNormalize_영과비유한거절()
        {
            Assert.That(new Quaternion(0f, 0f, 0f, 0f).TryNormalize(out var zero), Is.False);
            Assert.That(zero, Is.EqualTo(Quaternion.identity));

            Assert.That(new Quaternion(float.NaN, 0f, 0f, 1f).TryNormalize(out var nan), Is.False);
            Assert.That(nan, Is.EqualTo(Quaternion.identity));

            Assert.That(new Quaternion(0f, float.PositiveInfinity, 0f, 1f).TryNormalize(out var infinity), Is.False);
            Assert.That(infinity, Is.EqualTo(Quaternion.identity));
        }

        private static void AssertVector(Vector3 expected, Vector3 actual, float tolerance)
        {
            Assert.That((actual - expected).magnitude, Is.LessThanOrEqualTo(tolerance), $"expected {expected:R} but was {actual:R}");
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> 회전 벡터는 같은 축·각도의 Unity 회전이 되고 되돌리면 원래 값이다.
        /// <br/> 아주 작은 회전도 사라지지 않는다.
        /// </summary>
        // ----------------------------------------------------------------------
        [Test]
        public void TEST_QuaternionHelper_회전벡터_왕복()
        {
            var axis = new Vector3(1f, 2f, 3f).normalized;
            var rotation = QuaternionHelper.FromRotationVector(axis * 2f);

            AssertUnit(Quaternion.AngleAxis(2f * Mathf.Rad2Deg, axis), rotation);
            AssertVector(axis * 2f, rotation.ToRotationVector(), 1e-5f);

            var small = axis * 1e-5f;
            AssertVector(small, QuaternionHelper.FromRotationVector(small).ToRotationVector(), 1e-10f);

            var tiny = axis * 1e-12f;
            AssertVector(tiny, QuaternionHelper.FromRotationVector(tiny).ToRotationVector(), 1e-18f);

            Assert.That(Quaternion.identity.ToRotationVector(), Is.EqualTo(Vector3.zero));
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> 180도를 넘는 회전과 부호가 반대인 값은 짧은 쪽 회전 벡터가 된다.
        /// <br/> 한 바퀴는 w가 -1인 값이며 되돌리면 영벡터다.
        /// </summary>
        // ----------------------------------------------------------------------
        [Test]
        public void TEST_QuaternionHelper_회전벡터_짧은쪽()
        {
            var over = QuaternionHelper.FromRotationVector(Vector3.up * (1.5f * Mathf.PI));
            var negated = new Quaternion(-over.x, -over.y, -over.z, -over.w);

            AssertVector(Vector3.up * (-0.5f * Mathf.PI), over.ToRotationVector(), 1e-5f);
            AssertVector(over.ToRotationVector(), negated.ToRotationVector(), 0f);

            var full = QuaternionHelper.FromRotationVector(Vector3.up * (2f * Mathf.PI));

            Assert.That(full.w, Is.EqualTo(-1f).Within(1e-6f));
            AssertVector(Vector3.zero, full.ToRotationVector(), 1e-5f);
        }
    }
}
