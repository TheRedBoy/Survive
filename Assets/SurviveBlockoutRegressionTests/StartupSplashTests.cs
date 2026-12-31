using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Splash = UnityEditor.PlayerSettings.SplashScreen;

namespace Survive.Tests
{
    public sealed class StartupSplashTests
    {
        [Test]
        public void PlayerStartsInFixedLandscapeLeftWithPortraitDisabled()
        {
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.LandscapeLeft));
            Assert.That(PlayerSettings.allowedAutorotateToPortrait, Is.False);
            Assert.That(PlayerSettings.allowedAutorotateToPortraitUpsideDown, Is.False);
        }

        [Test]
        public void NativeSplashShowsUnityThenRedNinja()
        {
            var redNinja = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Branding/RedNinja.png");
            Assert.That(redNinja, Is.Not.Null);
            Assert.That(Splash.show, Is.True);
            Assert.That(Splash.showUnityLogo, Is.True);
            Assert.That(Splash.drawMode, Is.EqualTo(Splash.DrawMode.AllSequential));
            Assert.That(Splash.animationMode, Is.EqualTo(Splash.AnimationMode.Dolly));

            var logos = Splash.logos;
            Assert.That(logos, Has.Length.EqualTo(2));
            Assert.That(logos[0].logo, Is.EqualTo(PlayerSettings.SplashScreenLogo.unityLogo));
            Assert.That(logos[0].duration, Is.EqualTo(2f));
            Assert.That(logos[1].logo, Is.EqualTo(redNinja));
            Assert.That(logos[1].duration, Is.EqualTo(2.5f));
        }
    }
}
