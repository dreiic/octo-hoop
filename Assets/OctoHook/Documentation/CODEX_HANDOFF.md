# Octo Hook — predaja projekta desktop Codexu

Pripremljeno 7. decembra 2026. za Edisa Dreića, macOS.
Ovaj dokument prenosi kontekst prethodnog razgovora. Ne predstavlja gotovu Unity igru: paket trenutno sadrži početne vizuale, specifikaciju i plan provjere. Scene, skripte, prefabi i igranje tek treba da budu implementirani i provjereni u stvarnom projektu.

## Cilj i kontekst

Edis razvija svoju prvu mobilnu arkadnu igru u Unityju. Želi jednostavno upravljanje jednom rukom, jasnu sliku i zabavno ponavljanje kratkih nivoa. Naziv je Octo Hook. Inspiracija je osjećaj držanja i puštanja iz igara sa hook mehanikom. Lik je mala narandžasta hobotnica koja se jednim dugim krakom zakači za kuhinjske predmete, zaljulja, odleti i stigne do čaše vode. Kašika koja reaguje na doskok je prepoznatljiv dodatak. Stil i svijet su originalni; ne praviti stickman ili drift igru.

Prva isporuka je privlačna, igriva cjelina od tri nivoa u kuhinji, pogodna za probu sa testerima. Kasniji cilj su iOS/Android izdanje, reklame i sistemi napretka. Sada se radi osnovna igra prema priloženom GAME_BRIEF.md. Jedan prompt nije dokaz da je išta napravljeno ili testirano.

## Radno okruženje

Na korisnikovom screenshotu vidi se projekat First Game, Unity 6.6 (6000.6.12f1), macOS, SampleScene, Main Camera i Global Light 2D. Vidi se i kompilacija Unity AI Assistant paketa. Precizan lokalni put, verzije paketa, renderer i input konfiguracija moraju se provjeriti u stvarnom projektu.

Radi u lokalnom folderu koji sadrži Assets, Packages i ProjectSettings, istom koji je otvoren u Unity Editoru. Za ovu početnu sesiju koristi postojeći lokalni checkout. Provjeri stvarni projectPath koji prijavljuje Editor; drugo kopirano stablo ili worktree nije isti projekat.

## Povezivanje sa Unityjem

Koristi zvanični Unity plugin i njegove aktuelne instrukcije. Codex koji ima shell treba prvenstveno da koristi Unity CLI za kontrolu Editora. Na macOS-u integracija je lokalna; ne pokušavaj da se povežeš sa drugim računarom ili cloud Editorom.

1. Provjeri da je Unity plugin instaliran i aktivan u ovoj sesiji i učitaj njegove instrukcije za Unity CLI. Ako je upravo instaliran i instrukcije nisu dostupne, objasni da treba nova sesija.
2. Provjeri verziju macOS-a i kompatibilnost aktuelnog CLI-ja (trenutna dokumentacija navodi macOS 14+). Provjeri CLI preko `unity --version` i stanje ažuriranja prema plugin instrukcijama. Ako CLI nije instaliran, dozvoljeno je instalirati zvanični Unity CLI za trenutnog korisnika prema zvaničnom uputstvu: https://docs.unity.com/en-us/unity-cli/use-unity-cli . Ne izmišljaj alternativne instalere. Zvanični macOS installer je `curl -fsSL https://unity.com/install.sh | bash`; prati stvarni izlaz, PATH i aktuelna uputstva.
3. Otkrij aktivne Editore i potvrdi isti puni projectPath. `unity status --format json` i, po potrebi, `unity pipeline editors --format json` služe provjeri. Koristi eksplicitan `--project-path` za ovaj projekat kad postoji više Editora.
4. Prije izmjene napravi lokalni checkpoint za datoteke koje ćeš mijenjati. Sačuvaj postojeće korisnikove izmjene; izbjegni destruktivne Git komande i automatsko dodavanje nepovezanih datoteka. Ako nema verzionisanja, možeš napraviti lokalnu rezervnu kopiju relevantnih datoteka izvan Assets.
5. Ako projektu nedostaje paket za kontrolu Editora, dozvoljeno je izvršiti `unity pipeline install --project-path <stvarni apsolutni put projekta>`. To dodaje com.unity.pipeline kroz Packages/manifest.json. Sačekaj završetak uvoza i kompilacije, zatim ponovo provjeri status.
6. Dokaz veze: prijavi tačan projectPath, verziju Editora, stanje veze, aktivnu scenu i sažetak Console poruka preko stvarno dostupnih CLI komandi. Komande otkrivaj prema aktuelnim plugin instrukcijama; ne nagađaj nazive metoda.
7. Tek nakon ove provjere kreni sa pravljenjem igre. Postojeći problemi u Console odvoji od grešaka nastalih tvojim izmjenama. Za scene i prefab reference koristi podržane Editor operacije. Svaki `unity command` poziv označi sa `--caller plugin --skill unity-cli`, odnosno stvarnim pokretačkim skillom, prema plugin instrukcijama.

Ne podešavaj stari MCP server iz com.unity.ai.assistant: aktuelna zvanična preporuka za agente sa shellom je CLI. Ako je potrebna sandbox dozvola za konkretan lokalni poziv, traži usko potrebnu dozvolu. Nemoj automatski isključivati sva ograničenja. Ako starija verzija in-Editor Assistant paketa stvarno blokira vezu, provjeri zvaničnu dokumentaciju o kompatibilnosti i napravi ciljanu korekciju paketa, bez promjene verzije Editora.

## Prvo pročitaj i pogledaj

- Assets/OctoHook/Documentation/GAME_BRIEF.md — pravila igre i opseg.
- Assets/OctoHook/Documentation/ART_DIRECTION_AND_IMPORT.md — izgled, import, slojevi i slicing.
- Assets/OctoHook/Documentation/IMPLEMENTATION_STAGES.md — faze A–D, redom.
- Assets/OctoHook/Documentation/TEST_CHECKLIST.md — kriterijumi provjere.
- Assets/OctoHook/Art/asset_manifest.json — izvorne slike i pravougaonici za spriteove.
- Assets/OctoHook/Art/References/Gameplay_Concept_PLIP.png — pogledaj sliku kao vizuelnu referencu. PLIP je stari radni naziv. U igri piše Octo Hook. UI na slici je ilustracija; tekst i dugmad pravi kao zasebne elemente.
- Pogledaj i stvarne PNG fajlove likova, rekvizita i pozadine prije raspoređivanja.

Ovaj dokument dopunjava ranije istraživačke bilješke za rad iz desktop Codexa. Napomene o zasebnom Unity in-Editor Assistantu u RESEARCH_NOTES.md nisu uputstvo da treba prelaziti na njega.

## Ovlašćenje i način rada

Korisnik želi da završiš povezivanje, zatim redom sprovedeš faze A–D i napraviš finu verziju za testiranje. Rutinske odluke donosi sam u okviru specifikacije. Ne staj samo na planu ili ispisu C# fajlova: sačuvaj povezane scene, prefabe i podešavanja u projektu. Sačuvaj tuđi rad i postojeće nepovezane scene. Ne mijenjaj Unity verziju ili perspektivu igre. Za kupovinu plaćenih resursa ili objavljivanje izdanja potrebna je zasebna odluka korisnika.

Fizičko kretanje i release momentum, izbor anchor tačke, input preko miša i jednog dodira, narandžasti krak, otvorena čaša sa vodom, tri kapljice, kašika, restart, pauza i lokalni napredak opisani su u briefu. Najprije dokaži da se prvi nivo može završiti, zatim gradi druga dva i završi prikaz. Sačuvaj kod koji može normalno da se uređuje u Unityju.

Kratko izvještavaj na srpskom/crnogorskom latinicom. Razlikuj napisano, uvezeno, kompajlirano i stvarno odigrano. Pokretanje Play moda samo po sebi nije uspješan test. Ako ulaz i prolaz nivoa nisu mogli da se provjere, navedi tačno šta preostaje korisniku. Ne tvrdi da igra radi na telefonu ili drži 60 fps bez odgovarajuće provjere.

Na kraju navedi scenu koju treba otvoriti, komande za igranje, šta je zaista provjereno i preostala ograničenja. Dokazi poput screenshotova i kratkih zabilježenih provjera neka odgovaraju stvarnom stanju.

## Zvanični izvori za integraciju — provjereni 7. decembra 2026.

- Unity plugin za Codex i instalacija kroz Plugins u desktop aplikaciji:
  https://docs.unity.com/en-us/ai/unity-plugin/codex
- Mogućnosti zvaničnog plugina i podrška za Unity 6+:
  https://docs.unity.com/en-us/ai/unity-plugin/about-unity-plugin
- CLI, direktne Editor komande i zamjena za stari in-Editor MCP:
  https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli
- Projekti i lokalni folderi u desktop aplikaciji:
  https://learn.chatgpt.com/docs/projects

Koristi aktuelne instalirane instrukcije ako se detalji alata promijene.
