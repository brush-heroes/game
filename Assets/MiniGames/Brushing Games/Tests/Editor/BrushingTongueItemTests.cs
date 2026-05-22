using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Reflection;
using System.Text.RegularExpressions;

namespace BrushHeroes.BrushingGames.Tests
{
    // UNIT-BRUSH-16: Selección suciedad/higiene
    [TestFixture]
    public class BrushingTongueItemTests
    {
        GameObject _mgrGo, _itemGo;
        TongueGameManager _manager;
        BrushingTongueItem _item;

        [SetUp]
        public void SetUp()
        {
            _mgrGo   = new GameObject("TongueGameManager");
            _manager = _mgrGo.AddComponent<TongueGameManager>();

            _itemGo = new GameObject("BrushingTongueItem");
            _item   = _itemGo.AddComponent<BrushingTongueItem>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mgrGo);
            if (_itemGo != null) Object.DestroyImmediate(_itemGo);
        }

        // UNIT-BRUSH-16a: isDirt=true → Select() llama RemoveDirt (decrementa remainingDirt)
        [Test]
        public void Select_IsDirtTrue_LlamaRemoveDirt()
        {
            _item.Init(null, _manager);
            _item.isDirt = true;

            var remainingField = typeof(TongueGameManager)
                .GetField("remainingDirt", BindingFlags.NonPublic | BindingFlags.Instance);
            var gameActiveField = typeof(TongueGameManager)
                .GetField("gameActive", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(remainingField);
            Assert.IsNotNull(gameActiveField);

            gameActiveField.SetValue(_manager, true);
            remainingField.SetValue(_manager, 3);

            int antes = (int)remainingField.GetValue(_manager);

            LogAssert.Expect(LogType.Error,
                new Regex("Destroy may not be called from edit mode"));

            _item.Select();

            int despues = (int)remainingField.GetValue(_manager);

            Assert.Less(despues, antes,
                "Select(isDirt=true) debe llamar RemoveDirt y decrementar remainingDirt");

            if (_itemGo != null)
            {
                Object.DestroyImmediate(_itemGo);
                _itemGo = null;
            }
        }

        // UNIT-BRUSH-16b: isDirt=false → Select() llama ClickedHygieneItem (NO decrementa remainingDirt)
        [Test]
        public void Select_IsDirtFalse_LlamaClickedHygieneItem()
        {
            _item.Init(null, _manager);
            _item.isDirt = false;

            var remainingField = typeof(TongueGameManager)
                .GetField("remainingDirt", BindingFlags.NonPublic | BindingFlags.Instance);

            int antes = remainingField != null ? (int)remainingField.GetValue(_manager) : 0;

            _item.Select();

            int despues = remainingField != null ? (int)remainingField.GetValue(_manager) : 0;

            Assert.AreEqual(antes, despues,
                "Select(isDirt=false) NO debe llamar RemoveDirt");
        }
    }
}
