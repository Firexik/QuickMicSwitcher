# Architektonická pravidla QuickMicSwitcher

## Produkt a struktura

- Zachovej QuickMicSwitcher jako lehkou desktopovou aplikaci pro Windows bez služby na pozadí a bez požadavku na zvýšená oprávnění za běhu.
- Upřednostni modulární monolit, dokud některá hranice nepotřebuje nezávislé nasazení nebo opakované využití.
- Zachovej WPF jako kompoziční a prezentační vrstvu namísto vlastníka aplikačního chování.
- Přesouvej nové chování pro přepínání, nastavení, klávesové zkratky, aktualizace a životní cyklus z `MainWindow` do úzce zaměřených služeb.
- Udržuj doménové datové typy a rozhodovací logiku nezávislé na WPF, Windows Forms, NAudio, COM, registru, souborech a HTTP.
- Umísti každý vedlejší efekt specifický pro Windows za úzký adaptér, pokud volající chování potřebuje izolované testy.
- Směřuj závislosti z UI a platformních adaptérů k aplikačnímu chování a jednoduchým datovým typům.
- Pro nahraditelné závislosti používej předávání přes konstruktory namísto service locatorů nebo měnitelného globálního stavu.
- Přidej abstrakci pouze tehdy, když izoluje externí hranici nebo odstraňuje prokázanou duplicitu.
- Ponech každé třídě odpovědnost za jednu soudržnou schopnost.

## Stav a konfigurace

- Považuj datový model uloženého nastavení za verzovaný kontrakt zpětné kompatibility.
- Zachovej platná nastavení ze starších verzí pomocí explicitních výchozích hodnot nebo migrací.
- Validuj a normalizuj nastavení na jediné hranici před jeho předáním aplikačnímu chování.
- Odmítni shodné vstupní a výstupní klávesové zkratky před změnou aktivních registrací.
- Aplikuj související nastavení jako jeden konzistentní celek namísto postupně měněných položek.
- Ukládej nastavení atomicky přes dočasný soubor a nahrazení, aby přerušení nepoškodilo poslední platnou konfiguraci.
- Zachovej poslední platnou konfiguraci, pokud načtení nebo import chybných dat selže.
- Považuj importovanou konfiguraci za nedůvěryhodný vstup s omezenou velikostí a přísnou validací hodnot.
- Ukládej měnitelná uživatelská data pouze do adresáře aplikačních dat.
- Neukládej přihlašovací údaje, tokeny ani jiná tajemství do nastavení, logů, zdrojového kódu nebo vlastností instalátoru.
- Považuj stav potvrzený systémem Windows za autoritativní vůči hodnotám v mezipaměti, nastavení nebo UI.
- Prováděj změny klávesových zkratek a automatického spuštění transakčně s obnovením posledního funkčního stavu při selhání aktivace.

## Integrace s Windows a životní cyklus

- Zachovej jedinou instanci aplikace před vytvořením oken, zástupců, klávesových zkratek nebo ikony v oznamovací oblasti.
- Předej opakované spuštění existující instanci bez vytvoření druhého vlastníka globálních prostředků.
- Vytvoř a ověř handle okna před registrací hooků nebo globálních klávesových zkratek.
- Zajisti deterministické uvolnění každé nativní registrace, odběru událostí, COM objektu, ikony a prostředku implementujícího `IDisposable`.
- Izoluj P/Invoke a nedokumentovanou konfiguraci zásad COM od kódu UI.
- Kontroluj selhání Win32, HRESULT, registru a COM na hranici adaptéru a převáděj je na použitelné aplikační chyby.
- Považuj identifikátory zvukových zařízení za neprůhledné hodnoty, které mohou mezi načtením a přepnutím zmizet.
- Zachovej záměrnou změnu zvukového zařízení pro všechny role, dokud se explicitně nezmění produktový požadavek.
- Zachovej registraci automatického spuštění pro aktuálního uživatele a bezpečně uvozuj cesty ke spustitelným souborům.
- Spouštěj aplikaci po instalaci bez administrátorských oprávnění.
- Považuj zavření do oznamovací oblasti, explicitní ukončení, tiché spuštění a přenesení do popředí za odlišné akce životního cyklu.

## Spolehlivost a uživatelské prostředí

- Prováděj potenciálně pomalou nebo časově neohraničenou práci se soubory, sítí a zařízeními mimo UI vlákno.
- Zajisti pro síťové operace možnost zrušení, konečný timeout a omezenou velikost odpovědi.
- Přenášej změny stavu UI zpět na WPF dispatcher.
- Zabraň souběžnému provedení stejného přepnutí, uložení nebo kontroly aktualizací, pokud by překryv mohl poškodit stav.
- Zobrazuj obnovitelné chyby v UI a současně zapisuj diagnostický kontext do logu.
- Nepotlačuj výjimky mimo hranice best-effort logování nebo úklidu prostředků.
- Udržuj omezenou velikost logů a nezapisuj celé konfigurace ani nepotřebné identifikátory zařízení.
- Ponech XAML odpovědnost za rozložení, styly, bindingy a metadata přístupnosti.
- Zachovej v každé změně UI ovládání klávesnicí, viditelný focus, vysoký kontrast, škálování DPI a popisky pro čtečky obrazovky.
- Používej jednotnou uživatelskou terminologii v hlavním okně, oznamovací oblasti, notifikacích, automatickém spuštění a instalátoru.
- Umožni selhání volitelných funkcí jako notifikace nebo kontrola aktualizací bez narušení přepínání zařízení.
- Vyžaduj ověření podpisu nebo hashe před spuštěním artefaktu staženého budoucím mechanismem aktualizací.

## Ověřování a distribuce

- Přidej jednotkové testy pro novou rozhodovací logiku jejím oddělením od kódu závislého na platformě.
- Pokryj deterministickými testy výchozí nastavení, normalizaci, migrace, validaci importu, konflikty klávesových zkratek a parsování verzí.
- Ověř změny zvuku, klávesových zkratek, oznamovací oblasti, automatického spuštění, zástupců, COM nebo jediné instance na podporovaných verzích Windows.
- Zachovej explicitní minimální podporovanou verzi Windows a kontrakt `net10.0-windows10.0.17763.0` při použití nových API.
- Připínej produkční závislosti a při aktualizaci posuď dopad na běh, licence, trimming a kompatibilitu s Windows.
- Použij nejmenší opodstatněné zvýšení sémantické verze pro implementaci každého issue nebo pull requestu.
- Udržuj shodnou verzi aplikace, release tagu, publikovaných artefaktů a MSI.
- Zachovej MSI `UpgradeCode` a chování major upgrade mezi verzemi.
- Po každé změně kódu sestav aplikaci v konfiguraci `Release`.
- Sestav MSI pomocí `scripts/build-msi.ps1`, pokud se změní balení, verze, publikační výstup, assety nebo vstupy instalátoru.
- Proveď relevantní ruční scénáře ve Windows, pokud nativní integraci nelze věrohodně pokrýt automatizovanými testy.
- Udržuj každou změnu úzce zaměřenou a ponech nesouvisející změny v pracovním stromu nedotčené.
