// Auswertung im Fragebogen (Spec 002, Task 2.6; plan.md, Abschnitt 3). Blazor hält fest, welche Ergebnis- und
// Tippkarten offen sind, und klappt sie mit dem Knopf im Titel auf und zu. Dieses Skript ergänzt wie das Skript des
// freigegebenen Entwurfs zwei Dinge, die nur JavaScript kann:
// - Ein Klick irgendwo auf eine zugeklappte Karte klappt sie auf, ausser wer gerade Text markiert hat. Das Skript
//   leitet den Klick an den Knopf im Titel weiter; eine Fläche über dem Inhalt gibt es nicht. Tastatur und Screenreader
//   nutzen den Knopf selbst.
// - Ein Knopf der Übersicht scrollt den Titel seiner Gruppe an den Anfang des Fensters und setzt den Fokus darauf, ohne
//   die Adresse zu ändern (AK-3.3). focus() allein scrollte den Titel nur in die Mitte.
// Das Skript lädt async auf jeder Seite und meldet sich wie help.js nur am document an; so hängt kein Request vom
// Fortschritt im Fragebogen ab. Es enthält keine Texte.
(() => {
    'use strict';

    document.addEventListener('click', event => {
        if (!(event.target instanceof Element)) {
            return;
        }

        const link = event.target.closest('.group-link[data-target]');
        if (link) {
            const heading = document.getElementById(link.dataset.target);
            if (heading) {
                heading.scrollIntoView({ block: 'start' });
                heading.focus({ preventScroll: true });
            }

            return;
        }

        // Der Knopf im Titel gehört Blazor; was sonst selbst etwas tut, dem Browser.
        if (event.target.closest('.result-card-toggle, a, button, input, textarea, select, summary, label')) {
            return;
        }

        const toggle = event.target.closest('.result-card')
            ?.querySelector(':scope > h4 > .result-card-toggle[aria-expanded="false"]');
        if (toggle && !String(window.getSelection())) {
            toggle.click();
        }
    });
})();
