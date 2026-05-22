using NUnit.Framework;
using UnityEngine;
using System.Reflection;

namespace BrushHeroes.BrushingGames.Tests
{
    // UNIT-BRUSH-22: Sub-zonas de dirección y prioridad de solapamiento
    [TestFixture]
    public class BrushDirectionZoneTests
    {
        GameObject _go;
        BrushDirectionZone _zone;

        static readonly MethodInfo _reset =
            typeof(BrushDirectionZone).GetMethod("Reset", BindingFlags.NonPublic | BindingFlags.Instance);

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("BrushDirectionZone");
            _zone = _go.AddComponent<BrushDirectionZone>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        // UNIT-BRUSH-22a: BrushDirectionSubZone tiene Left, Right y Front
        [Test]
        public void SubZoneEnum_TieneTresValores()
        {
            Assert.AreEqual(3, System.Enum.GetValues(typeof(BrushDirectionSubZone)).Length);
        }

        // UNIT-BRUSH-22b: zoneType y subZone persisten al asignarse
        [Test]
        public void ZoneTypeYSubZone_Asignados_Persisten()
        {
            _zone.zoneType = ZoneType.Outside;
            _zone.subZone = BrushDirectionSubZone.Front;

            Assert.AreEqual(ZoneType.Outside, _zone.zoneType);
            Assert.AreEqual(BrushDirectionSubZone.Front, _zone.subZone);
        }

        // UNIT-BRUSH-22c: Reset con Front asigna overlapPriority 10
        [Test]
        public void Reset_SubZoneFront_PrioridadEs10()
        {
            _zone.subZone = BrushDirectionSubZone.Front;
            _reset.Invoke(_zone, null);

            Assert.AreEqual(10, _zone.overlapPriority);
        }

        // UNIT-BRUSH-22d: Reset con lateral asigna overlapPriority 5
        [Test]
        public void Reset_SubZoneLeft_PrioridadEs5()
        {
            _zone.subZone = BrushDirectionSubZone.Left;
            _reset.Invoke(_zone, null);

            Assert.AreEqual(5, _zone.overlapPriority);
        }
    }
}
