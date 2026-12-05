/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : ModifierChain.cs
수정일 : 2026-12-08

# 설명
Order 순서로 값을 통과시키는 수정자 목록(ModifierChain)과, 수정자 목록에 값을 적용하는 Apply를 정의한다.
MValue의 목록을 바꾸지 않고 교체·추가·제외를 가정할 때 CopyFrom으로 옮겨 담아 고친 뒤 Apply한다.

# 특이사항, 제약사항
Apply는 MValue.Modifiers를 포함한 모든 수정자 목록에 쓸 수 있고, MValue의 Modified도 이 계산을 쓴다.
Apply는 null 수정자를 건너뛰고 목록·수정자를 바꾸지 않으며 할당하지 않는다.
ModifierChain은 수정자를 구독하지 않는다. Apply 시점의 수정자 상태로 계산한다.
CopyFrom으로 옮긴 수정자는 원본과 같은 인스턴스다. 바꿀 때는 값을 고치지 말고 새 수정자로 Replace한다.
========================================================================= BLOCK_HEADER_END */

using System;
using System.Collections;
using System.Collections.Generic;

namespace inonego.Xeri.Serializable
{
    // ============================================================
    /// <summary>
    /// 수정자 목록에 값을 적용하는 확장 메서드 모음.
    /// </summary>
    // ============================================================
    public static class ModifierChain
    {
        // ------------------------------------------------------------
        /// <summary>
        /// value를 수정자 목록에 Order 순서대로 통과시킨 값을 반환한다.
        /// </summary>
        // ------------------------------------------------------------
        public static T Apply<T>(this IReadOnlyXOrdered<int, string, IModifier<T>> modifiers, T value)
        {
            if (modifiers == null)
            {
                throw new ArgumentNullException(nameof(modifiers));
            }

            // 인터페이스 열거자는 할당하므로 위치로 읽는다.
            for (var position = 0; position < modifiers.Count; position++)
            {
                var modifier = modifiers[position].Value;

                if (modifier != null)
                {
                    value = modifier.Modify(value);
                }
            }

            return value;
        }
    }

    // ============================================================
    /// <summary>
    /// <br/> Key와 Order를 가진 수정자 목록.
    /// <br/> 목록 편집은 XOrdered를, 계산은 Apply를 쓴다.
    /// </summary>
    // ============================================================
    [Serializable]
    public class ModifierChain<T> : XOrdered<int, string, IModifier<T>>
    {

    #region 복제

        // ------------------------------------------------------------
        /// <summary>
        /// 복제에 사용할 빈 ModifierChain을 만든다.
        /// </summary>
        // ------------------------------------------------------------
        public override ModifierChain<T> @new()
        {
            return new();
        }

    #endregion

    }
}
