using NUnit.Framework;
using UnityEditor;

public sealed class ProjectBrandingTests
{
    [Test]
    public void StartupSplashAndBrandingLogosAreDisabled()
    {
        Assert.That(PlayerSettings.SplashScreen.show, Is.False, "The Unity splash screen must stay disabled.");
        Assert.That(PlayerSettings.SplashScreen.showUnityLogo, Is.False, "The Unity logo must stay disabled.");
        Assert.That(PlayerSettings.SplashScreen.logos, Is.Empty, "No splash or branding logos should be configured.");
    }
}
