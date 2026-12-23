using EasyNotch.Services;
using Xunit;

namespace EasyNotch.Tests;

public class ClassifierTests
{
    static bool IsMessage(string raw, string? category = null, string? text = null) =>
        NotificationClassifier.IsMessageApp(NotificationClassifier.CleanAppName(raw), raw, category, text);

    [Theory]
    [InlineData("LINE")]
    [InlineData("jp.naver.line")]
    [InlineData("NAVER.LINEwin8_8ptj331gd3tyt!LINE")]
    [InlineData("signal-desktop")]
    [InlineData("org.signal.Signal")]
    [InlineData("Telegram Desktop")]
    [InlineData("5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App")]
    [InlineData("MSTeams_8wekyb3d8bbwe!MSTeams")]
    [InlineData("com.squirrel.slack.slack")]
    [InlineData("Microsoft.YourPhone_8wekyb3d8bbwe!App")]
    [InlineData("KDE Connect")]
    [InlineData("Element")]
    [InlineData("org.gnome.Fractal")]
    [InlineData("KMail")]
    public void Chat_apps_are_messages(string raw) => Assert.True(IsMessage(raw));

    [Theory]
    [InlineData("Pipeline")]
    [InlineData("Command Line Tools")]
    [InlineData("elementary")]
    [InlineData("Valentina Studio")]
    [InlineData("Spotify")]
    [InlineData("Steam")]
    public void Lookalike_names_are_not(string raw) => Assert.False(IsMessage(raw));

    [Theory]
    [InlineData("im.received", true)]
    [InlineData("email.arrived", true)]
    [InlineData("image.done", false)]
    public void Category_decides(string category, bool message) => Assert.Equal(message, IsMessage("Foo", category));

    [Theory]
    [InlineData("web.whatsapp.com hello", true)]
    [InlineData("Discord: Sam sent a photo", true)]
    [InlineData("https://acme.slack.com new reply", true)]
    [InlineData("A strong signal from the markets", false)]
    [InlineData("Economic outlook: some slack in demand", false)]
    [InlineData("The Matrix is back in cinemas, an element of surprise", false)]
    [InlineData("Download finished", false)]
    public void Browser_text_needs_a_real_chat_site(string text, bool message) => Assert.Equal(message, IsMessage("Firefox", text: text));

    [Theory]
    [InlineData("Microsoft.YourPhone_8wekyb3d8bbwe!App", "Phone Link")]
    [InlineData("TelegramMessengerLLP.TelegramDesktop_t4vj0pshhgkwm!App", "Telegram")]
    [InlineData("signal-desktop", "Signal")]
    [InlineData("", "System")]
    public void App_names_are_friendly(string raw, string name) => Assert.Equal(name, NotificationClassifier.CleanAppName(raw));
}
