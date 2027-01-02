using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Survive.Enemies;
using Survive.Heroes;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Survive.Shelter.Tests
{
    public sealed class ChapterAnimationTests
    {
        private const string Walker = "Assets/Features/Enemies/Walker/";
        private const string Mina = "Assets/Features/Heroes/Mina/";
        private const string Menu = "Assets/Features/Menus/Scenes/MainMenu.unity";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private GameObject _actor;
        private SpriteRenderer _visual;
        private EnemyAnimationSet _set;

        [SetUp]
        public void SetUp()
        {
            _actor = new GameObject();
            _visual = new GameObject().AddComponent<SpriteRenderer>();
            _visual.transform.SetParent(_actor.transform, false);
            _set = AssetDatabase.LoadAssetAtPath<EnemyAnimationSet>(Walker + "WalkerAnimationSet.asset");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_actor);
        }

        [TestCase(Walker, "WalkerAtlas", "walker_", 46, 608, 448, 335f)]
        [TestCase("Assets/Features/Enemies/InfectedDog/", "InfectedDogAtlas", "dog_", 32, 512, 320, 335f)]
        [TestCase(Mina, "MinaCommandAtlas", "mina_command_", 4, 512, 512, 397f)]
        public void FramesShareGroundPivotAndShipInGameplayAtlas(string root, string name, string prefix,
            int count, int width, int height, float ppu)
        {
            string path = root + name + ".spriteatlasv2";
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            var packer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            Assert.That(packer.includeInBuild, Is.True);
            Assert.That(packer.textureSettings.generateMipMaps, Is.False);
            Assert.That(atlas.spriteCount, Is.EqualTo(count));
            var paths = AssetDatabase.FindAssets("t:Sprite", new[] { root + "Frames" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(asset => asset.StartsWith(root + "Frames/" + prefix)).ToArray();
            Assert.That(paths.Length, Is.EqualTo(count));
            foreach (string asset in paths)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(asset);
                Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), asset);
                Assert.That(importer.mipmapEnabled, Is.False, asset);
                Assert.That(importer.alphaIsTransparency, Is.True, asset);
                Assert.That(importer.DoesSourceTextureHaveAlpha(), Is.True, asset);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(asset);
                float frameWidth = sprite.name.StartsWith("dog_bite_") ? 560f : width;
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(frameWidth, height)), asset);
                Assert.That(sprite.pivot.x, Is.EqualTo(width * .5f).Within(.01f), asset);
                Assert.That(sprite.pivot.y, Is.EqualTo(16f).Within(.01f), asset);
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(ppu), asset);
                Assert.That(atlas.CanBindTo(sprite), Is.True, asset);
            }
            var dependencies = AssetDatabase.GetDependencies(Menu, true);
            Assert.That(dependencies, Does.Contain(Menu));
            Assert.That(dependencies.Any(asset => asset.StartsWith(root + "Frames/") || asset == path), Is.False);
        }

        [Test]
        public void InfectedDogGallopAndBiteUseOrderedFrames()
        {
            var dog = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Features/Enemies/InfectedDog/InfectedDog.asset");
            var set = dog.AnimationSet;
            Assert.That(set.FallbackSprite, Is.SameAs(set.Attack(set.AttackDuration)));
            Assert.That(set.AttackWindup, Is.EqualTo(5f / 24f));
            for (int i = 0; i < 16; i++)
            {
                Assert.That(set.Walk((i + .5f) * 32f / 335f).name, Is.EqualTo($"dog_run_{i + 1:00}"));
                Assert.That(set.Attack((i + .5f) / 24f).name, Is.EqualTo($"dog_bite_{i + 1:00}"));
            }
            Assert.That(set.Walk(512f / 335f), Is.SameAs(set.Walk(0f)));
        }

        [TestCase(1f)]
        [TestCase(.9f)]
        public void WalkerCompletesOneCyclePerScaledStride(float scale)
        {
            _visual.transform.localScale = Vector3.one * scale;
            var walker = AddWalker(_set);
            var movement = _actor.GetComponent<ZombieMovement>();
            movement.MoveTo(Vector2.left * 10f);
            float frameTime = 15f * scale / (335f * movement.MoveSpeed);
            for (int i = 1; i <= 24; i++)
            {
                float seconds = frameTime * (i == 1 ? 1.5f : 1f);
                Invoke(movement, "Move", seconds);
                Invoke(walker, "Advance", seconds);
                AssertFrame($"walker_walk_{i % 24 + 1:00}");
            }
        }

        [Test]
        public void WalkerHoldsItsFootPlantWhenPausedOrPushedBack()
        {
            var walker = AddWalker(_set);
            var movement = _actor.GetComponent<ZombieMovement>();
            movement.MoveTo(Vector2.left * 10f);
            float frameTime = 15f / (335f * movement.MoveSpeed);
            Invoke(movement, "Move", frameTime * 4.5f);
            Invoke(walker, "Advance", frameTime * 4.5f);
            AssertFrame("walker_walk_05");
            Invoke(walker, "Advance", 1f);
            AssertFrame("walker_walk_05");
            movement.ApplyKnockback(1f, 2f);
            Invoke(walker, "Advance", .1f);
            AssertFrame("walker_walk_05");
            Invoke(movement, "Move", frameTime);
            Invoke(walker, "Advance", frameTime);
            AssertFrame("walker_walk_06");
            Invoke(walker, "OnEnable");
            AssertFrame("walker_walk_01");
        }

        [Test]
        public void WalkerPlaysStrikeAndResetsAfterFade()
        {
            Assert.That(_set.FallbackSprite.name, Is.EqualTo("Walker01"));
            WalkerPresentation walker = AddWalker(_set);
            Assert.That(_visual.flipX, Is.True);
            AssertFrame("walker_walk_01");
            walker.PrepareStrike(.5f);
            AssertFrame("walker_walk_01");
            for (int i = 1; i <= 4; i++)
            {
                walker.PrepareStrike((4.5f - i) / 24f);
                AssertFrame($"walker_attack_{i:00}");
            }

            Arrive();
            walker.PlayStrike();
            AssertFrame("walker_attack_05");
            for (int i = 6; i <= 18; i++)
            {
                Invoke(walker, "Advance", (i == 6 ? 1.5f : 1f) / 24f);
                AssertFrame($"walker_attack_{i:00}");
            }
            Invoke(walker, "Advance", 1f / 24f);
            AssertFrame("walker_walk_01");
            walker.PlayStrike();
            walker.PlayDeath();
            AssertFrame("walker_death_01");
            for (int i = 2; i <= 4; i++)
            {
                Invoke(walker, "Advance", (i == 2 ? 1.1f : 1f) / 9f);
                AssertFrame($"walker_death_{i:00}");
                Assert.That(_visual.color.a, Is.EqualTo(1f));
            }

            float fade = walker.DeathDuration - 4f / 9f;
            Assert.That(fade, Is.Positive);
            Invoke(walker, "Advance", .9f / 9f + fade * .5f);
            AssertFrame("walker_death_04");
            Assert.That(_visual.color.a, Is.InRange(.01f, .99f));
            Invoke(walker, "Advance", fade);
            Assert.That(_visual.color.a, Is.Zero);
            Invoke(walker, "OnEnable");
            AssertFrame("walker_walk_01");
            Assert.That(_visual.color.a, Is.EqualTo(1f));
        }

        [Test]
        public void EmptyArraysKeepProceduralWalkStrikeAndFall()
        {
            var empty = Object.Instantiate(_set);
            try
            {
                Set(empty, "_walkFrames", System.Array.Empty<Sprite>());
                Set(empty, "_attackFrames", System.Array.Empty<Sprite>());
                Set(empty, "_deathFrames", System.Array.Empty<Sprite>());
                var walker = AddWalker(empty);
                var movement = _actor.GetComponent<ZombieMovement>();
                movement.MoveTo(Vector2.left);
                Invoke(movement, "Move", .05f);
                Invoke(walker, "Advance", .1f);
                Assert.That(_visual.transform.localPosition.y, Is.Positive);
                Arrive();
                walker.PlayStrike();
                Invoke(walker, "Advance", .1f);
                Assert.That(_visual.transform.localPosition.x, Is.Negative);
                walker.PlayDeath();
                Invoke(walker, "Advance", walker.DeathDuration);
                Assert.That(_visual.sprite, Is.EqualTo(_set.FallbackSprite));
                Assert.That(Quaternion.Angle(_visual.transform.localRotation, Quaternion.identity), Is.GreaterThan(75f));
            }
            finally
            {
                Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void CommanderBreathesRaisesRadioAndRetriggersWithoutSnapping()
        {
            _visual.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Mina + "Frames/mina_command_radio_01.png");
            _visual.sortingOrder = 6;
            var commander = _visual.gameObject.AddComponent<CommanderPresentation>();
            Invoke(commander, "Awake");
            try
            {
                Invoke(commander, "OnEnable");
                var body = commander.GetComponentInChildren<MeshRenderer>();
                Assert.That(_visual.enabled, Is.False);
                Assert.That(body.sortingOrder, Is.EqualTo(_visual.sortingOrder));
                Assert.That(body.sharedMaterial, Is.SameAs(_visual.sharedMaterial));
                var properties = new MaterialPropertyBlock();
                body.GetPropertyBlock(properties);
                Assert.That(properties.GetTexture("_MainTex"), Is.SameAs(_visual.sprite.texture));

                Mesh mesh = body.GetComponent<MeshFilter>().sharedMesh;
                var rest = mesh.vertices;
                Invoke(commander, "Advance", .15f);
                var idle = mesh.vertices;
                Assert.That(idle, Is.Not.EqualTo(rest));
                commander.TriggerCommandCall();
                Assert.That(commander.IsCalling, Is.True);
                Invoke(commander, "Advance", .4f);
                var raised = mesh.vertices;
                Assert.That(raised.Zip(idle, Vector3.Distance).Max(), Is.GreaterThan(.03f));
                Invoke(commander, "Advance", 1f);
                var lowering = mesh.vertices;
                Assert.That(commander.IsCalling, Is.True);
                commander.TriggerCommandCall();
                Invoke(commander, "Advance", 0f);
                Assert.That(mesh.vertices, Is.EqualTo(lowering));
                Invoke(commander, "Advance", .4f);
                Assert.That(commander.IsCalling, Is.True);
                Invoke(commander, "Advance", 2f);
                Assert.That(commander.IsCalling, Is.False);
                commander.TriggerCommandCall();
                Invoke(commander, "Advance", .2f);
                Invoke(commander, "OnDisable");
                Invoke(commander, "OnEnable");
                Assert.That(commander.IsCalling, Is.False);
                Assert.That(mesh.vertices, Is.EqualTo(rest));
            }
            finally
            {
                Invoke(commander, "OnDestroy");
            }
        }

        private WalkerPresentation AddWalker(EnemyAnimationSet set)
        {
            var walker = _actor.AddComponent<WalkerPresentation>();
            Set(walker, "_visual", _visual);
            Set(walker, "_animationSet", set);
            Invoke(walker, "Awake");
            Invoke(walker, "OnEnable");
            return walker;
        }

        private void Arrive()
        {
            var movement = _actor.GetComponent<ZombieMovement>();
            movement.SetStopPoint(_actor.transform);
            Invoke(movement, "Update");
            Assert.That(movement.HasArrived, Is.True);
        }

        private void AssertFrame(string name)
        {
            Assert.That(_visual.sprite.name, Is.EqualTo(name));
            Assert.That(_visual.transform.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(_visual.transform.localRotation, Is.EqualTo(Quaternion.identity));
        }

        private static void Invoke(object instance, string method, params object[] args) =>
            instance.GetType().GetMethod(method, Private).Invoke(instance, args);

        private static void Set(object instance, string field, object value) =>
            instance.GetType().GetField(field, Private).SetValue(instance, value);
    }
}
