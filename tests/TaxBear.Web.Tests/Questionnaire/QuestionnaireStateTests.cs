using TaxBear.Web.Client.State;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Zustand des Fragebogens in beiden Speichern (Entscheidungsprotokoll vom 2026-12-14, Task 3.3, AK-2.6): Der
/// sessionStorage hat Vorrang, ein Eintrag im localStorage heisst Zustimmung, «Daten löschen» leert beide, und ohne
/// Speicher bleibt der Zustand im Arbeitsspeicher.
/// </summary>
public sealed class QuestionnaireStateTests
{
    private const string Key = QuestionnaireState.StorageKey;
    private const string InTab = """{"version":1,"taxYear":2026,"position":"haushalt@household","visited":["steuerpflicht@household"],"answers":{"resident_in_bern":true,"persons":[{}]}}""";
    private const string OnDevice = """{"version":1,"taxYear":2027,"position":"steuerpflicht@household","visited":[],"answers":{"resident_in_bern":false,"persons":[{}]}}""";

    private readonly FakeBrowserStorage storage = new();

    [Theory]
    [InlineData(InTab, OnDevice, 2026, true)]
    [InlineData(null, OnDevice, 2027, true)]
    [InlineData("{kaputt", OnDevice, 2027, true)]
    [InlineData(InTab, null, 2026, false)]
    [InlineData(null, "{kaputt", null, true)]
    [InlineData(null, null, null, false)]
    public async Task Load_prefers_the_tab_and_takes_an_entry_on_the_device_as_consent(string? tab, string? device, int? taxYear, bool saveOnDevice)
    {
        FakeBrowserStorage.Put(storage.Tab, tab);
        FakeBrowserStorage.Put(storage.Device, device);

        var state = await LoadedAsync();

        Assert.Equal(taxYear, state.TaxYear);
        Assert.Equal(saveOnDevice, state.SaveOnDevice);
        Assert.True(state.StorageAvailable);
    }

    /// <summary>Ein neuer Tab übernimmt den Stand vom Gerät; ohne Kreuz bleibt er dann im Tab.</summary>
    [Fact]
    public async Task A_new_tab_copies_the_progress_from_the_device_into_its_own_storage()
    {
        FakeBrowserStorage.Put(storage.Device, OnDevice);

        var state = await LoadedAsync();
        await state.SetSaveOnDeviceAsync(false);

        Assert.Empty(storage.Device);
        Assert.Contains("\"taxYear\":2027", storage.Tab[Key], StringComparison.Ordinal);
        Assert.Contains("\"resident_in_bern\":false", storage.Tab[Key], StringComparison.Ordinal);
    }

    /// <summary>Mit dem Stand vom Gerät übernimmt ein neuer Tab auch die geschickten Nachrichten: Er zählt nicht neu.</summary>
    [Fact]
    public async Task A_new_tab_takes_the_reported_messages_from_the_device()
    {
        FakeBrowserStorage.Put(storage.Device, OnDevice.Replace("\"visited\":[]", "\"visited\":[],\"reported\":[\"started\"]", StringComparison.Ordinal));

        var state = await LoadedAsync();

        Assert.Equal(["started"], state.Reported);
        Assert.Contains("\"reported\":[\"started\"]", storage.Tab[Key], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Load_reads_the_storages_once_per_runtime()
    {
        FakeBrowserStorage.Put(storage.Tab, InTab);
        var state = await LoadedAsync();
        storage.Tab.Clear();

        await state.LoadAsync();

        Assert.Equal(2026, state.TaxYear);
        Assert.Equal(["sessionStorage.getItem", "localStorage.getItem"], storage.Calls.Select(call => call.Identifier));
    }

    [Fact]
    public async Task Save_writes_the_device_only_with_consent()
    {
        var state = await LoadedAsync();
        state.SetTaxYear(2026);
        await state.SaveAsync();
        Assert.Contains("\"taxYear\":2026", storage.Tab[Key], StringComparison.Ordinal);
        Assert.Empty(storage.Device);

        // Kreuzt ein anderer Tab das Kästchen an, gilt das für diesen Tab erst, wenn auch hier das Kreuz gesetzt wird.
        FakeBrowserStorage.Put(storage.Device, OnDevice);
        await state.SaveAsync();
        Assert.Equal(OnDevice, storage.Device[Key]);

        await state.SetSaveOnDeviceAsync(true);
        Assert.True(state.SaveOnDevice);
        Assert.Equal(storage.Tab[Key], storage.Device[Key]);

        state.SetPosition("haushalt@household");
        await state.SaveAsync();
        Assert.Contains("\"position\":\"haushalt@household\"", storage.Device[Key], StringComparison.Ordinal);
        Assert.Equal(storage.Tab[Key], storage.Device[Key]);

        await state.SetSaveOnDeviceAsync(false);
        Assert.False(state.SaveOnDevice);
        Assert.Empty(storage.Device);
        Assert.True(storage.Tab.ContainsKey(Key));
    }

    /// <summary>Hat ein anderer Tab den Eintrag im localStorage gelöscht, fehlt die Zustimmung auch hier.</summary>
    [Fact]
    public async Task Save_stops_writing_the_device_after_another_tab_removed_the_entry()
    {
        FakeBrowserStorage.Put(storage.Device, OnDevice);
        var state = await LoadedAsync();
        storage.Device.Clear();

        await state.SaveAsync();
        await state.SaveAsync();

        Assert.False(state.SaveOnDevice);
        Assert.Empty(storage.Device);
        Assert.Contains("\"taxYear\":2027", storage.Tab[Key], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Clear_empties_the_memory_and_both_storages()
    {
        FakeBrowserStorage.Put(storage.Tab, InTab);
        FakeBrowserStorage.Put(storage.Device, OnDevice);
        var state = await LoadedAsync();
        state.MarkVisited("haushalt@household");
        Assert.True(state.MarkReported("started"));
        Assert.False(state.MarkReported("started"));

        await state.ClearAsync();

        Assert.Empty(storage.Tab);
        Assert.Empty(storage.Device);
        Assert.Null(state.TaxYear);
        Assert.Null(state.Position);
        Assert.Empty(state.Visited);
        Assert.Empty(state.Reported);
        Assert.Same(StoredQuestionnaire.EmptyAnswers, state.Answers);
        Assert.False(state.SaveOnDevice);

        await state.SaveAsync();
        Assert.True(storage.Tab.ContainsKey(Key));
        Assert.DoesNotContain("reported", storage.Tab[Key], StringComparison.Ordinal);
        Assert.Empty(storage.Device);
    }

    /// <summary>Ohne Speicher bleibt alles im Arbeitsspeicher; «Daten löschen» versucht es trotzdem in beiden Speichern.</summary>
    [Fact]
    public async Task Blocked_storage_keeps_the_state_in_memory()
    {
        storage.Blocked = true;
        var state = await LoadedAsync();
        Assert.False(state.StorageAvailable);
        Assert.Null(state.TaxYear);

        state.SetTaxYear(2026);
        await state.SaveAsync();
        await state.SetSaveOnDeviceAsync(true);

        Assert.False(state.SaveOnDevice);
        Assert.Equal(2026, state.TaxYear);
        Assert.Equal(["sessionStorage.getItem"], storage.Calls.Select(call => call.Identifier));

        await state.ClearAsync();

        Assert.Null(state.TaxYear);
        Assert.Equal(
            ["sessionStorage.getItem", "sessionStorage.removeItem", "localStorage.removeItem"],
            storage.Calls.Select(call => call.Identifier));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Storage_that_fails_later_switches_to_memory(bool whileTicking)
    {
        FakeBrowserStorage.Put(storage.Device, whileTicking ? null : OnDevice);
        var state = await LoadedAsync();
        storage.Blocked = true;

        if (whileTicking)
        {
            await state.SetSaveOnDeviceAsync(true);
        }
        else
        {
            await state.SaveAsync();
        }

        Assert.False(state.StorageAvailable);
        Assert.False(state.SaveOnDevice);
    }

    private async Task<QuestionnaireState> LoadedAsync()
    {
        var state = new QuestionnaireState(storage);
        await state.LoadAsync();
        return state;
    }
}
