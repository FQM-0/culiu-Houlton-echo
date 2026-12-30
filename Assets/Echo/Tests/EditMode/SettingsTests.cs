using System;
using System.IO;
using Echo;
using NUnit.Framework;

public sealed class SettingsTests
{
    [Test]
    public void SettingsPersistAndClampFrameRateCapWithinValidRange()
    {
        Assert.That(EchoSettings.MinFpsCap, Is.LessThan(EchoSettings.MaxFpsCap));
        string directory = Path.Combine(Path.GetTempPath(), "echo-settings-" + Guid.NewGuid());
        try
        {
            var store = new SaveStore(directory);
            var defaults = store.LoadSettings();
            Assert.That(defaults.fpsCap, Is.EqualTo(60));
            Assert.That(defaults.fpsCap, Is.InRange(EchoSettings.MinFpsCap, EchoSettings.MaxFpsCap));

            var settings = new EchoSettings { fpsCap = 144, lowQuality = true, sensitivity = .2f, fov = 80 };
            Assert.That(store.SaveSettings(settings), Is.True);
            var loaded = store.LoadSettings();
            Assert.That(loaded.fpsCap, Is.EqualTo(144));
            Assert.That(loaded.lowQuality, Is.True);
            Assert.That(loaded.sensitivity, Is.EqualTo(.2f).Within(1e-5f));

            Assert.That(store.SaveSettings(new EchoSettings { fpsCap = 9999 }), Is.True);
            Assert.That(store.LoadSettings().fpsCap, Is.EqualTo(EchoSettings.MaxFpsCap));
            Assert.That(store.SaveSettings(new EchoSettings { fpsCap = -10 }), Is.True);
            Assert.That(store.LoadSettings().fpsCap, Is.EqualTo(EchoSettings.MinFpsCap));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
