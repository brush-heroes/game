using NUnit.Framework;
using UnityEngine;
using System.Reflection;

namespace BrushHeroes.BrushingGames.Tests
{
    // UNIT-BRUSH-24: Puntaje global, umbral de éxito y penalizaciones
    [TestFixture]
    public class BrushingScoreManagerTests
    {
        BrushingScoreManager _score;

        static readonly FieldInfo _successThreshold =
            typeof(BrushingScoreManager).GetField("successScoreThreshold",
                BindingFlags.NonPublic | BindingFlags.Instance);

        [SetUp]
        public void SetUp()
        {
            _score = BrushingTestHelpers.CreateScoreManager();
        }

        [TearDown]
        public void TearDown()
        {
            BrushingTestHelpers.ClearScoreManagerSingleton();
        }

        // UNIT-BRUSH-24a: Awake asigna el singleton
        [Test]
        public void Awake_AsignaInstance()
        {
            Assert.IsNotNull(_score);
            Assert.IsNotNull(BrushingScoreManager.Instance,
                "Awake debe registrar el singleton");
            Assert.AreSame(_score, BrushingScoreManager.Instance,
                "Instance debe apuntar al componente creado en este test");
        }

        // UNIT-BRUSH-24b: AddPoints incrementa CurrentScore y dispara ScoreChanged
        [Test]
        public void AddPoints_IncrementaYDisparaEvento()
        {
            int reported = -1;
            _score.ScoreChanged += v => reported = v;

            _score.AddPoints(25, showFeedback: false);

            Assert.AreEqual(25, _score.CurrentScore);
            Assert.AreEqual(25, reported);
        }

        // UNIT-BRUSH-24c: RemovePoints no baja de cero
        [Test]
        public void RemovePoints_NoBajaDeCero()
        {
            _score.AddPoints(10, showFeedback: false);
            _score.RemovePoints(50, showFeedback: false);

            Assert.AreEqual(0, _score.CurrentScore);
        }

        // UNIT-BRUSH-24d: ResetScore restablece el valor indicado
        [Test]
        public void ResetScore_RestableceValor()
        {
            _score.AddPoints(100, showFeedback: false);
            _score.ResetScore(42);

            Assert.AreEqual(42, _score.CurrentScore);
        }

        // UNIT-BRUSH-24e: HasMetSuccessScore requiere superar el umbral (no igualar)
        [Test]
        public void HasMetSuccessScore_SuperaUmbral_DevuelveTrue()
        {
            _successThreshold.SetValue(_score, 100);
            _score.ResetScore(100);
            Assert.IsFalse(_score.HasMetSuccessScore());

            _score.AddPoints(1, showFeedback: false);
            Assert.IsTrue(_score.HasMetSuccessScore());
        }

        // UNIT-BRUSH-24f: ApplyPenaltyForTongueStage2GoodItem resta puntos configurados
        [Test]
        public void ApplyPenaltyForTongueStage2GoodItem_RestaPuntos()
        {
            _score.ResetScore(100);
            _score.ApplyPenaltyForTongueStage2GoodItem();

            Assert.Less(_score.CurrentScore, 100);
        }

        // UNIT-BRUSH-24g: Idle timeout con higiene perdida resta más que el caso normal
        [Test]
        public void ApplyPenaltyForTongueStage2IdleTimeout_TodoHigiene_RestaMas()
        {
            _score.ResetScore(500);
            _score.ApplyPenaltyForTongueStage2IdleTimeout(allHygieneLost: false);
            int trasParcial = _score.CurrentScore;

            _score.ResetScore(500);
            _score.ApplyPenaltyForTongueStage2IdleTimeout(allHygieneLost: true);
            int trasTotal = _score.CurrentScore;

            Assert.Less(trasTotal, trasParcial,
                "Perder toda la higiene debe penalizar más que una sola unidad");
        }
    }
}
