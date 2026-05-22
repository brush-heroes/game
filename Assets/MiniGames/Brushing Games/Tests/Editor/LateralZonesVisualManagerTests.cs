using NUnit.Framework;
using UnityEngine;
using System.Reflection;

namespace BrushHeroes.BrushingGames.Tests
{
    // UNIT-BRUSH-28: Sprites sucio/limpio en fases laterales según puntaje
    [TestFixture]
    public class LateralZonesVisualManagerTests
    {
        GameObject _mgrGo;
        GameObject _rendererGo;
        BrushingScoreManager _score;
        LateralZonesVisualManager _visual;
        LateralZoneVisualEntry _entry;
        SpriteRenderer _renderer;
        Sprite _dirty;
        Sprite _clean;
        Texture2D _tex;

        static readonly MethodInfo _handleScoreChanged =
            typeof(LateralZonesVisualManager).GetMethod("HandleScoreChanged",
                BindingFlags.NonPublic | BindingFlags.Instance);

        static readonly FieldInfo _outsideRight =
            typeof(LateralZonesVisualManager).GetField("outsideRight",
                BindingFlags.NonPublic | BindingFlags.Instance);

        static readonly FieldInfo _pointsRequired =
            typeof(LateralZonesVisualManager).GetField("pointsRequired",
                BindingFlags.NonPublic | BindingFlags.Instance);

        static readonly FieldInfo _isClean =
            typeof(LateralZonesVisualManager).GetField("isCleanForActivePhase",
                BindingFlags.NonPublic | BindingFlags.Instance);

        [SetUp]
        public void SetUp()
        {
            _tex = new Texture2D(2, 2);
            _dirty = Sprite.Create(_tex, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
            _clean = Sprite.Create(_tex, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
            _dirty.name = "Dirty";
            _clean.name = "Clean";

            _score = BrushingTestHelpers.CreateScoreManager("Score");

            _rendererGo = new GameObject("TeethRenderer");
            _renderer = _rendererGo.AddComponent<SpriteRenderer>();

            _entry = new LateralZoneVisualEntry
            {
                teethRenderer = _renderer,
                dirtySprite = _dirty,
                cleanSprite = _clean
            };

            _mgrGo = new GameObject("LateralVisual");
            _visual = _mgrGo.AddComponent<LateralZonesVisualManager>();
            _outsideRight.SetValue(_visual, _entry);
            _pointsRequired.SetValue(_visual, 80);
        }

        [TearDown]
        public void TearDown()
        {
            BrushingTestHelpers.ClearScoreManagerSingleton();
            Object.DestroyImmediate(_rendererGo);
            Object.DestroyImmediate(_mgrGo);
            Object.DestroyImmediate(_dirty);
            Object.DestroyImmediate(_clean);
            Object.DestroyImmediate(_tex);
        }

        // UNIT-BRUSH-28a: BeginPhase aplica sprite sucio
        [Test]
        public void BeginPhase_AplicaSpriteSucio()
        {
            _score.ResetScore(0);
            _visual.BeginPhase(LateralVisualPhase.OutsideRight);

            Assert.AreSame(_dirty, _renderer.sprite);
        }

        // UNIT-BRUSH-28b: SetClean en entrada cambia a sprite limpio
        [Test]
        public void SetClean_CambiaASpriteLimpio()
        {
            _entry.SetDirty();
            _entry.SetClean();

            Assert.AreSame(_clean, _renderer.sprite);
        }

        // UNIT-BRUSH-28c: Al ganar puntos suficientes en la fase, cambia a limpio
        [Test]
        public void HandleScoreChanged_PuntosSuficientes_CambiaALimpio()
        {
            _score.ResetScore(0);
            _visual.BeginPhase(LateralVisualPhase.OutsideRight);

            _score.AddPoints(80, showFeedback: false);
            _handleScoreChanged.Invoke(_visual, new object[] { _score.CurrentScore });

            Assert.AreSame(_clean, _renderer.sprite);
            Assert.IsTrue((bool)_isClean.GetValue(_visual));
        }

        // UNIT-BRUSH-28d: EndPhase con fase distinta no altera el seguimiento activo
        [Test]
        public void EndPhase_FaseDistinta_NoCancelaFaseActiva()
        {
            _score.ResetScore(0);
            _visual.BeginPhase(LateralVisualPhase.OutsideRight);
            _visual.EndPhase(LateralVisualPhase.InsideRight);

            _score.AddPoints(80, showFeedback: false);
            _handleScoreChanged.Invoke(_visual, new object[] { _score.CurrentScore });

            Assert.AreSame(_clean, _renderer.sprite);
        }
    }
}
