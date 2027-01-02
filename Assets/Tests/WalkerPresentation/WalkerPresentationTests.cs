using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Survive.Tests.WalkerPresentation
{
    public sealed class WalkerPresentationTests
    {
        private GameObject _walker;
        private GameObject _stop;
        private SpriteRenderer _visual;
        private Enemies.ZombieMovement _movement;
        private Enemies.WalkerPresentation _presentation;

        [SetUp]
        public void SetUp()
        {
            _walker = new GameObject("Walker");
            _walker.SetActive(false);
            _stop = new GameObject("Barricade stop");
            _stop.transform.position = Vector3.left;

            var child = new GameObject("Visual");
            child.transform.SetParent(_walker.transform, false);
            _visual = child.AddComponent<SpriteRenderer>();
            _movement = _walker.AddComponent<Enemies.ZombieMovement>();
            _presentation = _walker.AddComponent<Enemies.WalkerPresentation>();
            _presentation.GetType().GetField("_visual", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_presentation, _visual);
            _walker.SetActive(true);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            UnityEngine.Object.Destroy(_walker);
            UnityEngine.Object.Destroy(_stop);
            yield return null;
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator InfectedDog_WalksBitesAndFallsUsingItsOwnSprites()
        {
            const string path = "Assets/Features/Enemies/InfectedDog/InfectedDog.asset";
            var dog = AssetDatabase.LoadAssetAtPath<Enemies.EnemyDefinition>(path);
            Assert.IsNotNull(dog);
            var animations = dog.AnimationSet;
            Assert.IsNotNull(animations);
            Assert.IsNotNull(animations.FallbackSprite);
            _presentation.UseModel(dog.Model, animations);
            Assert.That(_visual.sprite, Is.SameAs(animations.FallbackSprite));
            Assert.That(_visual.flipX, Is.EqualTo(animations.FacesRight));

            _movement.MoveTo(Vector2.left * 10f);
            yield return Until(() => _visual.sprite != animations.FallbackSprite);
            // Hold position until LateUpdate has sampled this tick's distance.
            _movement.enabled = false;
            yield return null;
            Assert.That(_visual.sprite, Is.SameAs(animations.Walk(-_walker.transform.position.x)));
            _movement.enabled = true;
            _movement.MoveTo(_walker.transform.position);
            yield return Until(() => _movement.HasArrived);
            _presentation.PlayStrike();
            Assert.IsNotNull(animations.Attack(animations.AttackWindup));
            Assert.That(_visual.sprite, Is.SameAs(animations.Attack(animations.AttackWindup)));
            yield return Until(() => _visual.sprite == animations.FallbackSprite);

            _presentation.PlayDeath();
            yield return Until(() => _visual.color.a < 0.9f);
            Assert.That(_visual.sprite, Is.SameAs(animations.FallbackSprite));
            Assert.That(Quaternion.Angle(Quaternion.identity, _visual.transform.localRotation), Is.GreaterThan(2f));
        }

        [UnityTest]
        public IEnumerator WalkerSprite_UsesAStandaloneTextureAndKeepsItsStableGuid()
        {
            const string assetPath = "Assets/Features/Enemies/Walker/Frames/Walker01.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().Single();
            Assert.That(sprite.name, Is.EqualTo("Walker01"));
            Assert.That(sprite.rect, Is.EqualTo(new Rect(0, 0, 280, 396)));
            Assert.That(sprite.texture.width, Is.EqualTo(280));
            Assert.That(sprite.texture.height, Is.EqualTo(396));
            Assert.That(sprite.pivot.x, Is.EqualTo(110f).Within(0.01f));
            Assert.That(sprite.pivot.y, Is.EqualTo(6f).Within(0.01f));
            Assert.That(sprite.pixelsPerUnit, Is.EqualTo(335));
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long fileId),
                Is.True);
            Assert.That(guid, Is.EqualTo("e81ffef1179443fd80f1c1d08891bce6"));
            Assert.That(fileId, Is.EqualTo(21300000L));
            _visual.sprite = sprite;
            yield return null;

            Assert.That(_visual.flipX, Is.True);
            Assert.That(_walker.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(_visual.transform.localScale, Is.EqualTo(Vector3.one));
        }
#endif

        [UnityTest]
        public IEnumerator WalkAndStrike_AnimateTheChildAndKeepTheGameplayPosition()
        {
            _presentation.PlayStrike();
            yield return null;
            Assert.That(_visual.transform.localPosition, Is.EqualTo(Vector3.zero), "Strike is only played at arrival.");

            _movement.SetStopPoint(_stop.transform);
            yield return Until(() => _visual.transform.localPosition.y > 0.001f);
            Assert.That(_walker.transform.position.x, Is.LessThan(0f));
            Assert.That(_walker.transform.position.y, Is.Zero);
            yield return Until(() => _movement.HasArrived);
            yield return null;

            Vector3 stopPosition = _walker.transform.position;
            Assert.That(stopPosition, Is.EqualTo(_stop.transform.position));
            Assert.That(_visual.transform.localPosition, Is.EqualTo(Vector3.zero));

            _presentation.PlayStrike();
            yield return Until(() => _visual.transform.localPosition.x < -0.02f);
            Assert.That(_walker.transform.position, Is.EqualTo(stopPosition));
            yield return Until(() => Mathf.Abs(_visual.transform.localPosition.x) < 0.00001f);
            Assert.That(_walker.transform.position, Is.EqualTo(stopPosition));
        }

        [UnityTest]
        public IEnumerator Death_FallsAndFadesThenEnableResetsThePose()
        {
            _presentation.PlayDeath();
            yield return Until(() => _visual.color.a < 0.9f);
            Assert.That(Quaternion.Angle(Quaternion.identity, _visual.transform.localRotation), Is.GreaterThan(2f));
            Assert.That(_walker.transform.position, Is.EqualTo(Vector3.zero));
            _presentation.PlayDeath();
            yield return Until(() => _visual.color.a <= 0f);
            Assert.That(Quaternion.Angle(Quaternion.identity, _visual.transform.localRotation), Is.GreaterThan(75f));

            _walker.SetActive(false);
            _walker.SetActive(true);
            Assert.That(_visual.color.a, Is.EqualTo(1f));
            Assert.That(_visual.transform.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(_visual.flipX, Is.True);
        }

        private static IEnumerator Until(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 4f;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Expected animation state timed out.");
                yield return null;
            }
        }
    }
}
