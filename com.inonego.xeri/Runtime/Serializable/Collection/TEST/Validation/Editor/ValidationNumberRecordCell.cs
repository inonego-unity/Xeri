/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : ValidationNumberRecordCell.cs
수정일 : 2026-12-06

# 설명
수동 검증 씬에서 ValidationNumberRecord를 숫자와 형식 배지로 그리는 셀 뷰 예시.
========================================================================= BLOCK_HEADER_END */

using System;
using System.Collections;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using inonego;
using inonego.Xeri;
using inonego.Xeri.Serializable;
using inonego.Xeri.Serializable.Editor;
using inonego.Xeri.UI;

namespace inonego.Xeri.Serializable.Validation.Editor
{
    // ============================================================
    /// <summary>
    /// ValidationNumberRecord 셀을 숫자와 형식 배지로 그리는 셀 뷰.
    /// </summary>
    // ============================================================
    [CustomCollectionCell(typeof(ValidationNumberRecord))]
    internal sealed class ValidationNumberRecordCell : CollectionCellView
    {

    #region 셀 UI

        // ------------------------------------------------------------
        /// <summary>
        /// 숫자와 형식 배지를 가진 셀 UI를 만든다.
        /// </summary>
        // ------------------------------------------------------------
        public override VisualElement MakeCell()
        {
            var row = CreateRow();
            var value = CreateText("value");
            value.style.unityFontStyleAndWeight = FontStyle.Bold;
            row.Add(value);

            var type = new Badge("Number");
            type.Tone = BadgeTone.Accent;
            type.style.marginLeft = 6f;
            row.Add(type);
            return row;
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 현재 행의 숫자를 표시한다.
        /// </summary>
        // ------------------------------------------------------------
        public override void BindCell(VisualElement element, SerializedProperty property)
        {
            var value = property.FindPropertyRelative(nameof(ValidationNumberRecord.Value)).intValue;
            element.Q<Label>("value").text = value.ToString();
        }

    #endregion

    }
}
