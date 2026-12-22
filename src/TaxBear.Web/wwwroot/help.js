// «Warum fragen wir das?» im Fragebogen (Spec 002, Task 2.5; plan.md, Abschnitt 3). Blazor rendert den Knopf mit
// aria-expanded="false" und die Blase mit hidden und ändert beide nie; dieses Skript öffnet und schliesst die Blase wie das
// Skript des freigegebenen Entwurfs:
// - Mit der Maus erscheint sie nach 120 ms und bleibt, solange die Maus auf Symbol oder Blase steht. 250 ms nachdem die
//   Maus beide verlassen hat, schliesst sie; so erreicht die Maus die Blase auch über den Abstand zum Symbol (WCAG 1.4.13).
// - Klick, Tipp, Enter oder Leertaste halten sie offen. Ein zweiter Klick, ein Tipp auf die Blase, ein Klick daneben oder
//   Escape schliesst sie; Escape wirkt auf der ganzen Seite, ohne dass Maus oder Fokus sich bewegen müssen (WCAG 1.4.13).
// - Wechselt der Fokus auf ein Element ausserhalb der Hilfe, z. B. mit Tab, schliesst die so geöffnete Blase; sonst läge
//   sie über der Antwort mit dem Fokus (WCAG 2.4.11; Spec 001, Task 6.4c). Eine Blase nur unter der Maus bleibt.
// - Offen ist höchstens eine.
// - Ein Tipp auf Text löst in WebKit von Playwright keinen click aus, solange nur das document darauf hört (Task 3.2).
//   Die offene Blase hört deshalb selbst auf click, und ein Tipp mit Finger oder Stift daneben schliesst sie schon mit
//   pointerup. Beim Wischen zum Scrollen melden die Browser pointercancel statt pointerup; sie bleibt offen (Task 3.3).
// Das Skript lädt async auf jeder Seite und meldet sich am document an, dazu an jeder Blase, die es öffnet; so wirkt es
// auch nach Seitenwechseln mit Enhanced Navigation und auf Karten, die Blazor später rendert. Es enthält keine Texte.
(() => {
    'use strict';

    const openDelay = 120;
    const closeDelay = 250;
    const timers = new WeakMap();

    function bubbleOf(toggle) {
        return toggle.closest('.help')?.querySelector(':scope > .help-bubble') ?? null;
    }

    // Der eigene Listener der offenen Blase: Erst mit ihm meldet WebKit einen Tipp auf sie als click. Schliessen tut
    // der Listener am document. Dieselbe Funktion ein zweites Mal anzumelden fügt nichts hinzu.
    function noticeTap() {
        // Nichts zu tun.
    }

    // Öffnet oder schliesst eine Blase. Angeheftet («pinned») heisst: per Klick, Tipp oder Tastatur geöffnet; dann schliesst
    // sie nicht, wenn die Maus geht. Geschrieben wird nur, was sich ändert.
    function set(toggle, open, pinned) {
        const bubble = bubbleOf(toggle);
        if (!toggle.isConnected || !bubble) {
            return;
        }

        if (open) {
            for (const other of document.querySelectorAll('.help-toggle[aria-expanded="true"]')) {
                if (other !== toggle) {
                    set(other, false, false);
                }
            }
        }

        const expanded = String(open);
        if (toggle.getAttribute('aria-expanded') !== expanded) {
            toggle.setAttribute('aria-expanded', expanded);
        }

        if (bubble.hidden === open) {
            bubble.hidden = !open;
        }

        if (open) {
            bubble.addEventListener('click', noticeTap);
        }

        if (open && pinned) {
            toggle.dataset.pinned = 'true';
        } else if ('pinned' in toggle.dataset) {
            delete toggle.dataset.pinned;
        }
    }

    function closeAll() {
        for (const toggle of document.querySelectorAll('.help-toggle[aria-expanded="true"]')) {
            set(toggle, false, false);
        }
    }

    // Die Maus kommt zu Symbol oder Blase oder verlässt beide; eine angeheftete Blase bleibt.
    function hover(help, entering) {
        const toggle = help.querySelector(':scope > .help-toggle');
        if (!toggle || toggle.dataset.pinned === 'true') {
            return;
        }

        clearTimeout(timers.get(help));
        timers.set(help, setTimeout(() => set(toggle, entering, false), entering ? openDelay : closeDelay));
    }

    // Ein Ereignis der Maus über einer Hilfe, ausser die Maus bewegt sich innerhalb derselben Hilfe. Touch und Stift öffnen
    // die Blase mit dem Tipp (click).
    function helpOf(event) {
        if (event.pointerType !== 'mouse' || !(event.target instanceof Element)) {
            return null;
        }

        const help = event.target.closest('.help');
        return help && !(event.relatedTarget instanceof Node && help.contains(event.relatedTarget)) ? help : null;
    }

    document.addEventListener('click', event => {
        if (!(event.target instanceof Element)) {
            return;
        }

        const toggle = event.target.closest('.help-toggle');
        if (toggle) {
            clearTimeout(timers.get(toggle.closest('.help')));
            const pinned = toggle.dataset.pinned === 'true';
            set(toggle, !pinned, !pinned);
            return;
        }

        const owner = event.target.closest('.help-bubble')?.closest('.help')?.querySelector(':scope > .help-toggle');
        if (owner) {
            set(owner, false, false);
            return;
        }

        closeAll();
    });

    // Ein Tipp mit Finger oder Stift neben die Hilfe schliesst sie, auch wenn kein click folgt. Die Maus schliesst mit
    // dem click; einen Tipp auf Symbol oder Blase behandelt ebenfalls der click.
    document.addEventListener('pointerup', event => {
        const touch = event.pointerType === 'touch' || event.pointerType === 'pen';
        if (touch && event.target instanceof Element && !event.target.closest('.help')) {
            closeAll();
        }
    });

    document.addEventListener('pointerover', event => {
        const help = helpOf(event);
        if (help) {
            hover(help, true);
        }
    });

    document.addEventListener('pointerout', event => {
        const help = helpOf(event);
        if (help) {
            hover(help, false);
        }
    });

    document.addEventListener('focusin', event => {
        for (const toggle of document.querySelectorAll('.help-toggle[data-pinned="true"]')) {
            if (event.target instanceof Node && !toggle.closest('.help')?.contains(event.target)) {
                set(toggle, false, false);
            }
        }
    });

    document.addEventListener('keydown', event => {
        if (event.key === 'Escape') {
            closeAll();
        }
    });
})();
