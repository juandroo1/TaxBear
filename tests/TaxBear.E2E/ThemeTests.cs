using TaxBear.Tests.Shared;

namespace TaxBear.E2E;

/// <summary>
/// Darstellung hell und dunkel im Browser (Spec 002, Task 2.2; plan.md, Abschnitt 3): Die Farben folgen der Einstellung
/// des Geräts, ausser <c>data-theme</c> auf <c>html</c> legt sie fest; gedruckt wird immer hell (AK-2.6). Mit «Bewegung
/// reduzieren» gibt es keine Übergänge (AK-3.6). Die erwarteten Farben kommen aus den Variablen in app.css. Den Umschalter,
/// der <c>data-theme</c> setzt, prüft ThemeSwitchTests (Task 2.3).
/// </summary>
public sealed class ThemeTests(StackFixture stack)
{
    private static readonly Dictionary<string, (string Light, string Dark)> Colors =
        Palette.Colors(File.ReadAllText(RepositoryLayout.PathOf(Palette.AppCss)));

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task Colors_follow_the_device(string device)
    {
        await using var context = await OpenAsync(device);
        var page = context.Pages[0];

        await ExpectColorsAsync(page, "light dark", device);
    }

    [Theory]
    [InlineData("dark", "light")]
    [InlineData("light", "dark")]
    public async Task Data_theme_overrides_the_device(string device, string theme)
    {
        await using var context = await OpenAsync(device);
        var page = context.Pages[0];

        await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
        await ExpectColorsAsync(page, theme, theme);
    }

    /// <summary>Auch auf einem dunklen Gerät und mit <c>data-theme="dark"</c> druckt TaxBear hell auf weissem Grund.</summary>
    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task Print_is_always_light(string device)
    {
        await using var context = await OpenAsync(device);
        var page = context.Pages[0];

        await page.EvaluateAsync("() => document.documentElement.dataset.theme = 'dark'");
        await page.EmulateMediaAsync(new() { Media = Media.Print });

        Assert.Equal("light", await StyleAsync(page, "html", "colorScheme"));
        Assert.Equal(Palette.Rgb(Colors["--surface"].Light), await StyleAsync(page, "body", "backgroundColor"));
        Assert.Equal(Palette.Rgb(Colors["--text"].Light), await StyleAsync(page, "body", "color"));
    }

    /// <summary>Links ändern ihre Farbe unter der Maus mit einem Übergang; mit «Bewegung reduzieren» ohne.</summary>
    [Theory]
    [InlineData(false, "0.15s")]
    [InlineData(true, "0s")]
    public async Task Reduced_motion_turns_off_transitions(bool reduce, string duration)
    {
        await using var context = await stack.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 390, Height = 844 },
            ReducedMotion = reduce ? ReducedMotion.Reduce : ReducedMotion.NoPreference,
        });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");

        Assert.Equal(duration, await StyleAsync(page, "footer a", "transitionDuration"));
    }

    private async Task<IBrowserContext> OpenAsync(string device)
    {
        var context = await stack.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 390, Height = 844 },
            ColorScheme = device == "dark" ? ColorScheme.Dark : ColorScheme.Light,
        });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await Expect(page.Locator("main h1")).ToBeVisibleAsync();
        return context;
    }

    /// <summary><c>color-scheme</c> auf <c>html</c>, Hintergrund und Text der Seite in der Hälfte, die gelten soll.</summary>
    private static async Task ExpectColorsAsync(IPage page, string colorScheme, string half)
    {
        Assert.Equal(colorScheme, await StyleAsync(page, "html", "colorScheme"));
        Assert.Equal(Expected("--bg", half), await StyleAsync(page, "body", "backgroundColor"));
        Assert.Equal(Expected("--text", half), await StyleAsync(page, "body", "color"));
    }

    private static string Expected(string variable, string half) =>
        Palette.Rgb(half == "dark" ? Colors[variable].Dark : Colors[variable].Light);

    private static Task<string> StyleAsync(IPage page, string selector, string property) =>
        page.EvaluateAsync<string>("([selector, property]) => getComputedStyle(document.querySelector(selector))[property]", new[] { selector, property });
}
