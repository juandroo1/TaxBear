using TaxBear.Tests.Shared;

namespace TaxBear.E2E;

/// <summary>
/// Darstellung hell und dunkel im Browser (Spec 002, Task 2.2; plan.md, Abschnitt 3): Die Farben folgen der Einstellung
/// des Geräts, ausser <c>data-theme</c> auf <c>html</c> legt sie fest; gedruckt wird immer hell (AK-2.6). Mit «Bewegung
/// reduzieren» gibt es keine Übergänge (AK-3.6), und Beary wippt nicht auf der Ladeanzeige (AK-4.1). Die erwarteten
/// Farben kommen aus den Variablen in app.css. Den Umschalter, der <c>data-theme</c> setzt, prüft ThemeSwitchTests
/// (Task 2.3).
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

    /// <summary>
    /// Spec 002, AK-4.1: Solange der Fragebogen lädt, wippt Beary langsam um 6 px auf und ab, einmal in 2.4 s, wie im
    /// Entwurf; mit «Bewegung reduzieren» steht er still (AK-3.6). Gemessen wird die Lage seiner Fläche 1.4 s lang,
    /// länger als eine halbe Schwingung. Ohne blazor.web.js bleibt die Ladeanzeige aus dem Prerendering stehen.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Beary_floats_while_loading_and_stands_still_with_reduced_motion(bool reduce)
    {
        await using var context = await stack.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 390, Height = 844 },
            ReducedMotion = reduce ? ReducedMotion.Reduce : ReducedMotion.NoPreference,
        });
        var page = await context.NewPageAsync();
        await page.RouteAsync("**/_framework/blazor.web.*", route => route.AbortAsync());
        await page.GotoAsync("/fragebogen");
        await Expect(page.Locator("main .loading-beary img")).ToBeVisibleAsync();

        var motion = await page.EvaluateAsync<string[]>("""
            () => {
                const style = getComputedStyle(document.querySelector('main .loading-beary'));
                return [style.animationName, style.animationDuration, style.animationTimingFunction, style.animationIterationCount];
            }
            """);
        var offsets = await page.EvaluateAsync<double[]>(FloatOffsets);

        if (reduce)
        {
            Assert.Equal("none", motion[0]);
            Assert.All(offsets, offset => Assert.Equal(0, offset));
        }
        else
        {
            Assert.Equal(["beary-float", "2.4s", "cubic-bezier(0.37, 0, 0.63, 1)", "infinite"], motion);
            Assert.All(offsets, offset => Assert.InRange(offset, -6.01, 0.01));
            Assert.True(offsets.Max() - offsets.Min() >= 1, $"Beary bewegt sich kaum: {string.Join(", ", offsets)}");
        }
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

    /// <summary>Die senkrechte Verschiebung von Bearys Fläche in px, alle 100 ms, 15 Mal.</summary>
    private const string FloatOffsets = """
        async () => {
            const disc = document.querySelector('main .loading-beary');
            const offsets = [];
            for (let i = 0; i < 15; i++) {
                offsets.push(new DOMMatrixReadOnly(getComputedStyle(disc).transform).m42);
                await new Promise(resolve => setTimeout(resolve, 100));
            }
            return offsets;
        }
        """;

    private static Task<string> StyleAsync(IPage page, string selector, string property) =>
        page.EvaluateAsync<string>("([selector, property]) => getComputedStyle(document.querySelector(selector))[property]", new[] { selector, property });
}
