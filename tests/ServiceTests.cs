using System.Net;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using EasyNotch.Services;
using Xunit;

namespace EasyNotch.Tests;

public class ServiceTests
{
    [AvaloniaFact]
    public void Pomodoro_repeats_and_zen_stops()
    {
        var timer = new FocusTimer(new Settings { FocusMode = "pomodoro" });
        timer.StartFocus();
        timer.Advance();
        Assert.Equal(FocusPhase.Break, timer.Phase);
        timer.Advance();
        Assert.Equal(FocusPhase.Focus, timer.Phase);
        timer.Stop();

        var zen = new FocusTimer(new Settings { FocusMode = "zen" });
        zen.StartFocus();
        zen.Advance();
        Assert.Equal(FocusPhase.Idle, zen.Phase);
    }

    [AvaloniaFact]
    public async Task Clipboard_copies_back_and_keeps_what_follows()
    {
        var window = new Window();
        window.Show();
        var clips = new ClipboardHistory();
        clips.Attach(window);
        // As another app's copy looks on X11.
        async Task Copy(string text)
        {
            var data = new DataObject();
            data.Set("UTF8_STRING", text);
            data.Set(DataFormats.Text, text);
            await window.Clipboard!.SetDataObjectAsync(data);
            await clips.CaptureAsync();
        }

        await Copy("one");
        await Copy("two");
        Assert.Equal(["two", "one"], clips.Items.Select(i => i.Text));

        Assert.True(await clips.CopyBack(clips.Items[1]));
        await Copy("one"); // the change notice for it comes back to us
        Assert.Equal(["two", "one"], clips.Items.Select(i => i.Text)); // our own copy isn't new
        await Copy("three"); // straight afterwards
        Assert.Equal("three", clips.Items[0].Text);

        string folder = Directory.CreateTempSubdirectory().FullName;
        Assert.True(await clips.CopyBack(new ClipItem { Files = [folder] }));
        Assert.Contains("text/uri-list", await window.Clipboard!.GetFormatsAsync());
        Directory.Delete(folder);
        Assert.False(await clips.CopyBack(new ClipItem { Files = [folder] }));
    }

    sealed class SlowForecast : HttpMessageHandler
    {
        public readonly List<string> Asked = [];
        public readonly TaskCompletionSource First = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Asked.Add(request.RequestUri!.Query);
            if (Asked.Count == 1) await First.Task;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                    {"utc_offset_seconds":0,"current":{"temperature_2m":20},"hourly":{"time":[]},"daily":{"time":[]}}
                    """),
            };
        }
    }

    [AvaloniaFact]
    public async Task Changing_the_unit_during_a_fetch_still_counts()
    {
        var forecast = new SlowForecast();
        WeatherService.Http = new HttpClient(forecast);
        var weather = new WeatherService(new Settings { TempUnit = "C", WeatherPlace = new WeatherPlace("Here", 1, 2, null) });
        var fetching = weather.RefreshAsync();
        await weather.SetUnitAsync("F");
        forecast.First.SetResult();
        await fetching;
        Assert.Equal("F", weather.Data!.TempUnit);
        Assert.Equal(2, forecast.Asked.Count);
    }

    [Fact]
    public void Every_page_can_be_opened_from_the_command_line()
    {
        foreach (var id in Settings.AllWidgets.Append("settings"))
            Assert.Equal(id, Program.OpenArg(["--open", id]));
        Assert.Null(Program.OpenArg(["--open", "nonsense"]));
    }

    [Fact]
    public void Times_move_on()
    {
        var item = new NotificationItem("1", "App", "", "", DateTime.UtcNow.AddMinutes(-5.5), false, "");
        Assert.Equal("5m", item.When);
        Assert.Equal("now", (item with { ReceivedUtc = DateTime.UtcNow }).When);
    }
}
