using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections.Generic;

namespace BrushHeroes.ARGame.Tests
{
    /// <summary>
    /// Tests for SessionManager — session lifecycle, events, manual step advancement,
    /// successful end, failure, and time-limit configuration (198 s for Dinámico, 0 s for
    /// Solo Guía). The new design routes the first step's notification through the
    /// sign-phase coroutine, so OnStepChanged is fired AFTER StartSession returns; in
    /// unit tests we exercise <c>AdvanceToNextStep</c> directly which still fires it
    /// synchronously.
    /// </summary>
    public class SessionManagerTests
    {
        GameObject _root;
        SessionManager _session;

        [SetUp]
        public void SetUp()
        {
            // SessionManager.Awake() emits a LogError when no BacteriaSpawner is in the
            // scene; in unit tests there is none, so ignore those expected errors.
            LogAssert.ignoreFailingMessages = true;

            _root    = new GameObject("SessionManagerTestRoot");
            _session = _root.AddComponent<SessionManager>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            LogAssert.ignoreFailingMessages = false;
        }

        // ── Initial state ────────────────────────────────────────────────────

        [Test]
        public void NewInstance_IsNotRunning()
        {
            Assert.IsFalse(_session.IsSessionRunning);
        }

        [Test]
        public void NewInstance_IsNotComplete()
        {
            Assert.IsFalse(_session.IsSessionComplete);
        }

        [Test]
        public void NewInstance_TotalTimeLimitDefaultsTo198Seconds()
        {
            // Default brushing time: 11 zones × 18 s = 198 s. Sign phases (paused) do not count.
            Assert.AreEqual(198f, _session.TotalTimeLimit);
        }

        // ── StartSession ─────────────────────────────────────────────────────

        [Test]
        public void StartSession_SetsIsSessionRunningTrue()
        {
            _session.StartSession();
            Assert.IsTrue(_session.IsSessionRunning);
        }

        [Test]
        public void StartSession_FiresOnSessionStartedEvent()
        {
            bool fired = false;
            _session.OnSessionStarted += () => fired = true;
            _session.StartSession();
            Assert.IsTrue(fired);
        }

        [Test]
        public void StartSession_EntersTransitionForFirstSign()
        {
            // The first sign is shown before brushing starts → IsInTransition is true
            // immediately after StartSession until the sign coroutine completes.
            _session.StartSession();
            Assert.IsTrue(_session.IsInTransition,
                "Después de StartSession debería estar en la fase del letrero (pausado).");
        }

        [Test]
        public void StartSession_FiresOnZoneCompleteForFirstStep()
        {
            // OnZoneComplete now also fires for the first zone so the sign is shown.
            SessionStep? captured = null;
            _session.OnZoneComplete += step => captured = step;
            _session.StartSession();
            Assert.IsTrue(captured.HasValue,
                "OnZoneComplete debe dispararse con la primera zona al iniciar la sesión.");
        }

        [Test]
        public void StartSession_AlreadyRunning_DoesNotRefire()
        {
            _session.StartSession();
            int count = 0;
            _session.OnSessionStarted += () => count++;
            _session.StartSession();
            Assert.AreEqual(0, count, "Una segunda StartSession sobre una sesión activa debe ser no-op.");
        }

        [Test]
        public void StartSession_PopulatesDefaultStepsCoveringAllElevenZones()
        {
            _session.StartSession();

            var seen = new HashSet<MouthZone>();
            seen.Add(_session.CurrentZone);
            // 11 zones in the new session — 10 advances visit them all.
            for (int i = 0; i < 10; i++)
            {
                _session.AdvanceToNextStep();
                if (_session.IsSessionRunning)
                    seen.Add(_session.CurrentZone);
            }

            Assert.AreEqual(11, seen.Count, "La sesión por defecto debe cubrir las 11 zonas.");
        }

        [Test]
        public void StartSession_RemainingTimeStartsAtTotalTimeLimit()
        {
            _session.StartSession();
            Assert.AreEqual(_session.TotalTimeLimit, _session.RemainingTime, 0.001f);
        }

        // ── AdvanceToNextStep ────────────────────────────────────────────────

        [Test]
        public void AdvanceToNextStep_NotRunning_NoOp()
        {
            // Without StartSession, AdvanceToNextStep does nothing.
            int countCalls = 0;
            _session.OnStepChanged += (s, i) => countCalls++;
            _session.AdvanceToNextStep();
            Assert.AreEqual(0, countCalls);
        }

        [Test]
        public void AdvanceToNextStep_IncrementsCurrentStepIndex()
        {
            _session.StartSession();
            int before = _session.CurrentStepIndex;
            _session.AdvanceToNextStep();
            Assert.AreEqual(before + 1, _session.CurrentStepIndex);
        }

        [Test]
        public void AdvanceToNextStep_FiresOnStepChangedEvent()
        {
            _session.StartSession();
            // Manual advance fires OnStepChanged synchronously, bypassing the sign phase.
            int calls = 0;
            _session.OnStepChanged += (s, i) => calls++;
            _session.AdvanceToNextStep();
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void AdvanceToNextStep_BeyondLastStep_EndsSessionSuccessfully()
        {
            _session.StartSession();
            // 11 zones in the default session — the 11th Advance ends it.
            for (int i = 0; i < 11; i++)
                _session.AdvanceToNextStep();

            Assert.IsFalse(_session.IsSessionRunning, "Debe dejar de correr.");
            Assert.IsTrue(_session.IsSessionComplete, "Debe quedar marcada como completa.");
        }

        [Test]
        public void AdvanceToNextStep_BeyondLastStep_FiresOnSessionEnded()
        {
            _session.StartSession();
            bool fired = false;
            _session.OnSessionEnded += () => fired = true;

            for (int i = 0; i < 11; i++)
                _session.AdvanceToNextStep();

            Assert.IsTrue(fired);
        }

        // ── FailSession ──────────────────────────────────────────────────────

        [Test]
        public void FailSession_FromRunning_StopsSessionAndMarksFailed()
        {
            _session.StartSession();
            _session.FailSession();

            Assert.IsFalse(_session.IsSessionRunning);
            Assert.IsFalse(_session.IsSessionComplete,
                "Una sesión fallida nunca debe quedar como completa.");
        }

        [Test]
        public void FailSession_FromRunning_FiresOnSessionFailedEvent()
        {
            _session.StartSession();
            bool fired = false;
            _session.OnSessionFailed += () => fired = true;
            _session.FailSession();
            Assert.IsTrue(fired);
        }

        [Test]
        public void FailSession_NotRunning_NoOp()
        {
            int count = 0;
            _session.OnSessionFailed += () => count++;
            _session.FailSession();
            Assert.AreEqual(0, count,
                "FailSession sobre sesión no activa no debe disparar el evento.");
        }

        [Test]
        public void FailSession_AfterEnd_NoOp()
        {
            // If the session already ended successfully, FailSession is a no-op.
            _session.StartSession();
            for (int i = 0; i < 11; i++)
                _session.AdvanceToNextStep();

            int failCount = 0;
            _session.OnSessionFailed += () => failCount++;
            _session.FailSession();
            Assert.AreEqual(0, failCount);
        }

        // ── Modo Solo Guía: timer disabled ───────────────────────────────────

        [Test]
        public void TotalTimeLimit_SetToZero_DisablesRemainingTime()
        {
            // GuidedModeController sets TotalTimeLimit = 0 before StartSession.
            // RemainingTime must remain 0 throughout.
            _session.TotalTimeLimit = 0f;
            _session.StartSession();
            Assert.AreEqual(0f, _session.RemainingTime);
        }

        // ── EndSession ───────────────────────────────────────────────────────

        [Test]
        public void EndSession_NotRunning_NoOp()
        {
            int count = 0;
            _session.OnSessionEnded += () => count++;
            _session.EndSession();
            Assert.AreEqual(0, count);
        }
    }
}
