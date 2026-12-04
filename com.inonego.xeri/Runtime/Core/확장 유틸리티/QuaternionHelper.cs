/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : QuaternionHelper.cs
수정일 : 2026-12-04

# 설명
Quaternion에 대한 확장 메서드 모음.
회전 값의 안전한 정규화와, 회전 벡터(축 × 라디안)와 단위 회전 사이의 변환을 제공한다.

# 특이사항, 제약사항
TryNormalize는 VectorHelper.TryNormalize와 같은 규칙으로 크기를 double로 계산한다.
float 크기 계산은 런타임(Mono·.NET)마다 중간 정밀도가 달라 큰 유한 값이나 아주 작은 값의 판정이 갈리므로,
실행 환경과 관계없이 같은 결과를 내도록 한다.
실패하면 회전 없음(Quaternion.identity)을 돌려준다. 성분이 모두 0인 값은 회전이 아니므로 거절한다.
FromRotationVector와 ToRotationVector는 입력을 검사하지 않는다. 유한한 값을 넘기며 ToRotationVector에는 단위 회전을 넘긴다.
둘 다 힙 할당과 Unity 네이티브 호출이 없고, 아주 작은 회전은 선형으로 근사해 값을 잃지 않는다.
========================================================================= BLOCK_HEADER_END */

using System;

using UnityEngine;

using inonego;
using inonego.Xeri;
using inonego.Xeri.Primitive;

namespace inonego.Xeri
{
    // ============================================================
    /// <summary>
    /// Quaternion 확장 메서드 정적 헬퍼.
    /// </summary>
    // ============================================================
    public static class QuaternionHelper
    {

    #region 정규화

        // ------------------------------------------------------------
        /// <summary>
        /// <br/> 유한하고 크기가 0이 아닌 값을 단위 Quaternion으로 바꾼다.
        /// <br/> 크기를 double로 계산해 실행 환경과 관계없이 같은 결과를 낸다.
        /// <br/> 실패하면 Quaternion.identity를 돌려준다.
        /// </summary>
        // ------------------------------------------------------------
        public static bool TryNormalize(this Quaternion value, out Quaternion normalized)
        {
            normalized = Quaternion.identity;

            if (!value.IsFinite())
            {
                return false;
            }

            var x = (double)value.x;
            var y = (double)value.y;
            var z = (double)value.z;
            var w = (double)value.w;
            var magnitude = Math.Sqrt(x * x + y * y + z * z + w * w);

            if (!(magnitude > 0d) || double.IsInfinity(magnitude))
            {
                return false;
            }

            var unit = new Quaternion((float)(x / magnitude), (float)(y / magnitude), (float)(z / magnitude), (float)(w / magnitude));

            if (!unit.IsFinite())
            {
                return false;
            }

            normalized = unit;
            return true;
        }

    #endregion

    #region 회전 벡터

        // 회전 벡터 크기나 벡터부 크기가 이 값 이하면 선형으로 근사한다.
        private const float EPSILON = 1e-9f;

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> 회전 벡터(축 × 라디안)를 단위 Quaternion으로 바꾼다.
        /// <br/> 크기를 제한하지 않으므로 한 바퀴(2π)는 부호가 반대인 회전 없음이 된다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static Quaternion FromRotationVector(Vector3 vector)
        {
            var angle = vector.magnitude;

            if (angle <= EPSILON)
            {
                return new Quaternion(vector.x * 0.5f, vector.y * 0.5f, vector.z * 0.5f, 1f);
            }

            var half = angle * 0.5f;
            var scale = Mathf.Sin(half) / angle;

            return new Quaternion(vector.x * scale, vector.y * scale, vector.z * scale, Mathf.Cos(half));
        }

        // ------------------------------------------------------------
        /// <summary>
        /// <br/> 단위 Quaternion을 회전 벡터(축 × 라디안)로 바꾼다.
        /// <br/> 항상 180도 이내의 짧은 쪽 회전을 고른다.
        /// </summary>
        // ------------------------------------------------------------
        public static Vector3 ToRotationVector(this Quaternion rotation)
        {
            var vector = new Vector3(rotation.x, rotation.y, rotation.z);
            var sin = vector.magnitude;

            // w가 음수면 -q로 바꿔 짧은 쪽 회전을 고른다.
            var sign = rotation.w < 0f ? -1f : 1f;

            if (sin <= EPSILON)
            {
                return vector * (sign * 2f);
            }

            var angle = 2f * Mathf.Atan2(sin, Mathf.Abs(rotation.w));

            return vector * (sign * angle / sin);
        }

    #endregion

    }
}
