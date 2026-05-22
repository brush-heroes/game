using NUnit.Framework;
using UnityEngine;
using System.Reflection;

namespace BrushHeroes.BrushingGames.Tests
{
    // UNIT-BRUSH-23: Limpieza de estado y habilitación de zonas de dirección
    [TestFixture]
    public class BrushDirectionZoneDetectorTests
    {
        GameObject _mgrGo;
        GameObject _detectorGo;
        BrushGameManager _mgr;
        BrushDirectionZoneDetector _detector;

        static readonly MethodInfo _mgrAwake =
            typeof(BrushGameManager).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);

        static readonly FieldInfo _currentDirectionZone =
            typeof(BrushDirectionZoneDetector).GetField("currentDirectionZone",
                BindingFlags.NonPublic | BindingFlags.Instance);

        [SetUp]
        public void SetUp()
        {
            BrushGameManager.Instance = null;

            _mgrGo = new GameObject("BrushGameManager");
            _mgr = _mgrGo.AddComponent<BrushGameManager>();
            _mgr.autoStart = false;
            _mgrAwake.Invoke(_mgr, null);

            _detectorGo = new GameObject("BrushDirectionZoneDetector");
            _detectorGo.AddComponent<BoxCollider2D>();
            _detectorGo.AddComponent<BrushController>();
            _detector = _detectorGo.AddComponent<BrushDirectionZoneDetector>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mgrGo);
            Object.DestroyImmediate(_detectorGo);
            BrushGameManager.Instance = null;
        }

        // UNIT-BRUSH-23a: ClearCurrentZone deja currentDirectionZone en null
        [Test]
        public void ClearCurrentZone_LimpiaZonaActiva()
        {
            _currentDirectionZone?.SetValue(_detector, new GameObject().AddComponent<BrushDirectionZone>());

            _detector.ClearCurrentZone();

            Assert.IsNull(_currentDirectionZone.GetValue(_detector));
        }

        // UNIT-BRUSH-23b: ClearAllDetectors limpia todos los detectores de la escena
        [Test]
        public void ClearAllDetectors_LimpiaTodosLosDetectores()
        {
            var zone = new GameObject("Zone").AddComponent<BrushDirectionZone>();
            _currentDirectionZone.SetValue(_detector, zone);

            BrushDirectionZoneDetector.ClearAllDetectors();

            Assert.IsNull(_currentDirectionZone.GetValue(_detector));
            Object.DestroyImmediate(zone.gameObject);
        }

        // UNIT-BRUSH-23c: Con zonas desactivadas en el manager, AreDirectionZonesActive es false
        [Test]
        public void AreDirectionZonesActive_TrasDesactivar_EsFalse()
        {
            _mgr.DeactivateAllZoneGroups();

            Assert.IsFalse(_mgr.AreDirectionZonesActive());
        }

        // UNIT-BRUSH-23d: ActivateZonesForCurrentPhase habilita zonas cuando hay grupo asignado
        [Test]
        public void ActivateZonesForCurrentPhase_ConGrupoAsignado_HabilitaZonas()
        {
            var group = new GameObject("ChewingRightZones");
            _mgr.chewingRightZonesGroup = group;
            _mgr.currentType = ZoneType.Chewing;
            _mgr.currentSide = ZoneSide.Right;

            _mgr.ActivateZonesForCurrentPhase();

            Assert.IsTrue(_mgr.AreDirectionZonesActive());
            Assert.IsTrue(group.activeSelf);
        }
    }
}
