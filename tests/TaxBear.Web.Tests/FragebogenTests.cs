using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;

using TaxBear.Web.Client;
using TaxBear.Web.Client.Pages;
using TaxBear.Web.Client.State;

namespace TaxBear.Web.Tests;

/// <summary>Platzhalter-Fragebogen: Ladezustand beim Prerendering, Zustand im sessionStorage (plan.md, Abschnitt 1; AK-2.6).</summary>
public sealed class FragebogenTests : BunitContext
{
    private const string GetItem = "sessionStorage.getItem";
    private const string SetItem = "sessionStorage.setItem";

    public FragebogenTests() => Services.AddTaxBearClientServices();

    [Fact]
    public void Prerendering_shows_only_the_loading_state_and_reads_no_storage()
    {
        SetRendererInfo(new RendererInfo("Static", isInteractive: false));

        var page = Render<Fragebogen>();

        Assert.Contains(page.FindAll("p"), p => p.TextContent == "Der Fragebogen wird geladen …");
        Assert.Empty(page.FindAll("button"));
        Assert.Empty(JSInterop.Invocations);
    }

    [Fact]
    public void Interactive_page_starts_at_step_one_without_stored_state()
    {
        SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
        JSInterop.Setup<string?>(GetItem, QuestionnaireState.StorageKey).SetResult(null);

        var page = Render<Fragebogen>();

        page.WaitForAssertion(() => Assert.Equal("Schritt 1", StepText(page)));
        Assert.True(Button(page, "Zurück").HasAttribute("disabled"));
        Assert.False(Button(page, "Weiter").HasAttribute("disabled"));
    }

    [Fact]
    public void Interactive_page_continues_with_the_stored_step()
    {
        SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
        JSInterop.Setup<string?>(GetItem, QuestionnaireState.StorageKey).SetResult("{\"step\":3}");

        var page = Render<Fragebogen>();

        page.WaitForAssertion(() => Assert.Equal("Schritt 3", StepText(page)));
        Assert.False(Button(page, "Zurück").HasAttribute("disabled"));
    }

    [Theory]
    [InlineData("{kaputt")]
    [InlineData("{\"step\":0}")]
    [InlineData("{\"step\":-4}")]
    [InlineData("")]
    public void Damaged_stored_state_starts_again_at_step_one(string stored)
    {
        SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
        JSInterop.Setup<string?>(GetItem, QuestionnaireState.StorageKey).SetResult(stored);

        var page = Render<Fragebogen>();

        page.WaitForAssertion(() => Assert.Equal("Schritt 1", StepText(page)));
    }

    [Fact]
    public void Weiter_and_zurueck_change_the_step_and_mirror_it_in_the_session_storage()
    {
        SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
        JSInterop.Setup<string?>(GetItem, QuestionnaireState.StorageKey).SetResult(null);
        JSInterop.SetupVoid(SetItem, _ => true).SetVoidResult();
        var page = Render<Fragebogen>();
        page.WaitForAssertion(() => Assert.Equal("Schritt 1", StepText(page)));

        Button(page, "Weiter").Click();
        Assert.Equal("Schritt 2", StepText(page));
        Button(page, "Zurück").Click();
        Assert.Equal("Schritt 1", StepText(page));

        var writes = JSInterop.Invocations[SetItem];
        Assert.All(writes, write => Assert.Equal(QuestionnaireState.StorageKey, write.Arguments[0]));
        Assert.Equal(["{\"step\":2}", "{\"step\":1}"], writes.Select(write => (string?)write.Arguments[1]));
    }

    private static string StepText(IRenderedComponent<Fragebogen> page) => page.Find("[aria-live]").TextContent.Trim();

    private static IElement Button(IRenderedComponent<Fragebogen> page, string text) =>
        page.FindAll("button").Single(button => button.TextContent.Trim() == text);
}
