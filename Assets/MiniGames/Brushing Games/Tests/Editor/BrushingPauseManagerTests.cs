using NUnit.Framework;
using UnityEngine;

namespace BrushHeroes.BrushingGames.Tests
{
    // UNIT-BRUSH-30: Pausa manual del minijuego Brushing
    [TestFixture]
    public class BrushingPauseManagerTests
    {
        GameObject _go;
        BrushingPauseManager _pause;
        CanvasGroup _pauseScreen;
        GameObject _pauseButtonRoot;
        GameObject _gameFlowGo;
        CameraTestInput _gameFlow;

        [SetUp]
        public void SetUp()
        {
            BrushingPauseManager.RestoreTimeScale();

            _pauseScreen = new GameObject("PauseScreen").AddComponent<CanvasGroup>();
            _pauseButtonRoot = new GameObject("PauseButton");

            _gameFlowGo = new GameObject("BrushGameManager");
            _gameFlow = _gameFlowGo.AddComponent<CameraTestInput>();

            _go = new GameObject("BrushingPauseController");
            _pause = _go.AddComponent<BrushingPauseManager>();

            var pauseScreenField = typeof(BrushingPauseManager).GetField("pauseScreen",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            pauseScreenField?.SetValue(_pause, _pauseScreen);

            var pauseButtonField = typeof(BrushingPauseManager).GetField("pauseButtonRoot",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            pauseButtonField?.SetValue(_pause, _pauseButtonRoot);

            var gameFlowField = typeof(BrushingPauseManager).GetField("gameFlow",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            gameFlowField?.SetValue(_pause, _gameFlow);
        }

        [TearDown]
        public void TearDown()
        {
            BrushingPauseManager.RestoreTimeScale();
            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(_pauseScreen.gameObject);
            Object.DestroyImmediate(_pauseButtonRoot);
            Object.DestroyImmediate(_gameFlowGo);
        }

        static void SetGameFlowState(CameraTestInput flow, bool started, bool finished)
        {
            var startedField = typeof(CameraTestInput).GetField("gameStarted",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var finishedField = typeof(CameraTestInput).GetField("gameFinished",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            startedField?.SetValue(flow, started);
            finishedField?.SetValue(flow, finished);
        }

        // UNIT-BRUSH-30a: Pausa congela Time.timeScale
        [Test]
        public void OnPauseButtonPressed_DurantePartida_CongelaTimeScale()
        {
            SetGameFlowState(_gameFlow, started: true, finished: false);

            _pause.OnPauseButtonPressed();

            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(_pause.IsPaused);
            Assert.AreEqual(1f, _pauseScreen.alpha);
        }

        // UNIT-BRUSH-30b: Reanudar restaura Time.timeScale
        [Test]
        public void OnResumeButtonPressed_TrásPausa_RestauraTimeScale()
        {
            SetGameFlowState(_gameFlow, started: true, finished: false);
            _pause.OnPauseButtonPressed();

            _pause.OnResumeButtonPressed();

            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_pause.IsPaused);
            Assert.AreEqual(0f, _pauseScreen.alpha);
        }

        // UNIT-BRUSH-30c: No pausa si la partida no empezó
        [Test]
        public void OnPauseButtonPressed_AntesDeIniciar_NoPausa()
        {
            SetGameFlowState(_gameFlow, started: false, finished: false);

            _pause.OnPauseButtonPressed();

            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_pause.IsPaused);
        }

        // UNIT-BRUSH-30d: RestoreTimeScale es idempotente
        [Test]
        public void RestoreTimeScale_SiempreDejaUno()
        {
            Time.timeScale = 0f;
            BrushingPauseManager.RestoreTimeScale();
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
