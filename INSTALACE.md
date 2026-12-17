[← Přehled AV Tools](README.md) · [Příručka funkcí](AV-Tools/README.md)

# Instalace AV Tools 3.2.0 na druhém počítači

## 1. Co vzít s sebou

| Soubor | Kdy ho potřebuješ |
| --- | --- |
| [AV-Tools-3.2.0.zip](https://github.com/TheBeckeros/SolidWorks-Addins/releases/download/v3.2.0/AV-Tools-3.2.0.zip) | Vždy. V sekci Releases → Assets vyber tento konkrétní ZIP. Automatický archiv Source code obsahuje zdroje bez připravené DLL. |
| Soubor .avsettings | Chceš-li stejné předvolby. Na původním PC otevři ozubené kolečko, ulož změny a klikni na **Export**. |
| Vlastní šablony, formáty listů, loga a dokumenty | Pokud je používáš. Přenes i související soubory, na které vedou odkazy. |

Na cílovém PC potřebuješ Windows x64, nainstalovaný desktopový SOLIDWORKS, Windows PowerShell 5.1 x64 a .NET Framework 4.x. Pro první registraci je potřeba souhlas správce. Referenční prostředí je SOLIDWORKS 2026 SP5.2. Máš-li jiný ročník, začni na kopii dokumentu s jeho vlastní šablonou. Více ročníků na stejném PC sdílí registraci.

## 2. Rozbalení a instalace

1. Ulož práci a ukonči všechny instance SOLIDWORKSu.
2. Ověř původ staženého ZIPu. Volitelně porovnej výsledek příkazu níže s kontrolním součtem u vydání. Pokud Windows ve **Vlastnostech** důvěryhodného ZIPu nabízí **Odblokovat**, zaškrtni ho a potvrď před rozbalením.
3. Zvol **Rozbalit vše**. Celou složku **AV-SW** umísti například do **Dokumentů** pod svým účtem. Ponech ji na disku. Instalátor registruje cestu přímo do této složky.
4. Spusť dvojklikem **Instalovat.cmd** pod účtem, který používá SOLIDWORKS. Potvrď samostatnou výzvu správce. Spuštění celého instalátoru pod cizím účtem by zapsalo uživatelskou část registrace jinam.
5. Hledej výpis `AV Tools | startup ON |` a cestu končící na `Panel\AvTools-3.2.0.dll`. Pokud se objeví chyba, okno ponech otevřené a opiš si první hlášení.

```powershell
# Spusť ve složce se staženým ZIPem
Get-FileHash .\AV-Tools-3.2.0.zip -Algorithm SHA256
```

Takto má vypadat rozbalená složka (zkrácený výpis)

```text
Dokumenty
└── AV-SW
    ├── Instalovat.cmd
    ├── Odinstalovat.cmd
    ├── Panel.cmd
    ├── Panel
    │   ├── AvTools-3.2.0.dll
    │   ├── Plugin.ps1
    │   └── Modeling
    ├── Standards
    └── AV Konstrukce
        └── AV A3 Standard.DRWDOT
```

## 3. První kontrola

- Spusť SOLIDWORKS → **Nástroje → Doplňky**. V řádku **AV Tools** zapni aktivní doplněk a načítání při spuštění.
- Otevři díl. V pravém panelu úloh vyber AV Tools a připni ho. Má se zobrazit **Modelování**. Otevři výkres a zkontroluj přepnutí na **Výkres**. V Generátoru zkus Ctrl+F a napiš „drsnost“. Přes F1 ověř nápovědu.
- Ukonči a znovu spusť SOLIDWORKS. Ověř, že panel funguje i bez dalšího spuštění instalátoru.

<a id="prenos"></a>
## 4. Přenos předvoleb a ikon

1. Na cílovém PC si případné dosavadní předvolby zazálohuj přes **Export**.
2. V AV Tools otevři **⚙ → Import**, vyber přenesený soubor **.avsettings** a restartuj SOLIDWORKS. Stejnojmenné předvolby se přepíšou. Zkontroluj oblíbené sady, razítko i směr kolečka, který je globální volbou SOLIDWORKSu.
3. Pro ikony otevři díl a uprav skicu. Na kartě **Skica** klikni pravým do volné části pásu → **Vlastní úpravy → Příkazy → Všechny panely nástrojů**. Přetáhni zelenou skupinu **AV Vazby skici** na kartu Skica a potvrď OK. Zopakuj v sestavě.
4. Na zkušební čáře vyzkoušej **Vodorovně → Samostatně**. Po práci klikni na STOP.

Rozložení ikon a neuložené výběry se přes .avsettings nepřenášejí. Instalátor vypne automatické načítání známých starých verzí AV Pan. Pokud posun pravým tlačítkem nereaguje, zkontroluj stav původního AV Pan v Doplňcích.

## 5. Výkresové šablony a standardy

Instalátor ponechává cesty k šablonám beze změny. Pro přiloženou A3 přidej v **Nástroje → Možnosti → Možnosti systému → Umístění souborů → Šablony dokumentů** cestu ke složce **AV-SW\AV Konstrukce**. Původní cesty ponech. V novém dokumentu vyber **AV A3 Standard** a ověř razítko.

Pro nastavení výkresu otevři na kopii dokumentu **ČSN/ISO → Exportovat .sldstd** a ulož původní standard. Poté přes **Importovat .sldstd** vyber soubor ze složky **Standards**. Ověř kóty, jednotky a promítání. Kompletní knihovna formátů AV a skripty Start.cmd a Obnovit.cmd patří k jinému balíku. Tento ZIP obsahuje jednu šablonu A3 a dva standardy.

<a id="pdf"></a>
## 6. Volitelný export PDF

Pro tlačítko PDF doplněk hledá Python 3.13 v konkrétní cestě. Po instalaci uživatelské verze Pythonu 3.13 zkontroluj v PowerShellu následující příkazy.

```powershell
$py = "$env:LOCALAPPDATA\Programs\Python\Python313\python.exe"
Test-Path $py
# Pokud předchozí příkaz vrátí True
& $py -m pip install PyMuPDF
& $py -I -c "import pymupdf; print(pymupdf.__version__)"
```

Na zkušebním výkresu zvol Shift + kliknutí na PDF, vyber nový soubor a zkontroluj všechny listy. Export AV může vynechat rozpoznaný český školní text v patičce. Používej ho pouze tam, kde to licence dovoluje. Pro zachování původní patičky použij standardní **Uložit jako → PDF**.

## 7. Aktualizace, návrat a odinstalace

Exportuj předvolby a zavři SOLIDWORKS. Ponech starou složku jako zálohu. Novou verzi rozbal do samostatné stálé složky a spusť její **Instalovat.cmd**. Zkontroluj novou cestu ve výpisu. Pro návrat spusť při zavřeném SOLIDWORKSu instalátor původní verze.

Při úplném odebrání spusť **Odinstalovat.cmd** z právě registrované složky. Odstraní i společnou položku v seznamu doplňků na PC. Výkresy a adresář zůstávají na disku. Při přesunu složky nejdřív odregistruj starou cestu a po přesunu zopakuj instalaci.

## 8. Když se něco nedaří

| Příznak | Co ověřit |
| --- | --- |
| Skript je blokovaný | Zkontroluj původ ZIPu a jeho vlastnosti před rozbalením. U firemních zásad požádej správce o schválení skriptů. |
| Doplněk chybí v seznamu | Zkontroluj potvrzení správce a uživatelský účet. Spusť kontrolu níže. |
| Panel se neobjeví | Nech běžet jednu instanci SOLIDWORKSu a spusť Panel.cmd. Zkontroluj případný soubor Panel\AV-Tools.log. |
| Registration incomplete | Zkontroluj cestu k DLL a spusť Instalovat.cmd z konečného umístění. |
| This folder is not registered | Odinstalátor byl spuštěn z jiné kopie. Najdi registrovanou cestu pomocí příkazu níže. |
| PDF hlásí chybějící modul | Ověř import přes přesný Python uvedený v kroku 6. |

<a id="build"></a>
## Diagnostika a sestavení ze zdrojů

Ve složce AV-SW (ve zdrojích AV-Tools) otevři Windows PowerShell x64. První dva příkazy pouze čtou stav.

```powershell
Get-ItemPropertyValue 'HKCU:\Software\Classes\CLSID\{A48D4142-5B91-446F-9C6E-B032F0DBBE69}\InprocServer32' CodeBase
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Panel\Plugin.ps1 Check
```

Pro vývoj použij samostatnou kopii zdrojů. Build přepíše DLL v této kopii. Při zavřeném SOLIDWORKSu uprav cestu na složku obsahující SolidWorks.Interop.sldworks.dll, swpublished a swconst.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Panel\Plugin.ps1 Build -SwDir 'C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS'
```

Pro registraci vlastního sestavení spusť Instalovat.cmd z této kopie. U připraveného ZIPu není kompilace potřeba.
