using NUnit.Framework;
using UnityEngine;

namespace BrushHeroes.DentalFlossGame.Tests
{
    // UNIT-FLOSS-12: Pausa manual del minijuego Dental Floss
    [TestFixture]
    public class FlossPauseManagerTests
    {
        GameObject _go;
        FlossPauseManager _pause;
        CanvasGroup _pauseScreen;
        GameObject _pauseButtonRoot;
        GameObject _gameManagerGo;
        GameManager _gameManager;

        [SetUp]
        public void SetUp()
        {
            FlossPauseManager.RestoreTimeScale();

            _pauseScreen = new GameObject("PauseScreen").AddComponent<CanvasGroup>();
            _pauseButtonRoot = new GameObject("PauseButton");

            _gameManagerGo = new GameObject("GameManager");
            _gameManager = _gameManagerGo.AddComponent<GameManager>();

            _go = new GameObject("FlossPauseController");
            _pause = _go.AddComponent<FlossPauseManager>();

            var pauseScreenField = typeof(FlossPauseManager).GetField("pauseScreen",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            pauseScreenField?.SetValue(_pause, _pauseScreen);

            var pauseButtonField = typeof(FlossPauseManager).GetField("pauseButtonRoot",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            pauseButtonField?.SetValue(_pause, _pauseButtonRoot);

            var gameManagerField = typeof(FlossPauseManager).GetField("gameManager",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            gameManagerField?.SetValue(_pause, _gameManager);
        }

        [TearDown]
        public void TearDown()
        {
            FlossPauseManager.RestoreTimeScale();
            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(_pauseScreen.gameObject);
            Object.DestroyImmediate(_pauseButtonRoot);
            Object.DestroyImmediate(_gameManagerGo);
            GameManager.Instance = null;
        }

        // UNIT-FLOSS-12a: Pausa congela Time.timeScale
        [Test]
        public void OnPauseButtonPressed_DurantePartida_CongelaTimeScale()
        {
            _gameManager.isGameActive = true;

            _pause.OnPauseButtonPressed();

            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(_pause.IsPaused);
            Assert.AreEqual(1f, _pauseScreen.alpha);
        }

        // UNIT-FLOSS-12b: Reanudar restaura Time.timeScale
        [Test]
        public void OnResumeButtonPressed_TrásPausa_RestauraTimeScale()
        {
            _gameManager.isGameActive = true;
            _pause.OnPauseButtonPressed();

            _pause.OnResumeButtonPressed();

            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_pause.IsPaused);
            Assert.AreEqual(0f, _pauseScreen.alpha);
        }

        // UNIT-FLOSS-12c: No pausa si la partida no está activa
        [Test]
        public void OnPauseButtonPressed_PartidaInactiva_NoPausa()
        {
            _gameManager.isGameActive = false;

            _pause.OnPauseButtonPressed();

            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_pause.IsPaused);
        }

        // UNIT-FLOSS-12d: RestoreTimeScale es idempotente
        [Test]
        public void RestoreTimeScale_SiempreDejaUno()
        {
            Time.timeScale = 0f;
            FlossPauseManager.RestoreTimeScale();
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
