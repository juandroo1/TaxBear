// Darstellung «System», «Hell» oder «Dunkel» (Spec 002, AK-2.1 bis AK-2.5; plan.md, Abschnitt 4). Das Skript läuft
// blockierend im <head>, vor dem CSS, damit die Seite gleich in der gewählten Darstellung erscheint. Es enthält keine
// Texte: Die Namen der Wahl stehen im Markup der Kopfzeile.
(() => {
    'use strict';

    // Der Eintrag im localStorage, wie ihn die Datenschutzerklärung nennt. «System» entfernt ihn.
    const key = 'taxbear.darstellung';
    const themes = { hell: 'light', dunkel: 'dark' };
    const entries = { light: 'hell', dark: 'dunkel' };
    const order = ['system', 'light', 'dark'];
    const root = document.documentElement;

    let current = stored();

    function stored() {
        try {
            return themes[localStorage.getItem(key)] ?? 'system';
        } catch {
            return 'system';
        }
    }

    function store(value) {
        try {
            if (value === 'system') {
                localStorage.removeItem(key);
            } else {
                localStorage.setItem(key, entries[value]);
            }
        } catch {
            // Ohne Speicher gilt die Wahl im Tab bis zum nächsten Laden der Seite.
        }
    }

    // Setzt data-theme auf <html> und zeigt die Wahl im Umschalter. Der Server rendert den Umschalter mit hidden: Ohne
    // JavaScript fehlt er, und die Seite folgt dem Gerät. Geschrieben wird nur, was sich ändert: Jede Änderung zwingt den
    // Browser, Stil und Anordnung neu zu berechnen.
    function apply() {
        if (current === 'system') {
            if ('theme' in root.dataset) {
                delete root.dataset.theme;
            }
        } else if (root.dataset.theme !== current) {
            root.dataset.theme = current;
        }

        for (const input of document.querySelectorAll('.theme-switch input')) {
            const checked = input.value === current;
            if (input.checked !== checked) {
                input.checked = checked;
            }
        }

        for (const button of document.querySelectorAll('.theme-cycle')) {
            if (button.dataset.value !== current) {
                button.dataset.value = current;
            }
        }

        for (const control of document.querySelectorAll('.theme-switch[hidden], .theme-cycle[hidden]')) {
            control.hidden = false;
        }
    }

    function choose(value) {
        if (order.includes(value)) {
            current = value;
            store(value);
            apply();
        }
    }

    apply();

    // Ab Tablet: drei Radioknöpfe.
    document.addEventListener('change', event => {
        if (event.target instanceof Element && event.target.matches('.theme-switch input')) {
            choose(event.target.value);
        }
    });

    // Auf dem Smartphone: Jeder Tipp auf den Knopf schaltet weiter, der Fokus bleibt auf ihm. Nicht alle Screenreader lesen
    // seinen neuen Namen vor; deshalb meldet die Live-Region die Wahl mit demselben Text.
    document.addEventListener('click', event => {
        const button = event.target instanceof Element ? event.target.closest('.theme-cycle') : null;
        if (!button) {
            return;
        }

        choose(order[(order.indexOf(current) + 1) % order.length]);
        const name = button.querySelector(`.theme-name-${current}`);
        const status = document.querySelector('.theme-status');
        if (name && status) {
            status.textContent = name.textContent;
        }
    });

    // Andere Tabs desselben Browsers.
    window.addEventListener('storage', event => {
        if (event.key === key || event.key === null) {
            current = stored();
            apply();
        }
    });

    // Den Umschalter zeigt das Skript, sobald der Parser ihn eingefügt hat, also vor dem ersten Zeichnen. Bei
    // DOMContentLoaded wäre die Seite schon gezeichnet: Der Umschalter erschiene nachträglich, und Blazor müsste gleich
    // danach die ganze Seite neu anordnen; das verzögerte den Start von WebAssembly (Task 2.3, gemessen).
    const parsed = new MutationObserver(() => {
        if (document.querySelector('.theme-cycle')) {
            parsed.disconnect();
            apply();
        }
    });

    // Enhanced Navigation: Blazor entfernt beim Abgleich data-theme und rendert den Umschalter neu; gleich danach, bevor
    // der Browser zeichnet, feuert enhancedload. Bei DOMContentLoaded ist Blazor gestartet.
    function ready() {
        parsed.disconnect();
        apply();
        window.Blazor?.addEventListener?.('enhancedload', apply);
    }

    if (document.readyState === 'loading') {
        parsed.observe(root, { childList: true, subtree: true });
        document.addEventListener('DOMContentLoaded', ready);
    } else {
        ready();
    }
})();
