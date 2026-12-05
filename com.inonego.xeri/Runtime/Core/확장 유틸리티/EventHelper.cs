/* BLOCK_HEADER_BEGIN =======================================================================
파일명 : EventHelper.cs
수정일 : 2026-12-09

# 설명
이벤트(멀티캐스트 델리게이트)의 구독자를 하나씩 호출하는 확장 메서드 모음.
InvokeEach는 Action 계열과 EventHandler 계열의 구독자를 하나씩 호출하고, 그 밖의 델리게이트는 호출 방법을 람다로 받는다.
InvokeEach는 구독자 하나가 실패해도 나머지를 계속 호출하고 실패는 호출자의 ExceptionBuffer에 모은다.

# 특이사항, 제약사항
InvokeEach는 예외를 던지지 않는다. 모은 실패는 호출자가 ThrowWhenAny 등으로 처리한다.
실패를 다루는 방식이 다르면(첫 실패에서 중단, 로그만 남김 등) Delegate.EnumerateInvocationList로 직접 순회한다.
InvokeEach는 델리게이트의 호출 목록을 그대로 순회하므로 구독이 바뀐 직후에도 목록을 할당하지 않는다.
호출 중 구독이 바뀌어도 델리게이트는 불변이므로 호출 시작 시점의 구독자로 끝까지 호출한다.
한 번의 처리에서 여러 번 알릴 때 같은 구독자를 유지하려면 델리게이트를 지역 변수에 한 번 담아 사용한다.
========================================================================= BLOCK_HEADER_END */

using System;

namespace inonego.Xeri
{
    // ============================================================
    /// <summary>
    /// 이벤트 구독자 확장 메서드 정적 헬퍼.
    /// </summary>
    // ============================================================
    public static class EventHelper
    {

    #region Action 계열 호출

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> 구독자를 등록된 순서대로 하나씩 호출한다. null이면 아무것도 하지 않는다.
        /// <br/> 구독자가 던진 예외는 failures에 모으고 나머지 구독자를 계속 호출한다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static void InvokeEach(this Action handlers, ref ExceptionBuffer failures)
        {
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    handler();
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// 인자 하나를 넘기며 구독자를 하나씩 호출한다. 동작은 인자 없는 오버로드와 같다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static void InvokeEach<T>(this Action<T> handlers, T arg, ref ExceptionBuffer failures)
        {
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    handler(arg);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// 인자 둘을 넘기며 구독자를 하나씩 호출한다. 동작은 인자 없는 오버로드와 같다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static void InvokeEach<T1, T2>(this Action<T1, T2> handlers, T1 arg1, T2 arg2, ref ExceptionBuffer failures)
        {
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    handler(arg1, arg2);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// 인자 셋을 넘기며 구독자를 하나씩 호출한다. 동작은 인자 없는 오버로드와 같다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static void InvokeEach<T1, T2, T3>(this Action<T1, T2, T3> handlers, T1 arg1, T2 arg2, T3 arg3, ref ExceptionBuffer failures)
        {
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    handler(arg1, arg2, arg3);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// 인자 넷을 넘기며 구독자를 하나씩 호출한다. 동작은 인자 없는 오버로드와 같다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static void InvokeEach<T1, T2, T3, T4>(this Action<T1, T2, T3, T4> handlers, T1 arg1, T2 arg2, T3 arg3, T4 arg4, ref ExceptionBuffer failures)
        {
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    handler(arg1, arg2, arg3, arg4);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

    #endregion

    #region EventHandler 계열 호출

        // ----------------------------------------------------------------------
        /// <summary>
        /// EventHandler 구독자를 하나씩 호출한다. 동작은 인자 없는 오버로드와 같다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static void InvokeEach(this EventHandler handlers, object sender, EventArgs args, ref ExceptionBuffer failures)
        {
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    handler(sender, args);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

        // ----------------------------------------------------------------------
        /// <summary>
        /// <br/> EventHandler&lt;TEventArgs&gt; 구독자를 하나씩 호출한다.
        /// <br/> 동작은 인자 없는 오버로드와 같다.
        /// </summary>
        // ----------------------------------------------------------------------
        public static void InvokeEach<TEventArgs>(this EventHandler<TEventArgs> handlers, object sender, TEventArgs args, ref ExceptionBuffer failures)
        {
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    handler(sender, args);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

    #endregion

    #region 어댑터 람다 호출

        // --------------------------------------------------------------------------------
        /// <summary>
        /// <br/> 표준 형태가 아닌 델리게이트의 구독자를 인자 없이로 하나씩 호출한다.
        /// <br/> 호출 방법은 invoke로 받으며 바깥 값을 캡처하지 않는 static 람다를 권한다.
        /// </summary>
        // --------------------------------------------------------------------------------
        public static void InvokeEach<TDelegate>(this TDelegate handlers, Action<TDelegate> invoke, ref ExceptionBuffer failures)
        where TDelegate : Delegate
        {
            if (invoke == null)
            {
                throw new ArgumentNullException(nameof(invoke));
            }

            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    invoke(handler);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

        // --------------------------------------------------------------------------------
        /// <summary>
        /// <br/> 표준 형태가 아닌 델리게이트의 구독자를 인자 하나로 하나씩 호출한다.
        /// <br/> 호출 방법은 invoke로 받으며 바깥 값을 캡처하지 않는 static 람다를 권한다.
        /// </summary>
        // --------------------------------------------------------------------------------
        public static void InvokeEach<TDelegate, T1>(this TDelegate handlers, T1 arg, Action<TDelegate, T1> invoke, ref ExceptionBuffer failures)
        where TDelegate : Delegate
        {
            if (invoke == null)
            {
                throw new ArgumentNullException(nameof(invoke));
            }

            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    invoke(handler, arg);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

        // --------------------------------------------------------------------------------
        /// <summary>
        /// <br/> 표준 형태가 아닌 델리게이트의 구독자를 인자 둘로 하나씩 호출한다.
        /// <br/> 호출 방법은 invoke로 받으며 바깥 값을 캡처하지 않는 static 람다를 권한다.
        /// </summary>
        // --------------------------------------------------------------------------------
        public static void InvokeEach<TDelegate, T1, T2>(this TDelegate handlers, T1 arg1, T2 arg2, Action<TDelegate, T1, T2> invoke, ref ExceptionBuffer failures)
        where TDelegate : Delegate
        {
            if (invoke == null)
            {
                throw new ArgumentNullException(nameof(invoke));
            }

            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    invoke(handler, arg1, arg2);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

        // --------------------------------------------------------------------------------
        /// <summary>
        /// <br/> 표준 형태가 아닌 델리게이트의 구독자를 인자 셋로 하나씩 호출한다.
        /// <br/> 호출 방법은 invoke로 받으며 바깥 값을 캡처하지 않는 static 람다를 권한다.
        /// </summary>
        // --------------------------------------------------------------------------------
        public static void InvokeEach<TDelegate, T1, T2, T3>(this TDelegate handlers, T1 arg1, T2 arg2, T3 arg3, Action<TDelegate, T1, T2, T3> invoke, ref ExceptionBuffer failures)
        where TDelegate : Delegate
        {
            if (invoke == null)
            {
                throw new ArgumentNullException(nameof(invoke));
            }

            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    invoke(handler, arg1, arg2, arg3);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

        // --------------------------------------------------------------------------------
        /// <summary>
        /// <br/> 표준 형태가 아닌 델리게이트의 구독자를 인자 넷로 하나씩 호출한다.
        /// <br/> 호출 방법은 invoke로 받으며 바깥 값을 캡처하지 않는 static 람다를 권한다.
        /// </summary>
        // --------------------------------------------------------------------------------
        public static void InvokeEach<TDelegate, T1, T2, T3, T4>(this TDelegate handlers, T1 arg1, T2 arg2, T3 arg3, T4 arg4, Action<TDelegate, T1, T2, T3, T4> invoke, ref ExceptionBuffer failures)
        where TDelegate : Delegate
        {
            if (invoke == null)
            {
                throw new ArgumentNullException(nameof(invoke));
            }

            if (handlers == null)
            {
                return;
            }

            foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            {
                try
                {
                    invoke(handler, arg1, arg2, arg3, arg4);
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

    #endregion

    }
}
