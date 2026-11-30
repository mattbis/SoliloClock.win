# STATUS — SoliloClock

**Last updated:** 2026-11-30
**Stage:** M0, M1 and the original M2 plan are complete: seventeen locales (M2.1–M2.6), each with a UI catalog, 100 phrases and its own time grammar. **M2.7 worldwide expansion is complete: every language Windows itself can speak now ships. Wave 1 added Danish (`da-DK`), Swedish (`sv-SE`), Norwegian Bokmål (`nb-NO`) and Czech (`cs-CZ`); wave 2 added Turkish (`tr-TR`), Hungarian (`hu-HU`), Romanian (`ro-RO`), Croatian (`hr-HR`), Bulgarian (`bg-BG`), Slovak (`sk-SK`) and Finnish (`fi-FI`); waves 3–4 added Slovenian (`sl-SI`), Catalan (`ca-ES`), Hebrew (`he-IL`), Indonesian (`id-ID`), Malay (`ms-MY`), Thai (`th-TH`), Vietnamese (`vi-VN`) and Tamil (`ta-IN`) — 36 locales shipped, none of the Windows-voice languages left.** Twenty-six machine-drafted packs carry the draft marker, the tray menu and close-to-tray dialog mirror for right-to-left Arabic and Hebrew. **M3 is complete:** M3.1 (Settings dialog), M3.2 (quiet hours and opt-in break reminders) and M3.3 (category filters, rare-line pacing, chime, caption animation and the Ctrl+Alt+S hotkey). M4.1 adds an opt-in compressed single-file build for local testing. **M4.2 is complete:** seven voice-character presets with pitch and emphasis through escaped SSML (with a plain-text fallback), the delivery profile persisted, and the release shape chosen on measured evidence — a 1.9 MiB framework-dependent exe for installers, 66.6 MiB compressed self-contained as the portable opt-in. Only M5 packaging remains, plus optional polish (installer, refreshed screenshot, accessibility pass, ARM64 build).
**Name:** SoliloClock.

## Verification in this run

| Check | Result |
|---|---|
| `dotnet build SoliloClock.sln -c Release` | 0 warnings, 0 errors |
| `dotnet test test/SoliloClock.Tests/SoliloClock.Tests.csproj -c Release` | **796 passed**, 0 failed, 0 skipped |
| Voice-character presets | All seven presets have unique ids and resolvable catalog names, `Match` recognises every preset, and `SetVoiceCharacter` applies rate, volume, pitch and emphasis together while **Test voice** sends exactly those options. A manual value change becomes `custom`; matching the preset values again restores it |
| SSML builder | Catalog text containing `<break time="5s"/>`, `<`, `&`, quotes and apostrophes is fully escaped before wrapping; `+30%`/`-30%` pitch and strong/moderate emphasis are asserted, and a neutral delivery emits no prosody or emphasis at all |
| Release shapes and checksums (2026-11-30) | `tools/publish.ps1 -FrameworkDependent` produced **1.9 MiB** with a `.sha256` file, and `-Compress` produced **66.6 MiB** (69.9 MB) with its own checksum; both passed the 40 MiB and 90 MiB budgets and the script now fails when over |
| Compressed artifact after M4.2 | The 66.6 MiB exe started, its `SoliloClock` window was visible through Win32 enumeration, and its working set settled at ~257 MB; the voice-character groups were then checked in the real app |
| Voice-character UI | Invoking the title-bar **Settings** gear in the published exe opened the Settings window, whose UI Automation tree contained the localized *Voice character* heading and all seven preset radio buttons (*Normal*, *Brisk*, *Slow*, *Very slow*, *Glacial robot*, *Excited announcer*, *Sleepy*), alongside the existing joke, tone and break choices |
| Release executable startup | Process stayed alive through a 7-second smoke check; no leftover process |
| Catalog deployment | All 36 UI catalogs and all 36 phrase catalogs present in the build output (the seventeen original locales plus the nineteen M2.7 additions from `da-DK` to `ta-IN`) |
| Single-exe packaging (2026-11-30) | The published 156 MB exe was copied alone into an empty folder (no `Resources` beside it), launched, and its window read through UI Automation: brand, tooltips, interval heading, **Speak now**, theme name, **I'm feeling lucky**, opacity label, status and footer all showed translated text, not keys |
| Compressed single-file build (2026-11-30) | `tools/publish.ps1 -Compress` produced a 69,864,529-byte (66.6 MiB) exe from the same sources, down 55% from 156,539,926 bytes (149.3 MiB). Copied alone into an empty folder it started and its UI Automation tree showed real catalog text (`SOLILOCLOCK`, `Speak now`, `I'm feeling lucky`, status) instead of keys; no key-like strings were present |
| Settings entry point | The new title-bar gear appears in UI Automation as a `Settings` button; invoking it opened the real `Settings` window with localized text (24-hour clock, Joke rate, Tone, Family-friendly). The tray path still raises the same request through the same handler |
| Compressed build cost | Window appeared after 1.40–1.43 s (uncompressed 1.20–1.29 s in the same session), but the settled working set was 246–252 MB against 120–128 MB; the RAM cost is recorded rather than hidden |
| Embedded catalogs | `SoliloClock.Resources.Phrases.en-GB.json` and `SoliloClock.Resources.Localization.en-GB.json` are manifest resources in `SoliloClock.dll`; both loaders fall back to them only when the loose JSON is absent, so files beside the exe still override |
| Joke pacing | `AppSettings.DefaultJokePercent` is 10, the selector's history is 50 phrases, and a saved file without a `Version` migrates an untouched 25 to 10 once; `FeelingLucky_AddsAPhraseEvenWhenTheJokeRateIsZero` covers the on-demand path |
| M2.7 wave 1 | Danish, Swedish, Norwegian and Czech each ship a complete UI catalog, 100-phrase pack and grammar; phrasing cases, regional inheritance (`sv-FI`, `cs-SK`, `da`, `nb`) and all 1,440 minutes pass |
| M2.7 wave 2 | Turkish, Hungarian, Romanian, Croatian, Bulgarian, Slovak and Finnish each ship the same three-part pack; accusative/dative hours, *negyed tíz*, *fără douăzeci de minute*, *petnaest minuta do deset*, *bez petnaest deset*, *pol desiatej* and *puoli kymmenen* are asserted, as are all 1,440 minutes |
| M2.7 waves 3–4 | Slovenian, Catalan, Hebrew, Indonesian, Malay, Thai, Vietnamese and Tamil each ship the same three-part pack; *in petnajst*/*dvajset minut do deset*, *les deu menys quart*, *השעה עשר פחות רבע*, *setengah sepuluh*, *kurang suku*, *เก้าโมงครึ่ง*, *chín giờ rưỡi* and *பத்து மணிக்கு இருபது நிமிடம்* are asserted, as are all 1,440 minutes; Hebrew resolves right-to-left |
| UI string completeness | Reflected test requires every `LocalizationKeys` constant in every shipped catalog; all 36 catalogs now hold 114 keys, including the eight voice-character strings |
| Shipped-locale gate | `LocaleDefinition.IsShipped` now requires UI strings, time grammar **and** a phrase catalog; a test covers all three flags, so a locale cannot enter the picker half-finished |
| Voice menu grouping | `VoiceCatalog.Speaks` tests cover language matching and blank cultures; matching voices are grouped ahead of others and a pinned incompatible voice is labelled. The open menu itself was not clicked through |
| French phrasing | 18 natural 12-hour cases, 7 twenty-four-hour and 4 exact-reading cases assert the whole sentence |
| French catalogs | 100 phrases load with zero diagnostics, share the English ids, and keep the reviewed metadata |
| French typography | Every UI string and all 100 phrases are checked for a non-breaking space before `: ; ? !`, non-breaking spaces inside guillemets, balanced « » and typographic apostrophes |
| German phrasing | 24 natural 12-hour cases, 7 twenty-four-hour and 5 exact-reading cases assert whole sentences; every minute in three modes produces a German sentence |
| German grammar edge | "ein Uhr" but "halb eins"/"Viertel vor eins"; compounds use the linking "ein-" ("einundzwanzig") |
| German catalogs | 100 phrases load with zero diagnostics, share the English ids and keep the reviewed metadata; „…“ quotes, no straight apostrophes or double spaces |
| German selection | `de-DE` is shipped and not provisional; `de-AT` inherits the grammar and a German Windows resolves to `de-DE` automatically |
| Spanish/Italian phrasing | 18 Spanish and 18 Italian natural cases plus 24-hour and exact readings; every minute in three modes produces a sentence in each language |
| Dutch/Portuguese phrasing | 18 Dutch and 18 Portuguese natural cases plus 24-hour and exact readings; every minute in three modes produces a sentence in each language |
| M2.2 shared acceptance | All six non-English packs load 100 metadata-identical phrases, resolve their own formatter, and are chosen automatically for regional variants (`es-MX`, `it-CH`, `nl-BE`, `pt-BR`) |
| M2.3 shared acceptance | Polish, Russian and Greek each load a complete UI catalog, 100 metadata-identical phrases, resolve their own formatter and are chosen automatically for `pl`, `ru-BY` and `el-CY` |
| Polish phrasing | 14 natural cases (feminine hours, *wpół do* genitive, *za kwadrans*), 3 twenty-four-hour and 1 exact-reading case; Polish plural agreement for *minuta*, *dwie minuty*, *pięć minut* and 21 |
| Russian phrasing | 12 natural cases (genitive hours, *четверть*/*половина*/*без четверти*), 2 twenty-four-hour cases, *час/часа/часов* and *минута/минуты/минут* agreement including 21 and 22 |
| Greek phrasing | 11 natural cases (*και τέταρτο*, *και μισή*, *παρά τέταρτο*, *παρά είκοσι*), named midnight/noon and 2 twenty-four-hour cases |
| M2.3 minute coverage | All 1,440 clock minutes in three modes produce a digit-free sentence in Polish, Russian and Greek |
| M2.4–M2.6 shared acceptance | Arabic, both Chinese scripts and Japanese each load a complete UI catalog, 100 metadata-identical phrases, resolve their own formatter and are registered as provisional |
| Arabic phrasing | 10 natural cases (feminine hours, *والربع*, *والنصف*, *إلا ربعًا*, dual *دقيقتين*, plural *خمس دقائق*, genitive *عشرين* after *إلا*) and a 24-hour case |
| Chinese phrasing | 8 Simplified natural cases (*一刻*/*半*/*差一刻*), a Traditional script check and 24-hour/exact readings; `zh-CN` and `zh-TW` pick independent catalogs |
| Japanese phrasing | 6 natural cases (*半*, *正午*, *零時*), 24-hour and exact readings |
| M2.4–M2.6 minute coverage | All 1,440 clock minutes in three modes produce a digit-free sentence in Arabic, both Chinese scripts and Japanese |
| Automatic language | 13 resolver cases: shipped match, `fr-CA`→`fr-FR`, unsupported→English, unknown tag, explicit override |
| Automatic voice | 8 catalog cases: language match, region preference, alphabetical tie-break, no matching voice, blank cultures, empty voice list, unset locale |
| Welsh phrasing | 19 natural 12-hour cases, 6 twenty-four-hour and 3 exact-reading cases assert whole sentences; all 1,440 clock minutes produce a Welsh sentence |
| Welsh catalogs | 100 phrases load with zero diagnostics, share the English ids and keep the reviewed metadata |
| Hindi phrasing | 9 natural cases (*सवा*, *साढ़े*, *पौने*, *बजकर … मिनट*, *बजने में*), 24-hour and exact readings; all 1,440 clock minutes produce a digit-free sentence |
| Korean phrasing | 8 natural cases (native hours 한/두/세, *반*, Sino minutes), 24-hour and exact readings; all 1,440 clock minutes produce a digit-free sentence |
| RTL handling | Arabic mirrors the WPF window, the WinForms tray menu and the close-to-tray message box; the clock face is pinned to Western digits, asserted for `ar-SA` |
| Provisional flag | The only provisional locales are `cy-GB`, `da-DK`, `sv-SE`, `nb-NO`, `cs-CZ`, `tr-TR`, `hu-HU`, `ro-RO`, `hr-HR`, `bg-BG`, `sk-SK`, `fi-FI`, `sl-SI`, `ca-ES`, `he-IL`, `id-ID`, `ms-MY`, `th-TH`, `vi-VN`, `ta-IN`, `ar`, `hi`, `zh-Hans`, `zh-Hant`, `ja-JP` and `ko-KR`, all shipped with complete packs; a Welsh Windows still resolves to `cy-GB` automatically |
| Live language switching | 4 view-model cases drive the real `MainViewModel` through UI and announcement language changes and assert chrome, caption, status, culture, grammar and voice follow at once |

**Not verified:** audible speech in any language other than English (including Test voice,
the nine non-English announcement languages, and whether the automatic voice choice sounds
right), any voice-character preset or SSML delivery by ear, the tray **Options → Voice
character** submenu (the dialog was checked instead), visual inspection of the window or tray
menu, actual tray-menu clicks, RTL/CJK rendering, screen-reader output, and a real timed
announcement. No profiler measurement was taken.

## Completed — M0 skeleton and M1 minimum lovable product

- [x] WPF tray app, single instance, close-to-tray, Show/Hide/Exit, atomic settings.
- [x] Animated vector analog clock, digital readout, four interval buttons (15/30/45/60).
- [x] Windows SAPI speech, Speak Now, mute, wall-clock scheduling, missed-announcement skip.
- [x] Five themes including a functional Transparent theme.
- [x] 100 English phrases, weighted selection, no repeat in last 20. (Joke pacing was
      later lowered to 10% with a 50-phrase no-repeat window; see the 2026-11-30 section.)
- [x] xUnit coverage for scheduling, DST, settings, catalogs, selection and formatting.

## Completed — M2.1 localization foundation

- [x] **Language is automatic by default.** `UiLanguage` is null (or `auto`/`system`/
      blank) and the Windows display language selects the best shipped catalog:
      exact tag, else a shipped locale speaking the same language (`fr-CA` → `fr-FR`),
      else English with a status-line note. No first-run setup.
- [x] **Explicit override, applied live.** Tray **Options → Language** offers
      *Automatic (Windows language)* plus each shipped language; **Options → Announce in**
      sets the speech language independently. No restart, no settings editing.
- [x] UI language, speech language and voice stay independent; unknown tags repair to
      automatic rather than pinning English.
- [x] Per-locale JSON catalogs layered over the English base, so a partial translation
      keeps reviewed English wording.
- [x] `TimeFormatterFactory` selects grammar by locale, exact tag first then language.
- [x] Installed voices listed with the culture they speak, **Test voice**, and an
      explicit "no installed voice speaks <language>" state.
- [x] With no voice pinned, announcements use an installed voice that speaks the
      announcement language (exact region, else any voice of that language, else the
      Windows default), re-resolved on each announcement so newly installed voices are
      picked up. Passing the resolved name explicitly also fixes *Automatic* previously
      keeping whichever voice SAPI had last selected.
- [x] Window `FlowDirection`/`Language`, clock numerals and thread culture follow the
      locale; Gregorian wall time and Western digits are forced.
- [x] Grapheme-safe tray truncation; NotifyIcon text capped at its real 63 characters.
- [x] Product naming is SoliloClock everywhere.
- [x] Settings-recovery wording moved from the loader into the view model.

## Completed — M2.2 French

- [x] `Resources/Localization/fr-FR.json`: human-authored catalog covering every key
      (a reflected test asserts completeness), with non-breaking spaces before
      `: ; ? !`, spaced guillemets and typographic apostrophes. A test enforces
      those conventions.
- [x] `FrenchTimeFormatter`: "il est neuf heures et quart", "dix heures moins le quart",
      "midi et demi", "minuit", feminine agreement, day-part suffixes only when the
      12-hour reading is ambiguous, exact 24-hour reading, exact non-natural reading.
- [x] `Resources/Phrases/fr-FR.json`: 100 human-written French lines with the same
      stable ids, categories, tones, weights, windows and active-minute gates as
      `en-GB`; a test fails if a line is still the English text.
- [x] `fr-FR` marked shipped; `fr-CA`/`fr-BE` inherit French grammar by language match.

## Completed — Welsh (`cy-GB`), provisional

- [x] `Resources/Localization/cy-GB.json` covers every key; `Resources/Phrases/cy-GB.json`
      holds 100 lines with the same ids, categories, tones, weights, windows and
      active-minute gates as `en-GB` (asserted by test).
- [x] `WelshTimeFormatter`: *o'r gloch*, *chwarter wedi*, *hanner awr wedi*,
      *chwarter i*, soft mutation after *yn* and *i* ("dri o'r gloch", "bum munud",
      "ddeng munud i ddeg"), aspirate mutation after *a*, and named *hanner dydd* /
      *hanner nos*.
- [x] `cy-GB` ships with `LocaleDefinition.IsProvisional`, so both language menus
      show *Cymraeg (drafft — aros adolygiad brodorol)*; automatic resolution selects
      it on a Welsh Windows without any setup.
- [ ] **Outstanding:** every string, phrase and the time grammar is machine-drafted
      and needs a Welsh speaker's review before the flag is cleared.

## Completed — M2.2 German (`de-DE`)

- [x] `Resources/Localization/de-DE.json` covers every key in the formal *Sie* form,
      with German ß and „…“ quotation marks (asserted by test).
- [x] `GermanTimeFormatter`: *Es ist neun Uhr*, *Viertel nach neun*, *halb zehn*
      (halfway to ten), *Viertel vor zehn*, *ein Uhr* but *halb eins*,
      *Mittag*/*Mitternacht*, and a literal 24-hour reading
      (*neunzehn Uhr fünfundvierzig*). Minutes between the quarters are read as clock
      time (*neun Uhr zwanzig*), avoiding the regionally split *zwanzig nach neun*.
- [x] `Resources/Phrases/de-DE.json`: 100 translations under the same ids, categories,
      tones, weights, windows and active-minute gates as `en-GB`.
- [x] `de-DE` promoted in `LocaleRegistry`; `de-AT` and other German locales inherit the
      grammar through the language match.
- [ ] **Outstanding:** voice check on a machine with an installed German voice — the
      German text path is unit-tested only in this environment.

## Completed — M2.2 Spanish, Italian, Dutch and Portuguese

- [x] `Resources/Localization/{es-ES,it-IT,nl-NL,pt-PT}.json` cover every key, with Spanish
      inverted punctuation and European Portuguese spelling.
- [x] `SpanishTimeFormatter` (*son las nueve y cuarto*, *diez menos cuarto*, *es la una*,
      *mediodía*/*medianoche*, feminine *veintiuna*), `ItalianTimeFormatter` (*e un quarto*,
      *e mezza*, *meno un quarto*, *è l'una*, *ventuno*/*ventotto*/*ventitré*),
      `DutchTimeFormatter` (*kwart over*, *half tien*, *kwart voor*, *één uur*,
      *tweeëntwintig*) and `PortugueseTimeFormatter` (*e um quarto*, *e meia*,
      *menos um quarto*, *é uma hora*, *vinte e uma horas*, *meio-dia*/*meia-noite*).
- [x] 100 phrases per language under the English ids, categories, tones, weights, windows
      and active-minute gates; `WesternEuropeCatalogTests` asserts the parity and that each
      pack has its own formatter and is chosen for regional variants.
- [x] `es-MX`, `it-CH`, `nl-BE` and `pt-BR` inherit the grammar through the language match.
- [ ] **Outstanding:** native-speaker review of every string and phrase, and a voice check
      per language — none of these languages was audible in this environment.

## Completed — M2.3 Polish, Russian and Greek

- [x] `Resources/Localization/{pl-PL,ru-RU,el-GR}.json` cover every key and
      `Resources/Phrases/*.json` hold 100 phrases each under the English ids,
      categories, tones, weights, windows and active-minute gates.
- [x] `PolishTimeFormatter`: *Jest dziewiąta*, *kwadrans po dziewiątej*, *wpół do
      dziesiątej* (genitive after *do*), *za kwadrans dziesiąta*, feminine hour
      ordinals and Polish plural agreement (*minuta*, *dwie minuty*, *pięć minut*,
      *dwadzieścia jeden minut*).
- [x] `RussianTimeFormatter`: *Сейчас девять часов*, *четверть десятого*,
      *половина десятого*, *без четверти десять*, genitive hours after the half and
      *час/часа/часов*, *минута/минуты/минут* agreement including 21 and 22.
- [x] `GreekTimeFormatter`: *Είναι εννέα η ώρα*, *εννέα και τέταρτο*, *εννέα και
      μισή*, *δέκα παρά τέταρτο*, named *μεσάνυχτα*/*μεσημέρι* and a 24-hour reading
      (*δεκαεννέα και σαράντα πέντε*).
- [x] `CentralEasternEuropeTests` asserts the shared pack acceptance, automatic
      resolution (`pl`→`pl-PL`, `ru-BY`→`ru-RU`, `el-CY`→`el-GR`) and that every
      minute of the day produces a digit-free sentence in all three modes.
- [x] `local/install-all-packs.ps1` now reports and installs voices for `pl-PL`,
      `ru-RU` and `el-GR`; the test project copies phrase catalogs by wildcard so a
      new pack needs no csproj edit.
- [ ] Native-speaker review of the three packs, and a voice check per language.

## Completed — M2.4–M2.6 Arabic, Hindi, Chinese, Japanese and Korean (provisional)

- [x] `Resources/Localization/{ar,zh-Hans,zh-Hant,ja-JP}.json` cover every key and
      `Resources/Phrases/*.json` hold 100 phrases each under the English ids,
      categories, tones, weights, windows and active-minute gates.
- [x] `ArabicTimeFormatter`: *الساعة التاسعة*, *والربع*, *والنصف*, *إلا ربعًا*,
      *دقيقة واحدة*, dual *دقيقتين*, plural *خمس دقائق*, and genitive tens after
      *إلا* (*إلا عشرين دقيقة*).
- [x] `ChineseTimeFormatter` serves both scripts: *现在是九点*, *九点一刻*, *九点半*,
      *差一刻十点*, *九点零五分*; Traditional swaps the characters only, and each
      locale keeps its own catalog instead of converting.
- [x] `JapaneseTimeFormatter`: *今は九時です*, *九時半*, *九時十五分*, *九點*/**零時**,
      *正午*, plus 24-hour and exact readings (*今は九時零五分です*).
- [x] Chinese regions pick their script automatically: `zh-CN`/`zh-SG` → `zh-Hans`,
      `zh-TW`/`zh-HK`/`zh-MO` → `zh-Hant`, in both the resolver and the grammar factory.
- [x] All four locales are `IsProvisional`, so both language menus append the draft
      marker, and `MiddleEastAndEastAsiaTests` asserts the flag, pack parity, phrasing
      and per-minute coverage.
- [x] `HindiTimeFormatter`: *अभी नौ बजे हैं*, *सवा नौ*, *साढ़े नौ*, *पौने दस*,
      *नौ बजकर पाँच मिनट* and *दस बजने में दस मिनट*, with Hindi numerals spoken in words.
- [x] `KoreanTimeFormatter`: native hours (*한 시*, *두 시*, *아홉 시*), Sino-Korean
      minutes (*십오 분*, *사십오 분*), *반* for the half hour, *정오* and *자정*.
- [x] `SouthAsiaAndKoreaTests` asserts pack parity, phrasing, resolution (`hi-IN` →
      `hi`, `ko-KR` → `ko-KR`) and digit-free output for every minute of the day.
- [x] **Arabic RTL fixed where it was actually missing:** the WinForms tray menu now
      sets `RightToLeft`, the close-to-tray message box passes `RtlReading`/
      `RightAlign`, and the analog clock numerals use `LocalizationCulture` so the dial
      keeps Western digits instead of switching to ١٢٣.
- [x] **M2.7 wave 1:** `DanishTimeFormatter` (*kvart over ni*, *halv ti*, *kvart i
      ti*), `SwedishTimeFormatter` (*kvart över*, *halv tio*, *kvart i*),
      `NorwegianTimeFormatter` (*kvart over*, *halv*, *kvart på*) and
      `CzechTimeFormatter` (*čtvrt na deset*, *půl desáté*, *tři čtvrtě na deset*,
      *za pět minut deset*) with the hodina/hodiny/hodin agreement.
- [x] `WorldwideExpansionTests` covers pack parity, provisional flags, phrasing,
      regional inheritance and digit-free output for every minute of the day.
- [x] **M2.7 wave 2:** `TurkishTimeFormatter` (*dokuzu beş geçiyor*, *ona çeyrek var*),
      `HungarianTimeFormatter` (*negyed tíz*, *fél tíz*, *háromnegyed tíz*),
      `RomanianTimeFormatter` (*și un sfert*, *zece fără douăzeci de minute*),
      `CroatianTimeFormatter` (*devet sati i petnaest minuta*, *do deset*),
      `BulgarianTimeFormatter` (*и половина*, *без петнадесет десет*),
      `SlovakTimeFormatter` (*štvrť na desať*, *pol desiatej*, *za päť minút desať*)
      and `FinnishTimeFormatter` (*puoli kymmenen*, *varttia vaille*).
- [x] `WorldwideWaveTwoTests` covers pack parity, provisional flags, phrasing,
      regional inheritance and digit-free output for every minute of the day.
- [x] **M2.7 wave 3:** `SlovenianTimeFormatter` (*devet in pol*, *petnajst do
      deset*), `CatalanTimeFormatter` (*les nou i quart*, *les deu menys quart*,
      singular *És la una*), `HebrewTimeFormatter` (*רבע*, *חצי*, *פחות*; feminine
      hours, right-to-left), `IndonesianTimeFormatter` (*lebih*, *kurang*,
      *setengah sepuluh*) and `MalayTimeFormatter` (*suku*, *setengah*, *kurang suku*).
- [x] **M2.7 wave 4:** `ThaiTimeFormatter` (*เก้าโมงครึ่ง*, 24-hour *นาฬิกา*),
      `VietnameseTimeFormatter` (*giờ rưỡi*, *kém mười lăm phút*) and
      `TamilTimeFormatter` (*மணி … நிமிடம்*, *மணிக்கு* for the coming hour, fused
      tens such as *நாற்பத்தைந்து*).
- [x] `WorldwideWavesThreeAndFourTests` covers pack parity, provisional flags,
      phrasing, regional inheritance, right-to-left Hebrew and digit-free output for
      every minute of the day.
- [ ] Native-speaker review of every string, phrase and grammar, and a voice check per
      language.
- [ ] RTL and CJK window/tray layout remains visually unverified (no screenshot pass).

## Completed — single-exe catalogs and phrase pacing (2026-11-30)

- [x] **The published single exe no longer loses its text.** UI strings and phrase
      catalogs are embedded resources in `SoliloClock.dll`; the loaders prefer loose
      JSON beside the exe when present and otherwise read the embedded copy. A copied
      exe with no `Resources` folder now shows real English UI text and hears phrases
      instead of displaying raw keys such as `action.speakNow` or the tooltip keys.
- [x] The same fix covers the tray menu, which reads the same `UiText` catalog.
- [x] **Voice menu is honest at a glance:** voices that speak the announcement
      language are grouped under *Speaks <language>* ahead of *Other installed
      voices*, and a pinned voice that cannot speak it gets a *Cannot speak <language>*
      label. Three `tray.voice*` keys were added to all 36 catalogs.
- [x] **I'm feeling lucky** button under the Speak now row: speaks the time and always
      adds a phrase, regardless of the scheduled joke rate; **Speak now** was changed to
      speak only the time. Added as `action.feelingLucky` to all 36 UI catalogs
      (`LocalizationKeys` completeness test still passes).
- [x] **Jokes are paced, not removed.** Default rate lowered from 25% to 10% so the
      100-line catalog lasts much longer, the no-repeat window widened from 20 to 50,
      and saved settings that still hold the old 25% default migrate once (an
      explicitly chosen rate is kept).
- [x] `local/copy-exe-to-bin.ps1` copies the published exe to `C:\usr\bin` for local
      testing, stopping a running test instance first because Windows locks it.

## Completed — M3.1 Settings surface (2026-11-30)

- [x] **Tray `Options → Settings…` opens a localized settings dialog** for the values
      that previously existed only in `settings.json`: 24-hour clock, natural vs exact
      time, joke rate (0/10/25/50/100), tone (polite/cheeky/unhinged), family-friendly
      mode, and speech rate (−10…10) and volume (0…100). The main window stays free of
      a settings panel.
- [x] Changes apply immediately and persist through the existing debounced writer;
      unsupported joke rates fall back to the 10% default and rate/volume are clamped.
      A **Test voice** button uses the current speech settings.
- [x] Thirteen new keys — `tray.settings` plus twelve `settings.*` — were translated
      into all 36 catalogs, and the dialog mirrors for right-to-left Arabic and Hebrew.
      `SettingsProperties_ApplyLiveAndClampToSupportedValues` covers the live updates.

## Completed — M3.2 quiet hours and break reminders (2026-11-30)

- [x] **Quiet hours** with a half-hour start/end window (22:00–07:00 by default)
      that may cross midnight. Scheduled announcements and break reminders are
      skipped inside the window; explicit **Speak now** and **I'm feeling lucky**
      still work. Window logic lives in `QuietHours` and is unit-tested around both
      midnight boundaries.
- [x] **Opt-in break reminders**: while enabled, the clock speaks the time plus a
      break-category phrase every 30/60/90/120 minutes of a continuous session. Mute
      and quiet hours silence them. Intervals are validated, timer re-checks at least
      hourly like the announcement timer, and reminders restart cleanly when the
      setting changes.
- [x] Both are editable in the Settings dialog, and all 36 catalogs gained eight
      keys (`settings.quiet*`, `settings.break*`, `status.quietHours`) — 96 keys each.

## Completed — M3.3 content controls and finishing touches (2026-11-30)

- [x] **Six phrase-category switches** (computer/work, time of day, break, fortunes,
      rare/seasonal, own lines) are persisted as a small disabled-group list and
      excluded from scheduled joke selection. Rare/seasonal lines are offered on 5%
      of eligible announcements so they stay occasional.
- [x] **Optional chime** before speech via the Windows asterisk sound.
- [x] **Caption bubble pop**: opacity, 96%-scale and 6 px slide animation, skipped
      entirely when reduced motion is on.
- [x] **Optional global Ctrl+Alt+S** Speak-now hotkey. Registration failure (another
      app owns it) is reported in the status line; disabling unregisters it.
- [x] Ten new catalog keys bring every catalog to 106. Group mapping, rare pacing,
      normalization and view-model toggles are unit-tested.

## Completed — M4.1 compressed personal build (2026-11-30)

- [x] **`tools/publish.ps1 -Compress`** passes `EnableCompressionInSingleFile=true`
      only when explicitly requested, so every other publish and any later release
      packaging stays uncompressed. The same sources shrink from 149.3 MiB to
      66.6 MiB (156,539,926 → 69,864,529 bytes) for daily local use.
- [x] The compressed exe was copied alone into an empty folder and started in
      ~1.4 s (uncompressed ~1.2 s); embedded UI and phrase catalogs still loaded
      and rendered real text. Working set settled at ~250 MB against ~125 MB, so
      compression is a testing/portable convenience, not yet the release default.
- [x] The settings dialog gained a title-bar gear, because the only entry point
      was the tray's **Options → Settings…** submenu. It raises the same request the
      tray uses, so both paths open one dialog with one behaviour.

## Completed — M4.2 release shape and voice character (2026-11-30)

- [x] **Voice character presets:** Normal, Brisk, Slow, Very slow, Glacial robot,
      Excited announcer and Sleepy. Tray **Options → Voice character** lists them with
      checkmarks plus **Test voice**; the Settings dialog shows the same seven choices.
      Each preset sets speech rate, volume, pitch and emphasis together; a manual slider
      change marks the delivery `custom` rather than leaving a stale check.
- [x] **Escaped SSML:** pitch and emphasis are applied as `<prosody>` and `<emphasis>`,
      but the utterance is XML-escaped first, so catalog lines and localized time text
      are data and cannot inject markup. A voice that rejects SSML falls back to plain
      `SpeakAsync` and reports the rejection in the status line instead of going silent.
- [x] **Persisted delivery profile:** `SpeechPitch`, `SpeechEmphasis`, `VoiceCharacter`
      and the opt-in `SpeechVariation` join rate and volume in `settings.json`, clamped
      and repaired on load, and independent of UI language, announcement language and
      pinned voice. Variation jitters rate and pitch by at most one step per utterance.
- [x] **Release shape chosen from measurements:** framework-dependent single file
      **1.9 MiB**, self-contained compressed **66.6 MiB**, uncompressed **149.3 MiB**.
      The framework-dependent build is the installer shape; self-contained compressed
      remains the portable opt-in because of its ~250 MB working set. `PublishReadyToRun`
      is explicitly off, trimming stays off, and every publish writes a SHA-256 checksum
      and enforces a size budget (175/90/40 MiB, `-SizeBudgetMb` overrides).
- [x] Eight new UI strings (the menu heading and seven preset names) were added to all
      36 catalogs, bringing each to 114 keys; the localization completeness test covers
      them automatically.

## Language behaviour

| Setting | `null` / `auto` | explicit tag |
|---|---|---|
| `UiLanguage` | Windows display language, mapped to the best shipped catalog | that catalog; a missing one falls back to English and is reported |
| `SpeechLanguage` | the interface language | that language's grammar; missing grammar is announced in English and reported |

Switching either one re-localizes immediately as far as the catalogs allow: window
chrome, tooltips, tray menu, caption, status, next-announcement text, theme name,
culture/flow direction, phrase catalog and formatter. A voice that cannot speak the
new language is called out in the status line and in the Voice menu. This path is
covered by `LiveLanguageSwitchingTests`, which switches the real view model and asserts
what the user then sees and hears.

## Defaults and deviations chosen

- **TFM:** `net10.0-windows`, built with the .NET 10.0.404 SDK.
- **Speech:** `System.Speech` 9.0 SAPI adapter; announcements cancel stale speech first.
- **45 minutes:** elapsed cadence anchored to selection, persisted as `Anchor45`.
- **Tolerance:** a boundary may fire up to 90 seconds late; older boundaries are skipped.
- **Localization storage:** UTF-8 JSON catalogs rather than `.resx` satellite assemblies.
- **Clock calendar:** cultures are cloned to Gregorian plus Western digits when needed.
- **Settings recovery is reported in English in practice,** because an unreadable
  settings file also takes its `UiLanguage` with it; recovered defaults select automatic,
  which is English on an English system. The wording lives in the catalog so it localizes
  as soon as a recoverable case keeps the language.
- **Speech language resets when the interface changes** only if it was following the
  interface; an explicit speech choice survives a UI language change.

## Known limitations

- 36 locales ship: the original seventeen-locale plan plus every Windows-voice
  language in Microsoft's list, with Welsh covered through its vendor voice. No
  language from that list is still missing.
- Every non-English pack is a project draft: all 35 still need a native speaker's
  review, and the 26 machine-drafted ones (Welsh, the nineteen M2.7 additions, Arabic,
  Hindi, both Chinese packs, Japanese and Korean) carry the visible draft marker in the
  UI.
- Welsh content is a draft, not a translation anyone has checked: it is marked in both
  language menus and must be replaced after native review. Its time grammar is only as
  good as the draft wording, particularly mutations and the 24-hour reading.
- Only English speech was audible in this environment; French, German, Spanish, Italian,
  Dutch, Portuguese and Welsh announcements, and their "no installed voice speaks …"
  paths, are unit-tested only. German (Microsoft Hedda) and Spanish voices ship with some
  Windows installs, but none is installed here. `local/install-all-packs.ps1` exists to
  install and expose them (`-Install`, `-Bridge`, `-Remove`); its report path runs here,
  but the elevated install and bridge paths could not be exercised in this environment.
- The tray language/voice menus are rebuilt from view-model state but were not clicked
  through; the picker's behaviour is covered by resolver, settings and catalog tests,
  not by UI automation.
- `PhraseCatalog`/`LocalizationCatalog` diagnostics and Windows/SAPI `ex.Message` text
  remain English/OS-language by design.
- The Voice menu groups voices by the announcement language and labels an
  incompatible pinned voice, but the opened menu itself was not clicked through; the
  matching logic is unit-tested, the rendering is not.
- The Settings dialog was rendered and visually inspected via `PrintWindow` at the
  M3.1, M3.2 and final M3.3 sizes, including its scrollbar and pinned Close button;
  the tray entry itself cannot be clicked from this environment, so the entry point is
  wired but unclicked. Bindings, live updates, clamps and toggle state are covered by
  view-model tests.
- The chime was not listened to, and the global hotkey was not pressed or
  conflict-tested at runtime; only registration/unregistration code paths compile and
  the failure message is wired. The caption pop is a rendered animation and was not
  observed in motion (stills only).
- Quiet-hours suppression is tested through `QuietHours` and the view-model state, but
  the scheduled announcement timer was not driven end to end; break-reminder timing
  likewise has no dispatcher-driven test. Neither new control was clicked through in
  the rendered dialog.
- RTL, CJK, Devanagari shaping, high-contrast, screen-reader output and multi-monitor
  behavior remain visually unverified.
- Release shape is chosen but not yet wrapped in an installer: framework-dependent
  is 1.9 MiB (needs the .NET 10 Desktop Runtime), self-contained compressed is 66.6 MiB
  with a ~250 MB working set, uncompressed is 149.3 MiB. Trimming stays off because WPF
  and reflection-based `System.Speech` are unsafe to trim, and `InvariantGlobalization`
  would break the 36 cultures. ARM64 was not built or run.
- No installed voice here rejected SSML, so the plain-text fallback path is coded and
  reported but was never exercised audibly; the character presets were also not heard.
  The tray **Options → Voice character** submenu could not be clicked in this environment;
  its labels and checkmarks are shared with the verified Settings dialog and the view
  model, but the open tray menu itself was not observed.
- No diagnostics page or rotating log file yet.

## Next actionable steps

1. **Native review of Welsh:** replace the draft UI strings, 100 phrases and time
   grammar, then clear `IsProvisional` for `cy-GB`.
2. **Native review of the sixteen drafted packs:** correct wording and grammar, then
   clear `IsProvisional` and decide which packs should keep the marker.
3. **Visual verification** of the Arabic and Hebrew RTL window/tray, CJK, Thai,
   Devanagari and Tamil line breaking and font fallback, plus one audible announcement
   per language on a machine with the voice.
4. M5: package the app as MSIX and add Microsoft Store publishing scripts (next).
5. Optional M4.2 polish: an installer, a refreshed README screenshot, an accessibility
   pass, an ARM64 build and the manual audible check of SSML and very-slow delivery.
