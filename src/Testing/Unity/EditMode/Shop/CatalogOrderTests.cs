using NUnit.Framework;
using UnityEngine;
using PickleVerse.Shop;

namespace PickleVerse.Tests
{
    public sealed class CatalogOrderTests
    {
        /// <summary>Verify that newest product does not depend on catalog position.</summary>
        [Test] public void NewestProductDoesNotDependOnCatalogPosition()
        {var c=ScriptableObject.CreateInstance<ShopCatalog>();try{c.paddles=new[]{new PaddleOffer{releaseOrder=5},new PaddleOffer{releaseOrder=20},new PaddleOffer{releaseOrder=9}};Assert.That(c.NewestFirst(),Is.EqualTo(new[]{1,2,0}));}finally{Object.DestroyImmediate(c);}}
        /// <summary>Verify that equal release order keeps stable catalog order.</summary>
        [Test] public void EqualReleaseOrderKeepsStableCatalogOrder()
        {var c=ScriptableObject.CreateInstance<ShopCatalog>();try{c.paddles=new[]{new PaddleOffer{releaseOrder=5},new PaddleOffer{releaseOrder=5}};Assert.That(c.NewestFirst(),Is.EqualTo(new[]{0,1}));}finally{Object.DestroyImmediate(c);}}
        /// <summary>Verify that empty catalog has no featured product.</summary>
        [Test] public void EmptyCatalogHasNoFeaturedProduct()
        {var c=ScriptableObject.CreateInstance<ShopCatalog>();try{c.paddles=System.Array.Empty<PaddleOffer>();Assert.That(c.NewestFirst(),Is.Empty);}finally{Object.DestroyImmediate(c);}}
    }
}
