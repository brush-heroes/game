using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;

namespace BrushHeroes.BrushingGames.Tests
{
    // UNIT-BRUSH-25: Mensaje final según puntaje y panel de fin
    [TestFixture]
    public class BrushEndScreenTests
    {
        GameObject _screenGo;
        GameObject _titleGo;
        BrushingScoreManager _score;
        BrushEndScreen _screen;
        Text _title;

        static readonly MethodInfo _applyEndTitle =
            typeof(BrushEndScreen).GetMethod("ApplyEndTitleMessage",
                BindingFlags.NonPublic | BindingFlags.Instance);

        static readonly FieldInfo _successMsg =
            typeof(BrushEndScreen).GetField("successTitleMessage",
                BindingFlags.NonPublic | BindingFlags.Instance);

        static readonly FieldInfo _retryMsg =
            typeof(BrushEndScreen).GetField("retryTitleMessage",
                BindingFlags.NonPublic | BindingFlags.Instance);

        [SetUp]
        public void SetUp()
        {
            _score = BrushingTestHelpers.CreateScoreManager("Score");

            _screenGo = new GameObject("EndScreen");
            _screen = _screenGo.AddComponent<BrushEndScreen>();

            _titleGo = new GameObject("Title");
            _titleGo.transform.SetParent(_screenGo.transform);
            _title = _titleGo.AddComponent<Text>();

            var titleField = typeof(BrushEndScreen).GetField("endTitleLegacy",
                BindingFlags.NonPublic | BindingFlags.Instance);
            titleField.SetValue(_screen, _title);
        }

        [TearDown]
        public void TearDown()
        {
            BrushingTestHelpers.ClearScoreManagerSingleton();
            Object.DestroyImmediate(_screenGo);
        }

        // UNIT-BRUSH-25a: Puntaje bajo muestra mensaje de reintento
        [Test]
        public void ApplyEndTitleMessage_PuntajeBajo_MuestraReintento()
        {
            _retryMsg.SetValue(_screen, "Reintentar");
            _successMsg.SetValue(_screen, "Exito");
            _score.ResetScore(0);

            _applyEndTitle.Invoke(_screen, null);

            Assert.AreEqual("Reintentar", _title.text);
        }

        // UNIT-BRUSH-25b: Puntaje sobre umbral muestra mensaje de éxito
        [Test]
        public void ApplyEndTitleMessage_PuntajeAlto_MuestraExito()
        {
            _retryMsg.SetValue(_screen, "Reintentar");
            _successMsg.SetValue(_screen, "Exito");
            _score.ResetScore(2000);

            Assert.AreSame(_score, BrushingScoreManager.Instance,
                "El singleton debe ser el manager creado en el test");
            Assert.IsTrue(_score.HasMetSuccessScore(),
                "Precondición: el puntaje debe superar el umbral de éxito");

            _applyEndTitle.Invoke(_screen, null);

            Assert.AreEqual("Exito", _title.text);
        }

        // UNIT-BRUSH-25c: GoToMenu existe como método público invocable
        [Test]
        public void GoToMenu_EsMetodoPublico()
        {
            var method = typeof(BrushEndScreen).GetMethod(
                "GoToMenu",
                BindingFlags.Public | BindingFlags.Instance);

            Assert.IsNotNull(method);
            Assert.IsTrue(method.IsPublic);
        }
    }
}
