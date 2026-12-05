/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : TEST_MonoSingletonPlay.cs
수정일 : 2026-12-09

# 설명
MonoSingleton<T>를 실제 Unity 파괴(지연 Destroy와 OnDestroy)로 확인하는 PlayMode 테스트.

# 특이사항, 제약사항
조회 API는 파괴된 객체를 없는 것으로 보므로, OnDestroy 확인에는 저장소를 직접 검사한다.
========================================================================= BLOCK_HEADER_END */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

using UnityEngine;
using UnityEngine.TestTools;

using NUnit;
using NUnit.Framework;

namespace inonego.Xeri.TEST.Core._Singleton
{

    // ============================================================
    /// <summary>
    /// MonoSingleton PlayMode 테스트.
    /// </summary>
    // ============================================================
    public class TEST_MonoSingletonPlay
    {

    #region 헬퍼

        // ============================================================
        /// <summary>
        /// 테스트용 싱글톤 컴포넌트.
        /// </summary>
        // ============================================================
        private class MonoSingletonDummy : MonoSingleton<MonoSingletonDummy>
        {
            // NONE
        }

    #endregion

    #region 픽스처

        private readonly List<GameObject> spawned = new();

        // ------------------------------------------------------------
        /// <summary>
        /// 테스트가 끝나면 지울 GameObject를 만든다.
        /// </summary>
        // ------------------------------------------------------------
        private GameObject CreateObject(string name)
        {
            var go = new GameObject(name);
            spawned.Add(go);
            return go;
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
        /// 남은 등록을 비운다.
        /// </summary>
        // ------------------------------------------------------------
        [SetUp]
        public void SetUp()
        {
            MonoSingleton<MonoSingletonDummy>.Clear();
        }

        // ------------------------------------------------------------
        /// <summary>
        /// 만든 GameObject와 등록을 치운다.
        /// </summary>
        // ------------------------------------------------------------
        [TearDown]
        public void TearDown()
        {
            foreach (var go in spawned)
            {
                if (go != null)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }

            spawned.Clear();
            MonoSingleton<MonoSingletonDummy>.Clear();
        }

    #endregion

    #region P-1: OnDestroy 자동 해제

        // ------------------------------------------------------------
        /// <summary>
        /// 조회 없이 OnDestroy만으로 모든 슬롯이 해제된다.
        /// </summary>
        // ------------------------------------------------------------
        [UnityTest]
        public IEnumerator TEST_MonoSingletonPlay_OnDestroy_모든슬롯해제()
        {
            var go   = CreateObject("Registered");
            var dummy = go.AddComponent<MonoSingletonDummy>();

            MonoSingleton<MonoSingletonDummy>.Register(dummy);
            MonoSingleton<MonoSingletonDummy>.Register("OTHER", dummy);

            UnityEngine.Object.Destroy(go);

            Assert.IsTrue(IsStillRegistered(dummy), "Destroy는 지연되므로 같은 프레임에는 등록이 남아야 합니다");

            yield return null;

            Assert.IsFalse(IsStillRegistered(dummy), "조회 없이도 OnDestroy가 모든 슬롯을 해제해야 합니다");
        }

    #endregion

    #region P-2: OnDestroy가 없는 파괴

        // ------------------------------------------------------------
        /// <summary>
        /// OnDestroy가 없어도 파괴된 객체의 슬롯은 비어 있는 것으로 본다.
        /// </summary>
        // ------------------------------------------------------------
        [UnityTest]
        public IEnumerator TEST_MonoSingletonPlay_활성화된적없는객체_없음처리()
        {
            var go = CreateObject("NeverActive");
            go.SetActive(false);

            var dummy = go.AddComponent<MonoSingletonDummy>();

            MonoSingleton<MonoSingletonDummy>.Register(dummy);
            MonoSingleton<MonoSingletonDummy>.Register("OTHER", dummy);

            UnityEngine.Object.Destroy(go);

            yield return null;

            Assert.IsTrue(IsStillRegistered(dummy), "활성화된 적 없는 객체는 OnDestroy가 호출되지 않습니다");
            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.TryCurrent(out _));
            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.Named.Has("OTHER"));

            var next = CreateObject("Next").AddComponent<MonoSingletonDummy>();

            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegister("OTHER", next), "파괴된 객체가 있던 자리는 비어 있어야 합니다");
            Assert.AreSame(next, MonoSingleton<MonoSingletonDummy>.Named["OTHER"]);
        }

    #endregion

    #region P-3: 중복 컴포넌트 정리

        // ------------------------------------------------------------
        /// <summary>
        /// 중복 등록은 컴포넌트만 지연 파괴하고 기존 소유자를 지킨다.
        /// </summary>
        // ------------------------------------------------------------
        [UnityTest]
        public IEnumerator TEST_MonoSingletonPlay_TryRegisterOrDestroy_중복컴포넌트만지연파괴()
        {
            var owner       = CreateObject("Owner").AddComponent<MonoSingletonDummy>();
            var duplicateGo = CreateObject("Duplicate");
            var duplicate   = duplicateGo.AddComponent<MonoSingletonDummy>();

            Assert.IsTrue(MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(owner));
            Assert.IsFalse(MonoSingleton<MonoSingletonDummy>.TryRegisterOrDestroy(duplicate));
            Assert.IsTrue(duplicate != null, "PlayMode의 Destroy는 프레임 끝까지 지연됩니다");

            yield return null;

            Assert.IsTrue(duplicate == null, "중복 컴포넌트는 파괴되어야 합니다");
            Assert.IsTrue(duplicateGo != null, "GameObject는 생성·소유자가 정리합니다");
            Assert.AreSame(owner, MonoSingleton<MonoSingletonDummy>.Current, "중복의 OnDestroy가 기존 등록을 지우면 안 됩니다");
        }

    #endregion

    }

}
