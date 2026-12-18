using System.Net;
using System.Text.RegularExpressions;

using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

using TaxBear.Catalog;
using TaxBear.Domain.Catalog;
using TaxBear.Tests.Shared;
using TaxBear.Web.Content;

namespace TaxBear.Web.Tests.Content;

/// <summary>
/// Heute öffentlich: kein Steuerjahr angeboten, keine Angaben zum Betreiber (Task 5.1; AK-1.1, AK-1.3, AK-7.1). Die
/// Fussleiste steht auf jeder Seite, auch im Fragebogen und auf der Seite für unbekannte Adressen.
/// </summary>
public sealed class UnpublishedContentTests(UnpublishedCatalogApp app) : IClassFixture<UnpublishedCatalogApp>
{
    [Theory]
    [InlineData("/", HttpStatusCode.OK, "/")]
    [InlineData("/so-funktioniert-taxbear", HttpStatusCode.OK, "/so-funktioniert-taxbear")]
    [InlineData("/datenschutz", HttpStatusCode.OK, "/datenschutz")]
    [InlineData("/impressum", HttpStatusCode.OK, "/impressum")]
    [InlineData("/fragebogen", HttpStatusCode.OK, null)]
    [InlineData("/gibt-es-nicht", HttpStatusCode.NotFound, null)]
    public async Task Every_page_has_the_footer_with_the_content_pages(string path, HttpStatusCode status, string? current)
    {
        var page = await Html.GetAsync(app.Factory, path, status);

        var footer = Assert.Single(page.QuerySelectorAll("footer"));
        Assert.Equal(["site-footer", "no-print"], footer.ClassList);
        var navigation = Assert.Single(footer.QuerySelectorAll("nav"));
        Assert.Equal("Seiten von TaxBear", navigation.GetAttribute("aria-label"));
        var links = navigation.QuerySelectorAll("a");
        Assert.Equal(["/", "/so-funktioniert-taxbear", "/datenschutz", "/impressum"], links.Select(link => link.GetAttribute("href")));
        Assert.Equal(["Startseite", "So funktioniert TaxBear", "Datenschutz", "Impressum"], links.Select(Html.Text));
        string?[] currentLinks = current is null ? [] : [current];
        Assert.Equal(currentLinks, links.Where(link => link.GetAttribute("aria-current") == "page").Select(link => link.GetAttribute("href")));
        Assert.Equal("TaxBear ist keine Steuerberatung und kein Angebot der Steuerverwaltung.", Html.Text(Assert.Single(footer.QuerySelectorAll("p"))));
    }

    /// <summary>
    /// Titel und eine Überschrift je Seite. Der Inhalt steht in der Hülle aus dem Entwurf (Spec 002, Task 2.4): auf der
    /// Startseite <c>hero</c>, auf den Inhaltsseiten die Lesespalte <c>reading</c>, die alles enthält.
    /// </summary>
    [Theory]
    [InlineData("/", "TaxBear – Steuerabzüge im Kanton Bern", "Welche Steuerabzüge kommen für dich in Frage?", "hero")]
    [InlineData("/so-funktioniert-taxbear", "So funktioniert TaxBear – TaxBear", "So funktioniert TaxBear", "reading")]
    [InlineData("/datenschutz", "Datenschutz – TaxBear", "Datenschutz", "reading")]
    [InlineData("/impressum", "Impressum – TaxBear", "Impressum", "reading")]
    public async Task Content_pages_have_their_title_and_one_heading(string path, string title, string heading, string wrapper)
    {
        var page = await Html.GetAsync(app.Factory, path);

        Assert.Equal(title, page.Title);
        var h1 = Assert.Single(page.QuerySelectorAll("h1"));
        Assert.Equal(heading, Html.Text(h1));
        Assert.Empty(page.QuerySelectorAll(".notice-demo"));
        var main = Html.MainOf(page);
        var first = main.FirstElementChild;
        Assert.Equal(["DIV", wrapper], [first?.TagName, first?.ClassName]);
        Assert.True(first!.Contains(h1), $"Die Überschrift steht nicht in {wrapper}.");
        if (wrapper == "reading")
        {
            Assert.Single(main.Children);
        }
    }

    /// <summary>
    /// AK-1.1 und AK-1.3; ohne angebotenes Steuerjahr kein Link zum Fragebogen, dafür derselbe Satz wie dort. Neben dem Titel
    /// steht Beary, dekorativ und nicht im Druck (Task 5.4), seit Spec 002, Task 2.4 auf runder Fläche wie im Entwurf: Bild
    /// und Text in je einer Hülle, die Einleitung als <c>lead</c>, der Hinweis zum Browser mit dem Symbol Info.
    /// </summary>
    [Fact]
    public async Task Start_page_explains_TaxBear_and_says_that_no_year_is_offered_yet()
    {
        var page = await Html.GetAsync(app.Factory, "/");
        var main = Html.MainOf(page);

        var hero = Assert.Single(main.QuerySelectorAll(".hero"));
        Assert.Equal(["DIV", "DIV"], hero.Children.Select(child => child.TagName));
        var disc = hero.Children[0];
        Assert.Equal(["hero-beary", "no-print"], disc.ClassList);
        var beary = Assert.Single(disc.Children);
        Assert.Equal(["IMG", string.Empty], [beary.TagName, beary.GetAttribute("alt")]);
        Assert.Equal(["200", "150"], [beary.GetAttribute("width"), beary.GetAttribute("height")]);
        var text = hero.Children[1];
        Assert.Equal(["hero-text"], text.ClassList);
        Assert.Equal(["H1", "P", "P", "P"], text.Children.Select(child => child.TagName));
        Assert.Equal(["lead"], text.Children[1].ClassList);
        Assert.Equal(["notice", "notice-info"], text.Children[2].ClassList);
        Assert.Equal(["svg", "SPAN"], text.Children[2].Children.Select(child => child.TagName));
        Assert.Equal("#i-info", text.Children[2].QuerySelector("use")?.GetAttribute("href"));
        Assert.Equal(
            [
                "TaxBear zeigt dir nach einigen einfachen Fragen, welche Steuerabzüge für dich in Frage kommen: für die Kantons- und Gemeindesteuern des Kantons Bern und für die direkte Bundessteuer. TaxBear ist für Personen gedacht, die im Kanton Bern wohnen und eine ordentliche Steuererklärung ausfüllen, ob angestellt, selbständig, nicht erwerbstätig oder pensioniert. TaxBear ist keine Steuerberatung und füllt keine Steuererklärung aus.",
                "Deine Antworten verlassen deinen Browser nicht. Fragebogen und Auswertung laufen auf deinem Gerät, der Server erhält deine Antworten nie. Mehr dazu unter Datenschutz.",
                "Zurzeit sind die Angaben für kein Steuerjahr geprüft. Der Fragebogen ist deshalb noch nicht verfügbar.",
            ],
            main.QuerySelectorAll("p").Select(Html.Text));
        var privacy = Assert.Single(main.QuerySelectorAll("p.notice"));
        Assert.Equal("/datenschutz", Assert.Single(privacy.QuerySelectorAll("a")).GetAttribute("href"));
        Assert.Empty(main.QuerySelectorAll("a[href='/fragebogen']"));
        Assert.Empty(main.QuerySelectorAll("h2"));
    }

    [Fact]
    public async Task Method_page_explains_the_method_and_says_that_no_year_is_offered_yet()
    {
        var page = await Html.GetAsync(app.Factory, "/so-funktioniert-taxbear");
        var main = Html.MainOf(page);

        Assert.Equal(["Fragen und Auswertung", "Woher die Angaben kommen", "Stand der Daten", "Grenzen"], main.QuerySelectorAll("h2").Select(Html.Text));
        Assert.Equal(
            "Zurzeit sind die Angaben für kein Steuerjahr geprüft. Der Fragebogen ist deshalb noch nicht verfügbar.",
            Html.Text(Html.After(main, "Stand der Daten").Single()));
        Assert.Empty(main.QuerySelectorAll("section.year-data"));
        Assert.Equal(
            [
                "berechnet keine Steuern und keine Steuerersparnis.",
                "füllt keine Steuererklärung aus und reicht nichts ein.",
                "gilt nur für natürliche Personen im Kanton Bern, für die Kantons- und Gemeindesteuern und die direkte Bundessteuer der Steuerjahre 2026 und 2027.",
                "passt nicht für Personen ohne Wohnsitz im Kanton Bern, bei Zuzug aus dem Ausland, Wegzug ins Ausland oder Tod während des Steuerjahrs und für Quellenbesteuerte ohne ordentliche Steuererklärung. Der Fragebogen sagt das zu Beginn und endet dann.",
                "zeigt keine Abzüge für Liegenschaften, etwa für Unterhaltskosten, nur einen Hinweis, wo sie in der Steuererklärung stehen.",
                "führt für Selbständige keine Buchhaltung: Den Geschäftsaufwand zeigt TaxBear als Checkliste ohne Beträge. Für Land- und Forstwirtschaft gibt es nur einen Hinweis auf die Wegleitung.",
                "ist kein Angebot der Steuerverwaltung des Kantons Bern oder der Eidgenössischen Steuerverwaltung. Ihre offiziellen Unterlagen verlinkt TaxBear bei jedem Abzug.",
            ],
            Html.After(main, "Grenzen").Last().QuerySelectorAll("li").Select(Html.Text));
    }

    /// <summary>
    /// Die Datenschutzerklärung nennt die Speicher des Browsers, «Daten löschen» und das Cookie (Task 3.3, AK-7.2), die
    /// Meldungen und das Rate-Limiting (Task 5.2, AK-5.1, AK-8.1), die Nutzungszahlen (Task 5.3, AK-8.3) und den Standort
    /// des Servers mit Hoster und Staat (Task 6.3; Art. 19 Abs. 4 DSG).
    /// </summary>
    [Fact]
    public async Task Privacy_page_names_the_storage_the_cookie_and_the_missing_operator()
    {
        var page = await Html.GetAsync(app.Factory, "/datenschutz");
        var main = Html.MainOf(page);

        Assert.Equal(
            [
                "Verantwortlich", "Deine Antworten bleiben in deinem Browser", "Speicher in deinem Browser", "Cookies",
                "Meldungen zu Fehlern und fehlenden Abzügen", "Anonyme Nutzungszahlen", "Zugriffe auf den Server", "Standort des Servers",
                "Kein Tracking und keine Dateien von Dritten", "Deine Rechte",
            ],
            main.QuerySelectorAll("h2").Select(Html.Text));
        Assert.Equal(
            ["Die Angaben zum Betreiber folgen, bevor TaxBear öffentlich zugänglich ist."],
            Html.After(main, "Verantwortlich").Select(Html.Text));
        Assert.Empty(main.QuerySelectorAll("address"));
        var storage = string.Join(" ", Html.After(main, "Speicher in deinem Browser").Select(Html.Text));
        Assert.Contains("(sessionStorage)", storage, StringComparison.Ordinal);
        Assert.Contains("«taxbear.fragebogen»", storage, StringComparison.Ordinal);
        Assert.Contains("Nur wenn du «Fortschritt auf diesem Gerät speichern» ankreuzt", storage, StringComparison.Ordinal);
        Assert.Contains("(localStorage)", storage, StringComparison.Ordinal);
        Assert.Contains("Mit «Daten löschen» unter jedem Schritt des Fragebogens", storage, StringComparison.Ordinal);
        Assert.Equal(
            "Darstellung: Wählst du «Hell» oder «Dunkel», speichert dein Browser diese Wahl im localStorage unter «taxbear.darstellung», damit TaxBear beim nächsten Besuch gleich so erscheint. Die Wahl verlässt deinen Browser nicht. Mit «System» entfernst du den Eintrag wieder.",
            Html.Text(Html.After(main, "Speicher in deinem Browser").Last()));
        Assert.StartsWith("TaxBear setzt nur ein technisch notwendiges Cookie", Html.Text(Html.After(main, "Cookies").Single()), StringComparison.Ordinal);
        Assert.Equal(
            "Meldest du einen Fehler oder einen fehlenden Abzug, schickt dein Browser deinen Text an den Server von TaxBear, zusammen mit der Art der Meldung, dem Steuerjahr und bei «Fehler melden» dem betroffenen Abzug. TaxBear speichert diese Angaben mit dem Zeitpunkt in seiner Datenbank, aber weder deine Antworten noch deine IP-Adresse oder den Typ deines Browsers. Nur der Betreiber liest die Meldungen, um Fehler in TaxBear zu beheben. TaxBear sichert die Datenbank täglich und löscht jede Sicherung nach 14 Tagen. Bitte trag keine persönlichen Angaben in den Text ein.",
            Html.Text(Html.After(main, "Meldungen zu Fehlern und fehlenden Abzügen").Single()));
        Assert.Equal(
            [
                "TaxBear zählt, wie viele Fragebogen pro Tag gestartet und wie viele abgeschlossen werden. Dafür schickt dein Browser je Fragebogen zwei kurze Nachrichten an den Server: die erste, wenn du die erste Karte mit «Weiter» verlässt, die zweite, wenn du die Auswertung oder den Hinweis «Hier endet der Fragebogen» erreichst. Sie sagen nur, ob der Fragebogen gestartet oder abgeschlossen wurde, enthalten weder Antworten noch das Steuerjahr, und dein Browser schickt dabei kein Cookie mit. Der Server erhöht damit nur die Zähler des Tages; wer gezählt wurde, lässt sich daraus nicht ablesen.",
                "Damit nichts doppelt zählt, merkt sich dein Browser im selben Eintrag wie deine Antworten, welche der beiden Nachrichten er schon geschickt hat. Nach «Daten löschen» zählt der nächste Fragebogen neu.",
            ],
            Html.After(main, "Anonyme Nutzungszahlen").Select(Html.Text));
        var server = Html.After(main, "Zugriffe auf den Server").Select(Html.Text).ToList();
        Assert.Equal(2, server.Count);
        Assert.EndsWith("die Logmeldungen des Servers enthalten weder deine IP-Adresse noch deine Antworten.", server[0], StringComparison.Ordinal);
        Assert.Equal(
            "Um Missbrauch zu verhindern, begrenzt TaxBear je IP-Adresse die Zahl der Anfragen an die Kataloge, der Meldungen und der Nachrichten für die Nutzungszahlen. Dafür hält der Server die IP-Adresse höchstens eine Viertelstunde im Arbeitsspeicher; gespeichert wird sie nicht.",
            server[1]);
        Assert.Equal(
            [
                "Der Server von TaxBear ist ein virtueller Server, den der Betreiber bei der netcup GmbH in Karlsruhe (Deutschland) mietet. Er steht in einem Rechenzentrum in Nürnberg (Deutschland). Dort liegen alle Daten, die TaxBear speichert, auch die Sicherungen der Datenbank; Kopien an anderen Orten gibt es nicht.",
                "netcup bearbeitet diese Daten nur im Auftrag des Betreibers (Auftragsbearbeitung). Deutschland gewährleistet nach Feststellung des Bundesrates einen angemessenen Datenschutz.",
            ],
            Html.After(main, "Standort des Servers").Select(Html.Text));
        var rights = Html.After(main, "Deine Rechte").First();
        Assert.EndsWith(
            "Personendaten können nur in einer Meldung stehen, wenn du sie selbst in den Text schreibst. Solche Meldungen löscht der Betreiber auf Verlangen; in den Sicherungen bleiben sie höchstens 14 Tage länger. Fragen zum Datenschutz schickst du an die Adresse im Impressum.",
            Html.Text(rights),
            StringComparison.Ordinal);
        Assert.Equal("/impressum", Assert.Single(rights.QuerySelectorAll("a")).GetAttribute("href"));
        Assert.Equal("Stand: Dezember 2026", Html.Text(Html.After(main, "Deine Rechte").Last()));
    }

    [Fact]
    public async Task Imprint_page_names_the_missing_operator_and_links_the_source_code()
    {
        var page = await Html.GetAsync(app.Factory, "/impressum");
        var main = Html.MainOf(page);

        Assert.Equal(["Betrieb und Inhalt", "Über TaxBear", "Haftung", "Quellcode"], main.QuerySelectorAll("h2").Select(Html.Text));
        Assert.Equal(["Die Angaben zum Betreiber folgen, bevor TaxBear öffentlich zugänglich ist."], Html.After(main, "Betrieb und Inhalt").Select(Html.Text));
        Assert.Empty(main.QuerySelectorAll("address"));
        var source = Html.After(main, "Quellcode").Single();
        Assert.Equal("Der Quellcode von TaxBear ist öffentlich und steht unter der MIT-Lizenz: github.com/juandroo1/TaxBear", Html.Text(source));
        Assert.Equal("https://github.com/juandroo1/TaxBear", Assert.Single(source.QuerySelectorAll("a")).GetAttribute("href"));
    }
}

/// <summary>
/// Veröffentlichter Katalog 2099 mit einem verifizierten Abzug und Angaben zum Betreiber (Task 5.1; AK-1.2): Steuerjahr
/// mit Stand der Daten, Quellen des ausgelieferten Katalogs, Betreiber in Impressum und Datenschutz.
/// </summary>
public sealed class PublishedContentTests(PublishedCatalogApp app) : IClassFixture<PublishedCatalogApp>
{
    [Fact]
    public async Task Start_page_names_the_published_year_with_the_date_of_the_data()
    {
        var page = await Html.GetAsync(app.Factory, "/");
        var main = Html.MainOf(page);

        Assert.Empty(page.QuerySelectorAll(".notice-demo"));
        var questionnaire = Assert.Single(main.QuerySelectorAll("a[href='/fragebogen']"));
        Assert.Equal("Zum Fragebogen", Html.Text(questionnaire));
        Assert.Equal(["button", "button-primary"], questionnaire.ClassList);
        Assert.Equal(["#i-pfeil"], questionnaire.QuerySelectorAll("use").Select(use => use.GetAttribute("href")));
        Assert.Equal(["Steuerjahre"], main.QuerySelectorAll("h2").Select(Html.Text));
        var years = Assert.Single(main.QuerySelectorAll("section.home-years"));
        Assert.Equal("steuerjahre", years.GetAttribute("aria-labelledby"));
        Assert.Equal("steuerjahre", Assert.Single(years.QuerySelectorAll("h2")).Id);
        var year = Assert.Single(years.QuerySelectorAll("ul.year-list > li"));
        Assert.Equal(["year-card"], year.ClassList);
        Assert.Equal(["STRONG", "SPAN"], year.Children.Select(child => child.TagName));
        Assert.Equal(["Steuerjahr 2099, Steuererklärung 2100", "Stand der Daten: 20. Juni 2099"], year.Children.Select(Html.Text));
        Assert.Equal(
            "Der Stand der Daten ist der Tag, an dem zuletzt eine Angabe gegen ihre Quelle geprüft wurde.",
            Html.Text(main.QuerySelectorAll("p").Last()));
    }

    /// <summary>Die Quellen sind die des ausgelieferten Katalogs, in seiner Reihenfolge, mit Link in einem neuen Tab.</summary>
    [Fact]
    public async Task Method_page_shows_the_data_and_the_sources_of_the_published_year()
    {
        var page = await Html.GetAsync(app.Factory, "/so-funktioniert-taxbear");
        var year = Assert.Single(Html.MainOf(page).QuerySelectorAll("section.year-data"));

        Assert.Equal("Steuerjahr 2099, Steuererklärung 2100", Html.Text(Assert.Single(year.QuerySelectorAll("h3"))));
        Assert.Equal(
            ["Stand der Daten: 20. Juni 2099", "Abzüge und Hinweise: 1", "Ort in der Steuererklärung: gemäss Wegleitung 2098", "Ort in TaxMe-Online: gemäss TaxMe-Online 2098"],
            Html.Facts(year));
        SourceListMatches(year, app.Expected);
    }

    [Theory]
    [InlineData("/datenschutz", "Verantwortlich")]
    [InlineData("/impressum", "Betrieb und Inhalt")]
    public async Task Privacy_and_imprint_pages_name_the_operator(string path, string heading)
    {
        var page = await Html.GetAsync(app.Factory, path);
        var section = Html.After(Html.MainOf(page), heading);

        var address = section.Last();
        Assert.Equal("ADDRESS", address.TagName);
        Assert.Equal(
            [PublishedCatalogApp.OperatorName, PublishedCatalogApp.OperatorAddress, PublishedCatalogApp.OperatorEmail],
            address.Children.Select(Html.Text));
        Assert.Equal($"mailto:{PublishedCatalogApp.OperatorEmail}", Assert.Single(address.QuerySelectorAll("a")).GetAttribute("href"));
        string[] lead = path == "/datenschutz" ? ["Verantwortlich für TaxBear ist:"] : [];
        Assert.Equal(lead, section.SkipLast(1).Select(Html.Text));
        Assert.Empty(page.QuerySelectorAll(".operator-missing"));
    }

    internal static void SourceListMatches(IElement year, TaxYearCatalog expected)
    {
        var details = Assert.Single(year.QuerySelectorAll("details.year-sources"));
        Assert.False(details.HasAttribute("open"));
        Assert.Equal($"Quellen ({expected.Sources.Count})", Html.Text(Assert.Single(details.QuerySelectorAll("summary"))));
        Assert.Equal("Die Links öffnen die offiziellen Quellen in einem neuen Tab.", Html.Text(Assert.Single(details.QuerySelectorAll("p"))));
        var items = details.QuerySelectorAll("ul.source-list > li");
        Assert.Equal(expected.Sources.Count, items.Length);
        Assert.All(expected.Sources.Zip(items), pair =>
        {
            var (source, item) = pair;
            var link = Assert.Single(item.QuerySelectorAll("a"));
            Assert.Equal(source.Title, Html.Text(link));
            Assert.Equal(source.Url, link.GetAttribute("href"));
            Assert.Equal("_blank", link.GetAttribute("target"));
            Assert.Equal("noopener noreferrer", link.GetAttribute("rel"));
            Assert.Equal([source.Version, source.Publisher], item.QuerySelectorAll(".source-meta").Select(Html.Text));
        });
    }
}

/// <summary>
/// Demo-Modus mit dem Entwurf 2099 (<c>TAXBEAR_SHOW_UNVERIFIED=true</c>): Startseite und «So funktioniert TaxBear»
/// markieren das Steuerjahr als Entwurf (Task 5.1; CLAUDE.md, Verifizierung). Den Hinweis auf die Demo nennt die Kopfzeile,
/// nicht die Seite selbst (Spec 002, AK-1.2; DemoModeTests).
/// </summary>
public sealed class DraftContentTests(DraftCatalogApp app) : IClassFixture<DraftCatalogApp>
{
    [Fact]
    public async Task Start_page_marks_the_draft_year()
    {
        var main = Html.MainOf(await Html.GetAsync(app.Factory, "/"));

        Assert.Empty(main.QuerySelectorAll(".notice-demo"));
        var year = Assert.Single(main.QuerySelectorAll("ul.year-list > li.year-card"));
        Assert.Equal(
            ["Steuerjahr 2099, Steuererklärung 2100", "Entwurf, Stand der Daten: noch nichts verifiziert"],
            year.Children.Select(Html.Text));
        Assert.Single(main.QuerySelectorAll("a[href='/fragebogen']"));
    }

    [Fact]
    public async Task Method_page_marks_the_draft_year_and_lists_all_its_sources()
    {
        var expected = TaxYearCatalogOf(app);
        var main = Html.MainOf(await Html.GetAsync(app.Factory, "/so-funktioniert-taxbear"));
        var year = Assert.Single(main.QuerySelectorAll("section.year-data"));

        Assert.Empty(main.QuerySelectorAll(".notice-demo"));
        Assert.Equal(2, expected.Deductions.Count);
        Assert.Equal(
            ["Entwurf, Stand der Daten: noch nichts verifiziert", "Abzüge und Hinweise: 2", "Ort in der Steuererklärung: gemäss Wegleitung 2098", "Ort in TaxMe-Online: gemäss TaxMe-Online 2098"],
            Html.Facts(year));
        PublishedContentTests.SourceListMatches(year, expected);
    }

    private static TaxYearCatalog TaxYearCatalogOf(DraftCatalogApp app) =>
        System.Text.Json.JsonSerializer.Deserialize(app.Expected, CatalogContractJsonContext.Default.TaxYearCatalog)!;
}

/// <summary>Die App mit dem Entwurf 2099 ohne <c>TAXBEAR_SHOW_UNVERIFIED</c>: Sie bietet kein Steuerjahr an.</summary>
public sealed class UnpublishedCatalogApp : IAsyncDisposable
{
    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public UnpublishedCatalogApp(PostgresServer postgres) =>
        Factory = new CatalogAppFactory(postgres, string.Empty, fixture.Directory);

    internal CatalogAppFactory Factory { get; }

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        fixture.Dispose();
    }
}

/// <summary>
/// Die App mit dem veröffentlichten Katalog 2099: der Abzug und seine Parameter verifiziert, zuletzt am 20. Juni 2099;
/// dazu erfundene Angaben zum Betreiber.
/// </summary>
public sealed class PublishedCatalogApp : IAsyncDisposable
{
    internal const string OperatorName = "Testbetrieb TaxBear";

    internal const string OperatorAddress = "Testweg 1, 9999 Testdorf";

    internal const string OperatorEmail = "kontakt@example.invalid";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public PublishedCatalogApp(PostgresServer postgres)
    {
        fixture.VerifyParameter("be", "testabzug.max", "2099-06-10");
        fixture.VerifyParameter("be", "testabzug.stichtag", "2099-06-11");
        fixture.VerifyParameter("ch", "testabzug.max", "2099-06-12");
        fixture.VerifyDeduction("testabzug", "2099-06-20");
        fixture.Publish();
        Expected = CatalogExport.Export(CatalogValidator.Validate(fixture.Directory, CatalogFixture.Today).Years.Single(), includeUnverified: false);
        Factory = new CatalogAppFactory(postgres, string.Empty, fixture.Directory)
        {
            Operator = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [OperatorInfo.NameSetting] = OperatorName,
                [OperatorInfo.AddressSetting] = $"  {OperatorAddress} ",
                [OperatorInfo.EmailSetting] = OperatorEmail,
            },
        };
    }

    /// <summary>Der Katalog 2099, wie die API ihn öffentlich liefert.</summary>
    internal TaxYearCatalog Expected { get; }

    internal CatalogAppFactory Factory { get; }

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        fixture.Dispose();
    }
}

/// <summary>Seiten des Servers als HTML lesen.</summary>
internal static partial class Html
{
    public static async Task<IHtmlDocument> GetAsync(CatalogAppFactory factory, string path, HttpStatusCode status = HttpStatusCode.OK)
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(status, response.StatusCode);
        return new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    public static IElement MainOf(IHtmlDocument page) => Assert.Single(page.QuerySelectorAll("main"));

    /// <summary>Die Angaben eines Steuerjahrs auf «So funktioniert TaxBear»: die Liste direkt unter seiner Überschrift.</summary>
    public static IEnumerable<string> Facts(IElement year) =>
        Assert.Single(year.Children, child => child.TagName == "UL").Children.Select(Text);

    /// <summary>Text ohne Zeilenumbrüche und doppelte Leerzeichen aus dem Markup.</summary>
    public static string Text(IElement element) => Whitespace().Replace(element.TextContent, " ").Trim();

    /// <summary>Die Elemente nach der Überschrift <c>h2</c> mit diesem Text bis zur nächsten <c>h2</c>.</summary>
    public static IReadOnlyList<IElement> After(IElement main, string heading)
    {
        var start = Assert.Single(main.QuerySelectorAll("h2"), element => Text(element) == heading);
        var elements = new List<IElement>();
        for (var element = start.NextElementSibling; element is not null && element.TagName != "H2"; element = element.NextElementSibling)
        {
            elements.Add(element);
        }

        return elements;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
