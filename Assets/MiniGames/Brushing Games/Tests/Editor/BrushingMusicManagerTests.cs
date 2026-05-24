using NUnit.Framework;
using UnityEngine;
using System.Reflection;

namespace BrushHeroes.BrushingGames.Tests
{
    // UNIT-BRUSH-29: Música de fondo del minijuego Brushing
    [TestFixture]
    public class BrushingMusicManagerTests
    {
        GameObject _go;
        BrushingMusicManager _music;
        AudioSource _source;

        static readonly MethodInfo _awake =
            typeof(BrushingMusicManager).GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);

        static readonly PropertyInfo _instanceProp =
            typeof(BrushingMusicManager).GetProperty("Instance",
                BindingFlags.Public | BindingFlags.Static);

        static void ClearMusicInstance()
        {
            var managers = Object.FindObjectsOfType<BrushingMusicManager>(true);
            for (int i = 0; i < managers.Length; i++)
            {
                if (managers[i] != null)
                    Object.DestroyImmediate(managers[i].gameObject);
            }

            _instanceProp?.SetValue(null, null);
        }

        [SetUp]
        public void SetUp()
        {
            ClearMusicInstance();

            _go = new GameObject("BrushingMusicManager");
            _source = _go.AddComponent<AudioSource>();
            _music = _go.AddComponent<BrushingMusicManager>();

            // En Edit Mode Awake no siempre corre al AddComponent; invocarlo como en otros tests del proyecto.
            _awake.Invoke(_music, null);
        }

        [TearDown]
        public void TearDown()
        {
            BrushingMusicManager.StopAndClear();
            ClearMusicInstance();
        }

        // UNIT-BRUSH-29a: Awake deja el AudioSource en loop
        [Test]
        public void Awake_AudioSource_EstaEnLoop()
        {
            Assert.IsNotNull(_music);
            Assert.AreSame(_music, BrushingMusicManager.Instance);
            Assert.IsTrue(_source.loop);
            Assert.IsFalse(_source.playOnAwake);
        }

        // UNIT-BRUSH-29b: StopAndClear no lanza si no hay instancia
        [Test]
        public void StopAndClear_SinInstancia_NoLanza()
        {
            ClearMusicInstance();
            _go = null;

            Assert.DoesNotThrow(() => BrushingMusicManager.StopAndClear());
        }

        // UNIT-BRUSH-29c: SetVolume clamp entre 0 y 1
        [Test]
        public void SetVolume_ValorAlto_SeClampeaAUno()
        {
            _music.SetVolume(0.3f);
            _music.SetVolume(2f);

            Assert.AreEqual(1f, _source.volume, 0.001f);
        }
    }
}
