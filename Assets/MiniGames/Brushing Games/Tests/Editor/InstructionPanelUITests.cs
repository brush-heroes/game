using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;

namespace BrushHeroes.BrushingGames.Tests
{
    // UNIT-BRUSH-27: Panel de instrucciones y callback de continuar
    [TestFixture]
    public class InstructionPanelUITests
    {
        GameObject _go;
        InstructionPanelUI _ui;

        static readonly MethodInfo _handleContinue =
            typeof(InstructionPanelUI).GetMethod("HandleContinueClicked",
                BindingFlags.NonPublic | BindingFlags.Instance);

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("InstructionPanel");
            _ui = _go.AddComponent<InstructionPanelUI>();
            _ui.panelRoot = _go;
            _go.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        // UNIT-BRUSH-27a: Show activa el panel
        [Test]
        public void Show_ActivaPanel()
        {
            _ui.Show("Instrucción de prueba", null);

            Assert.IsTrue(_go.activeSelf);
        }

        // UNIT-BRUSH-27b: Hide desactiva el panel
        [Test]
        public void Hide_DesactivaPanel()
        {
            _go.SetActive(true);
            _ui.Hide();

            Assert.IsFalse(_go.activeSelf);
        }

        // UNIT-BRUSH-27c: HandleContinueClicked invoca callback y oculta panel
        [Test]
        public void HandleContinueClicked_InvocaCallbackYOculta()
        {
            bool called = false;
            _ui.Show("Msg", () => called = true);
            _handleContinue.Invoke(_ui, null);

            Assert.IsTrue(called);
            Assert.IsFalse(_go.activeSelf);
        }
    }
}
