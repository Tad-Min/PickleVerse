using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using PickleVerse.Shop;
using UnityEngine;

namespace PickleVerse.Tests
{
    public sealed class PaddleEquipmentTests
    {
        sealed class Memory:IEconomyStorage
        {
            public string json="";public bool fail;
            /// <summary>Read the memory.</summary>
            public string Read()=>json;
            /// <summary>Write the memory.</summary>
            public void Write(string value){if(fail)throw new IOException("Save failed");json=value;}
        }
        ShopCatalog catalog;Memory memory;LocalPlayerEconomy service;
        /// <summary>Prepare the scene objects and state for the paddle equipment test fixture.</summary>
        [SetUp] public void Setup()
        {
            catalog=ScriptableObject.CreateInstance<ShopCatalog>();catalog.defaultPaddle=new PaddleOffer{id=ShopCatalog.DefaultPaddleId};
            catalog.paddles=new[]{new PaddleOffer{id="gem",elitePrice=650},new PaddleOffer{id="thot",tokenpadPrice=900,elitePrice=250}};
            memory=new Memory{json=JsonUtility.ToJson(new PlayerEconomyState{tokenpad=1000,elite=1000})};service=new LocalPlayerEconomy(catalog,memory);
        }
        /// <summary>Release the scene objects and state created by the paddle equipment test fixture.</summary>
        [TearDown] public void Cleanup(){Object.DestroyImmediate(catalog);}
        /// <summary>Verify that default is always owned without purchase.</summary>
        [Test] public async Task DefaultIsAlwaysOwnedWithoutPurchase()
        {var state=await service.ReadAsync();Assert.That(state.Owns(ShopCatalog.DefaultPaddleId));Assert.That(state.equippedPaddle,Is.EqualTo(ShopCatalog.DefaultPaddleId));Assert.That((await service.PurchaseAsync(ShopCatalog.DefaultPaddleId,ShopCurrency.Elite,"default")).status,Is.EqualTo(PurchaseStatus.AlreadyOwned));}
        /// <summary>Verify that unowned and unknown cannot equip.</summary>
        [Test] public async Task UnownedAndUnknownCannotEquip()
        {string before=memory.json;Assert.That(await service.EquipPaddleAsync("gem"),Is.EqualTo(EquipStatus.NotOwned));Assert.That(await service.EquipPaddleAsync("unknown"),Is.EqualTo(EquipStatus.InvalidItem));Assert.That(memory.json,Is.EqualTo(before));}
        /// <summary>Verify that equip persists and does not spend money.</summary>
        [Test] public async Task EquipPersistsAndDoesNotSpendMoney()
        {
            await service.PurchaseAsync("gem",ShopCurrency.Elite,"buy");var before=await service.ReadAsync();
            Assert.That(await service.EquipPaddleAsync("gem"),Is.EqualTo(EquipStatus.Success));service=new LocalPlayerEconomy(catalog,memory);var after=await service.ReadAsync();
            Assert.That(after.equippedPaddle,Is.EqualTo("gem"));Assert.That(after.elite,Is.EqualTo(before.elite));Assert.That(after.tokenpad,Is.EqualTo(before.tokenpad));Assert.That(after.purchases.Count,Is.EqualTo(1));
            Assert.That(await service.EquipPaddleAsync("gem"),Is.EqualTo(EquipStatus.AlreadyEquipped));Assert.That(await service.EquipPaddleAsync(ShopCatalog.DefaultPaddleId),Is.EqualTo(EquipStatus.Success));
        }
        /// <summary>Verify that legacy wallet keeps balances ownership and receipts.</summary>
        [Test] public async Task LegacyWalletKeepsBalancesOwnershipAndReceipts()
        {
            memory.json="{\"version\":1,\"tokenpad\":432,\"elite\":350,\"owned\":[\"gem\"],\"rewardedMatches\":[\"match1\"],\"purchases\":[{\"requestId\":\"receipt1\",\"itemId\":\"gem\",\"currency\":1}]}";
            service=new LocalPlayerEconomy(catalog,memory);var state=await service.ReadAsync();Assert.That(state.equippedPaddle,Is.EqualTo(ShopCatalog.DefaultPaddleId));Assert.That(state.tokenpad,Is.EqualTo(432));Assert.That(state.elite,Is.EqualTo(350));Assert.That(state.owned,Does.Contain("gem"));Assert.That(state.rewardedMatches,Does.Contain("match1"));Assert.That(state.purchases[0].requestId,Is.EqualTo("receipt1"));
        }
        /// <summary>Verify that invalid saved equipment falls back.</summary>
        [TestCase("unknown")] [TestCase("thot")] public async Task InvalidSavedEquipmentFallsBack(string id)
        {memory.json=JsonUtility.ToJson(new PlayerEconomyState{tokenpad=432,elite=350,equippedPaddle=id});service=new LocalPlayerEconomy(catalog,memory);Assert.That((await service.ReadAsync()).equippedPaddle,Is.EqualTo(ShopCatalog.DefaultPaddleId));}
        /// <summary>Verify that save failure keeps previous equipment.</summary>
        [Test] public async Task SaveFailureKeepsPreviousEquipment()
        {await service.PurchaseAsync("gem",ShopCurrency.Elite,"buy");memory.fail=true;try{await service.EquipPaddleAsync("gem");Assert.Fail();}catch(IOException){}Assert.That((await service.ReadAsync()).equippedPaddle,Is.EqualTo(ShopCatalog.DefaultPaddleId));}
        /// <summary>Verify behavior for default belongs to collection only in the paddle equipment.</summary>
        [Test] public void DefaultBelongsToCollectionOnly()
        {Assert.That(catalog.CollectionItems.Length,Is.EqualTo(3));Assert.That(catalog.paddles.Length,Is.EqualTo(2));Assert.That(catalog.CollectionItems[0].id,Is.EqualTo(ShopCatalog.DefaultPaddleId));}
    }
}
