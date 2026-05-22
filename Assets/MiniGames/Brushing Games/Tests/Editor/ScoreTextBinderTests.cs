using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;

namespace BrushHeroes.BrushingGames.Tests
{
    // UNIT-BRUSH-26: Enlace del texto de puntaje con BrushingScoreManager
    [TestFixture]
    public class ScoreTextBinderTests
    {
        GameObject _binderGo;
        ScoreTextBinder _binder;
        Text _text;

        static readonly MethodInfo _handleScoreChanged =
            typeof(ScoreTextBinder).GetMethod("HandleScoreChanged",
                BindingFlags.NonPublic | BindingFlags.Instance);

        static readonly FieldInfo _prefix =
            typeof(ScoreTextBinder).GetField("prefix",
                BindingFlags.NonPublic | BindingFlags.Instance);

        static readonly FieldInfo _legacyText =
            typeof(ScoreTextBinder).GetField("scoreTextLegacy",
                BindingFlags.NonPublic | BindingFlags.Instance);

        [SetUp]
        public void SetUp()
        {
            BrushingTestHelpers.CreateScoreManager("Score");

            _binderGo = new GameObject("ScoreTextBinder");
            _text = _binderGo.AddComponent<Text>();
            _binder = _binderGo.AddComponent<ScoreTextBinder>();
            _prefix.SetValue(_binder, "Pts: ");
            _legacyText.SetValue(_binder, _text);
        }

        [TearDown]
        public void TearDown()
        {
            BrushingTestHelpers.ClearScoreManagerSingleton();
            Object.DestroyImmediate(_binderGo);
        }

        // UNIT-BRUSH-26a: HandleScoreChanged formatea con prefijo
        [Test]
        public void HandleScoreChanged_FormateaConPrefijo()
        {
            _handleScoreChanged.Invoke(_binder, new object[] { 150 });

            Assert.AreEqual("Pts: 150", _text.text);
        }

        // UNIT-BRUSH-26b: Referencia legacy asignada al Text del mismo objeto
        [Test]
        public void Awake_AsignaTextDelMismoObjeto()
        {
            Assert.AreSame(_text, _legacyText.GetValue(_binder));
        }
    }
}
