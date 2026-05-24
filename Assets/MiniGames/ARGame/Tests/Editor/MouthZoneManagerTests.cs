using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace BrushHeroes.ARGame.Tests
{
    /// <summary>
    /// Tests for MouthZoneManager — verifies that each MouthZone maps to its expected
    /// set of reference Transforms (built from the 20 anchor points inside FacePrefab).
    /// </summary>
    public class MouthZoneManagerTests
    {
        GameObject _root;
        MouthZoneManager _manager;

        // 8 arch corners
        Transform _upperLeft, _upperRight, _upperFrontLeft, _upperFrontRight;
        Transform _lowerLeft, _lowerRight, _lowerFrontLeft, _lowerFrontRight;

        // 4 upper surface points
        Transform _upperLeftSurface, _upperRightSurface, _upperFrontLeftSurface, _upperFrontRightSurface;

        // 4 lower surface points
        Transform _lowerLeftSurface, _lowerRightSurface, _lowerFrontLeftSurface, _lowerFrontRightSurface;

        // 4 tongue points
        Transform _tongue1, _tongue2, _tongue3, _tongue4;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("MouthZoneManagerTestRoot");
            _manager = _root.AddComponent<MouthZoneManager>();

            _upperLeft       = MakeChild("UL");
            _upperRight      = MakeChild("UR");
            _upperFrontLeft  = MakeChild("UFL");
            _upperFrontRight = MakeChild("UFR");
            _lowerLeft       = MakeChild("LL");
            _lowerRight      = MakeChild("LR");
            _lowerFrontLeft  = MakeChild("LFL");
            _lowerFrontRight = MakeChild("LFR");

            _upperLeftSurface       = MakeChild("ULS");
            _upperRightSurface      = MakeChild("URS");
            _upperFrontLeftSurface  = MakeChild("UFLS");
            _upperFrontRightSurface = MakeChild("UFRS");

            _lowerLeftSurface       = MakeChild("LLS");
            _lowerRightSurface      = MakeChild("LRS");
            _lowerFrontLeftSurface  = MakeChild("LFLS");
            _lowerFrontRightSurface = MakeChild("LFRS");

            _tongue1 = MakeChild("T1");
            _tongue2 = MakeChild("T2");
            _tongue3 = MakeChild("T3");
            _tongue4 = MakeChild("T4");

            // Inject the 20 private serialized Transforms via reflection.
            SetField("upperLeft",       _upperLeft);
            SetField("upperRight",      _upperRight);
            SetField("upperFrontLeft",  _upperFrontLeft);
            SetField("upperFrontRight", _upperFrontRight);
            SetField("lowerLeft",       _lowerLeft);
            SetField("lowerRight",      _lowerRight);
            SetField("lowerFrontLeft",  _lowerFrontLeft);
            SetField("lowerFrontRight", _lowerFrontRight);

            SetField("upperLeftSurface",       _upperLeftSurface);
            SetField("upperRightSurface",      _upperRightSurface);
            SetField("upperFrontLeftSurface",  _upperFrontLeftSurface);
            SetField("upperFrontRightSurface", _upperFrontRightSurface);

            SetField("lowerLeftSurface",       _lowerLeftSurface);
            SetField("lowerRightSurface",      _lowerRightSurface);
            SetField("lowerFrontLeftSurface",  _lowerFrontLeftSurface);
            SetField("lowerFrontRightSurface", _lowerFrontRightSurface);

            SetField("tongue1", _tongue1);
            SetField("tongue2", _tongue2);
            SetField("tongue3", _tongue3);
            SetField("tongue4", _tongue4);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        Transform MakeChild(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform);
            return go.transform;
        }

        void SetField(string name, Transform value)
        {
            FieldInfo f = typeof(MouthZoneManager).GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(f, $"Campo privado '{name}' no encontrado en MouthZoneManager.");
            f.SetValue(_manager, value);
        }

        // ── Side zones (exterior and interior share their 2 arch corners) ───────

        [Test]
        public void LowerExteriorLeft_ReturnsLowerLeftAndLowerFrontLeft()
        {
            CollectionAssert.AreEqual(
                new[] { _lowerLeft, _lowerFrontLeft },
                _manager.GetTransformsForZone(MouthZone.LowerExteriorLeft));
        }

        [Test]
        public void LowerInteriorLeft_SharesPointsWithExterior()
        {
            CollectionAssert.AreEqual(
                _manager.GetTransformsForZone(MouthZone.LowerExteriorLeft),
                _manager.GetTransformsForZone(MouthZone.LowerInteriorLeft));
        }

        [Test]
        public void LowerExteriorRight_ReturnsLowerRightAndLowerFrontRight()
        {
            CollectionAssert.AreEqual(
                new[] { _lowerRight, _lowerFrontRight },
                _manager.GetTransformsForZone(MouthZone.LowerExteriorRight));
        }

        [Test]
        public void UpperExteriorLeft_ReturnsUpperLeftAndUpperFrontLeft()
        {
            CollectionAssert.AreEqual(
                new[] { _upperLeft, _upperFrontLeft },
                _manager.GetTransformsForZone(MouthZone.UpperExteriorLeft));
        }

        [Test]
        public void UpperInteriorRight_SharesPointsWithExterior()
        {
            CollectionAssert.AreEqual(
                _manager.GetTransformsForZone(MouthZone.UpperExteriorRight),
                _manager.GetTransformsForZone(MouthZone.UpperInteriorRight));
        }

        // ── Surface zones (4 points each) ───────────────────────────────────────

        [Test]
        public void UpperSurface_ReturnsFourUpperSurfacePoints()
        {
            var pts = _manager.GetTransformsForZone(MouthZone.UpperSurface);
            Assert.AreEqual(4, pts.Length);
            var set = new HashSet<Transform>(pts);
            Assert.IsTrue(set.Contains(_upperLeftSurface));
            Assert.IsTrue(set.Contains(_upperRightSurface));
            Assert.IsTrue(set.Contains(_upperFrontLeftSurface));
            Assert.IsTrue(set.Contains(_upperFrontRightSurface));
        }

        [Test]
        public void LowerSurface_ReturnsFourLowerSurfacePoints()
        {
            var pts = _manager.GetTransformsForZone(MouthZone.LowerSurface);
            Assert.AreEqual(4, pts.Length);
            var set = new HashSet<Transform>(pts);
            Assert.IsTrue(set.Contains(_lowerLeftSurface));
            Assert.IsTrue(set.Contains(_lowerRightSurface));
            Assert.IsTrue(set.Contains(_lowerFrontLeftSurface));
            Assert.IsTrue(set.Contains(_lowerFrontRightSurface));
        }

        // ── Tongue zone (4 points) ──────────────────────────────────────────────

        [Test]
        public void Tongue_ReturnsFourTonguePoints()
        {
            var pts = _manager.GetTransformsForZone(MouthZone.Tongue);
            Assert.AreEqual(4, pts.Length);
            var set = new HashSet<Transform>(pts);
            Assert.IsTrue(set.Contains(_tongue1));
            Assert.IsTrue(set.Contains(_tongue2));
            Assert.IsTrue(set.Contains(_tongue3));
            Assert.IsTrue(set.Contains(_tongue4));
        }

        // ── Backward-compat single-Transform API ────────────────────────────────

        [Test]
        public void GetTransformForZone_ReturnsFirstPointOfMultiPointZone()
        {
            Assert.AreSame(
                _manager.GetTransformsForZone(MouthZone.UpperSurface)[0],
                _manager.GetTransformForZone(MouthZone.UpperSurface));
        }

        [Test]
        public void GetZoneTransform_IsAliasOfGetTransformForZone()
        {
            foreach (MouthZone zone in System.Enum.GetValues(typeof(MouthZone)))
            {
                Assert.AreSame(
                    _manager.GetTransformForZone(zone),
                    _manager.GetZoneTransform(zone),
                    $"Mismatch entre los dos métodos para la zona {zone}.");
            }
        }

        // ── All 11 zones return non-empty ──────────────────────────────────────

        [Test]
        public void AllElevenZones_ReturnNonEmptyTransformList()
        {
            int totalZones = System.Enum.GetValues(typeof(MouthZone)).Length;
            Assert.AreEqual(11, totalZones);
            foreach (MouthZone zone in System.Enum.GetValues(typeof(MouthZone)))
            {
                var pts = _manager.GetTransformsForZone(zone);
                Assert.IsNotNull(pts, $"Zona {zone} devolvió null.");
                Assert.Greater(pts.Length, 0, $"Zona {zone} no tiene puntos de referencia.");
            }
        }
    }
}
