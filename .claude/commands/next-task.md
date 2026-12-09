Lies `CLAUDE.md` sowie `specs/001-taxbear-np-bern/spec.md`, `plan.md` und `tasks.md`.

Bearbeite den Task $ARGUMENTS. Ist nichts angegeben, nimm den ersten offenen Task in `tasks.md`.

1. `git checkout main && git pull`, dann Branch `task/<nr>-<kurzname>` anlegen (Ausnahme: Task 0.1 direkt auf `main`, siehe tasks.md).
2. Fasse zusammen, was der Task verlangt und welche Akzeptanzkriterien aus `spec.md` betroffen sind. Nenne ausdrücklich, ob der Task Regeln, Parameter oder Texte mit steuerlichem Inhalt berührt.
3. Bei steuerlichen Inhalten: Nenne die Quellen und Fundstellen, die du verwenden willst. Erfinde keine Werte. Was du in den Quellen nicht eindeutig findest, sammelst du als Frage an mich.
4. Prüfe bei neuen Framework-Funktionen (Blazor, EF Core, Playwright) die aktuelle Doku, bevor du Code schreibst.
5. Schlage einen kurzen Umsetzungsplan vor (Dateien, Tests, Texte für Nutzer im Wortlaut, Änderungen an Docker oder `.env.example`, offene Punkte) und warte auf meine Bestätigung.
6. Setze den Task um, inklusive Tests. Passe Dockerfile, Compose-Dateien und `.env.example` im selben Task an, falls nötig.
7. Führe `dotnet build -warnaserror`, `dotnet format --verify-no-changes`, `dotnet test` und bei Katalogänderungen `catalog validate` aus und behebe Fehler.
8. Prüfe den Stack: `docker compose up -d --build`, `db` und `web` healthy, die Funktion unter `http://127.0.0.1:8080` nutzbar. Bei UI-Änderungen zusätzlich auf 390 px Breite und mit Tastatur prüfen.
9. Hake den Task in `tasks.md` ab, aktualisiere README und `.env.example` falls nötig, ergänze bei Abweichungen das Entscheidungsprotokoll in `plan.md`.
10. Committe in sinnvollen Schritten (Conventional Commits, Englisch), pushe den Branch und eröffne mit `gh pr create` einen Pull Request gemäss `CLAUDE.md` (bei Regel- oder Parameteränderungen mit Label `fachlich`). Nicht mergen.
