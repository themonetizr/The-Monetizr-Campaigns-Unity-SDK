using System.Collections;
using Monetizr.SDK.Utils;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Monetizr.Tests
{
    /// <summary>
    /// The teaser's shine animation scrolls a texture offset. It must animate its own copy of the material:
    /// changing the shared MonetizrTeaser material changes the asset on disk and every other teaser.
    /// </summary>
    public class MaterialAnimatorTests
    {
        private const string OffsetProperty = "_DetailTex";

        private Material sharedMaterial;
        private Vector2 originalOffset;
        private GameObject teaserObject;

        [SetUp]
        public void SetUp ()
        {
            sharedMaterial = Resources.Load<Material>("MonetizrTeaser");
            Assert.IsNotNull(sharedMaterial, "Resources/MonetizrTeaser.mat not found.");
            originalOffset = sharedMaterial.GetTextureOffset(OffsetProperty);
        }

        [TearDown]
        public void TearDown ()
        {
            if (teaserObject != null) Object.Destroy(teaserObject);
            sharedMaterial.SetTextureOffset(OffsetProperty, originalOffset);
        }

        [UnityTest]
        public IEnumerator Animation_LeavesTheSharedMaterialUntouched ()
        {
            teaserObject = new GameObject("Teaser (Test)", typeof(RectTransform), typeof(Image));
            Image image = teaserObject.GetComponent<Image>();
            image.material = sharedMaterial;
            MaterialAnimator animator = teaserObject.AddComponent<MaterialAnimator>();
            animator.image = image;
            animator.StartAnimation();

            for (int frame = 0; frame < 5; frame++) yield return null;

            Assert.AreEqual(originalOffset, sharedMaterial.GetTextureOffset(OffsetProperty), "The shared material was animated.");
            Assert.AreNotSame(sharedMaterial, image.material);
            Assert.AreNotEqual(originalOffset, image.material.GetTextureOffset(OffsetProperty), "The teaser did not animate.");
        }
    }
}
