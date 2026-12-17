using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// Practical field descriptions for the generator and drawing title block.
public static class FieldHelp
{
    private sealed class Entry
    {
        internal readonly string Summary, Detail;

        internal Entry(string summary, string detail)
        {
            Summary = summary;
            Detail = detail;
        }
    }

    private static readonly Dictionary<string, Entry> Fields =
        new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Entry> ContextFields =
        new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> Examples =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    private static void Add(string keys, string summary, string detail)
    {
        foreach (string key in keys.Split('|'))
            Fields.Add(key, new Entry(summary, detail));
    }

    private static void AddExample(string keys, string example)
    {
        foreach (string key in keys.Split('|'))
            Examples.Add(key, example);
    }

    private static void AddContext(string recipe, string field, string summary, string detail, string example)
    {
        string key = recipe + "|" + field;
        ContextFields.Add(key, new Entry(summary, detail));
        Examples.Add(key, example);
    }

    static FieldHelp()
    {
        // Drawing title block
        Add("Název", "Jednoznačné pojmenování výrobku.", "Název je lidsky čitelný popis dílu nebo sestavy. Používej stejnou terminologii jako v kusovníku, ve výrobě a v systému správy dokumentů. Například Příruba pohonu; není vhodné do názvu vepisovat celou konfiguraci nebo číslo revize.");
        Add("Číslo|Číslo výkresu", "Jedinečný identifikátor dokumentu.", "Číslo výkresu identifikuje konkrétní dokument při objednávce, výrobě, kontrole a archivaci. Se změnou se řiď pravidly správy revizí. Číslo má odpovídat číslu používanému v PDM/ERP a souvisejících dokumentech.");
        Add("Revize", "Verze schváleného výkresu.", "Revize označuje stav vydaného dokumentu po řízené změně. Podle firemního systému může být např. A, B nebo 01. Umožňuje dohledat, podle které geometrie, tolerance či technologické podmínky byl díl vyroben. Nová revize může vyžadovat posouzení rozpracované výroby.");
        Add("Druh|Druh dokumentu", "Účel a typ dokumentu.", "Druh určuje účel dokumentace a to, které informace musí být příjemci jednoznačně dostupné.\r\n\r\nVýrobní výkres a výkres součásti obsahují geometrii, rozměry, materiál a další požadavky na samostatnou součást v souladu s firemní metodikou. Výkres sestavy popisuje vztahy a polohy dílů, jejich spojení a obvykle také odkazy na pozice kusovníku. Výkres svařence obsahuje geometrii svařovaného celku, spoje, výrobní stav a požadavky na technologii a kontrolu. Montážní výkres pomáhá díly správně sestavit, např. pomocí poloh, orientace, montážních kót a instrukcí. Výkres polotovaru nebo výkres odlitku stanoví požadavky na výchozí dodávaný tvar a stav před dokončením. Schéma zachycuje funkci, zapojení a logické vztahy. Kusovník identifikuje skladbu výrobku a množství položek.\r\n\r\nZvolený druh pomáhá při vyhledávání dokumentace, archivaci, kontrole úplnosti a při jejím předávání výrobě, montáži nebo nákupu.");
        Add("Polotovar", "Výchozí materiál a jeho tvar.", "Polotovar určuje výchozí dodávanou formu materiálu před výrobou, například tyč Ø40, plech 8 mm, profil nebo odlitek. Pomáhá při nákupu, kalkulaci a volbě technologie. Rozměr polotovaru musí zohledňovat výrobní přídavky, upnutí a případné požadované dodací stavy.");
        Add("Všeobecné tolerance", "Výchozí meze netolerovaných rozměrů.", "Obecné tolerance omezují rozptyl rozměrů, u kterých výkres nemá vlastní toleranci. Tím snižují počet samostatných předpisů. U funkčních uložení a kritických rozměrů vyznač individuální meze. Vyber podle funkce, schopnosti výroby a smluvené edice normy. ISO 2768:2026 se vztahuje na lineární a úhlové rozměry velikosti ve svém rozsahu. Pro geometrické požadavky zvaž samostatnou specifikaci podle ISO 22081. Historické vydání ISO 2768-1:1989 se může používat na starších projektech podle dohody. U svařenců se používá ISO 13920 ve vhodném rozsahu. Ověř i výjimky a případný souběh předpisů.");
        Add("Projekt|Projekt / zakázka", "Vazba dokumentu na zakázku.", "Číslo nebo označení projektu umožňuje seskupit výkresy, poptávky, změny a výrobní dávky ke správné zakázce. Při opakovaném používání standardního dílu respektuj firemní pravidla pro jeho sdílení.");
        Add("Číslo sestavy|Nadřazená sestava", "Identifikátor sestavy, ke které díl patří.", "Jedná se o vztah v konstrukční dokumentaci. U více možných nadřazených sestav použij odpovídající montážní kontext nebo správu PDM. Ověř soulad s kusovníkem této sestavy.");
        Add("Ks na sestavu", "Množství dílu v jedné sestavě.", "Zadej počet shodných instancí v příslušné nadřazené sestavě. Například čtyři šrouby na jeden kryt. Počet pro celou zakázku se získá až z množství sestav a případných náhradních kusů.");
        Add("Číslo kusovníku", "Odkaz na dokument se soupisem dílů.", "Kusovník je seznam položek použitých v sestavě. Jeho identifikátor a revize umožňují vyhledat správnou skladbu výrobku. Ověř shodu s montážními pozicemi a revizí sestavy.");
        Add("Jazyk", "Jazyk dokumentace.", "Pomáhá zvolit jazyk pro poznámky, výrobní instrukce a předávání dokumentace. Pro číselné jednotky a normové symboly používej předpisy platné pro zakázku, i když je text přeložen.");
        Add("Hrubá hmotnost", "Hmotnost před dokončovací výrobou.", "V kontextu polotovaru jde o hmotnost vstupního materiálu před obráběním a dalšími operacemi. Je podkladem pro nákup, manipulaci a cenu. Uveď jednotku a zajisti, aby odpovídala skutečnému dodacímu tvaru.");
        Add("Materiál", "Specifikace materiálu pro model a výrobu.", "Materiál určuje mechanické, tepelné a technologické vlastnosti součásti. Ověř normové označení, stav dodávky, případné požadavky na atest a vazbu údaje na správnou konfiguraci modelu.");
        Add("Čistá hmotnost", "Hmotnost hotového dílu z modelu.", "Hmotnost z CAD závisí na objemu těles zahrnutých do výpočtu a jejich hustotách. Je významná pro manipulaci, dopravu a zatěžování sestavy. Neúplný model, chybná hustota nebo potlačená tělesa mohou údaj ovlivnit.");
        Add("Technologie", "Výrobní postup nebo odkaz na něj.", "Údaj usměrňuje zvolený proces, například obrábění, svařování či řezání. Uveď ho zejména tehdy, když samotná geometrie a kvalitativní požadavky nepostihují důležitou technologickou podmínku.");
        Add("Povrch", "Obecný stav nebo úprava povrchu.", "Může identifikovat ochrannou úpravu, povlak či požadovanou jakost. Přesně vymez plochy, tloušťku a zkušební podmínky, pokud jsou pro funkci rozhodující. Místní drsnost a odlišnosti patří ke konkrétním plochám.");
        Add("Vyhotovil", "Autor nebo zpracovatel dokumentu.", "Identifikuje osobu odpovědnou za zpracování dokumentace a případné objasnění konstrukčního záměru. Vyplnění jména samo o sobě nepředstavuje schválení dokumentu.");
        Add("Schválil", "Odpovědná osoba pro vydání dokumentu.", "Schválení vyjadřuje výsledek kontrolního procesu podle interního systému. Před vyplněním musí být skutečně provedena příslušná kontrola nebo autorizace dokumentace.");
        Add("Datum schválení|Datum vydání", "Datum schváleného stavu dokumentu.", "Datum pomáhá dohledat stav požadavků, norem a vydání dokumentu v návaznosti na revizi. Dodržuj pravidla firmy pro datum schválení a datum formálního vydání; mohou se lišit.");

        // Heat treatment
        Add("Dolní mez", "Nejnižší přípustná tvrdost HRC.", "Tvrdost po kalení a popouštění se specifikuje podle funkce a materiálu. Dolní mez omezuje příliš měkký stav, který může zvyšovat opotřebení nebo deformaci. Mez musí jít ověřit na určeném místě metodou Rockwell C.");
        Add("Horní mez", "Nejvyšší přípustná tvrdost HRC.", "Horní mez zohledňuje například požadavky na houževnatost, odolnost proti lomu a další obrábění. Příliš úzké pásmo zvyšuje náklady a může překročit opakovatelnost procesu. Obě meze mají odpovídat zvolené oceli, průřezu a tepelnému zpracování.");
        Add("Zkušební místa", "Body, v nichž se ověřuje tvrdost.", "Tvrdost může být různá v jádře, na povrchu a v přechodových oblastech. Urči měřitelná místa nebo odkaz na detail, aby dodavatel a kontrola zkoušeli stejnou oblast. Zvaž stopy po vtisku, tloušťku, zakřivení a přípravu vzorku.");
        Add("Cementované plochy|Nitridované plochy", "Rozsah chemicko-tepelné úpravy.", "Cementace zvyšuje obsah uhlíku u povrchu a s následným kalením umožňuje získat tvrdý povrch a vhodné jádro. Nitridace využívá difuzi dusíku. Uveď funkční oblasti, přechody a plochy, které musí zůstat chráněné. Označ je v pohledu nebo detailu, zejména u závitů a přesných uložení.");
        Add("Dolní mez CHD|Horní mez CHD", "Mez účinné hloubky cementované vrstvy.", "CHD vyjadřuje hloubku cementačně kalené vrstvy podle stanoveného kritéria tvrdosti. Dolní mez má zajistit nosnost vrstvy proti kontaktnímu zatížení a opotřebení. Horní mez souvisí s potřebnou strukturou jádra, deformací a náklady. Hloubku posuzuj v konečném stavu po předepsaném dokončení.");
        Add("Dolní mez NHD|Horní mez NHD", "Mez účinné hloubky nitridované vrstvy.", "NHD je hloubka nitridačně zpevněné vrstvy stanovená z průběhu tvrdosti v průřezu. Závisí na materiálu, nitridačním procesu a dosažené tvrdosti jádra. Příliš malá hloubka může omezit funkci při zatížení. Volbu obou mezí a měření konzultuj s technologií a předepsaným kritériem.");
        Add("Dolní mez SHD|Horní mez SHD", "Mez účinné hloubky povrchového kalení.", "SHD vyjadřuje hloubku zpevnění podle předepsaného kritéria tvrdosti při povrchovém kalení, například indukcí. Hloubka ovlivňuje přenos zatížení a odolnost proti opotřebení. Urči i hranice pásma a místa měření; přechod mezi zpevněným povrchem a jádrem je důležitý pro funkci.");
        Add("Kritérium a měřicí postup|Tvrdost a kontrola", "Definice způsobu posouzení úpravy.", "Urči metodiku, rozhodnou mez tvrdosti, zkušební zatížení, měřicí místa, stav po dokončení a případnou kontrolu na průřezu či svědeckém vzorku. Stejná číselná hloubka bez stejného měřicího kritéria může vést k odlišným výsledkům. Vycházej z ISO 18203, příslušné metody tvrdosti a požadavků zakázky.");
        Add("Detail", "Odkaz na vyznačenou oblast úpravy.", "Označení detailu propojuje textový předpis s konkrétním místem na výkresu. Pro indukční kalení vyznač rozsah pásma, jeho přechody, kritická místa a stav dílu při zkoušce.");

        // Sheet cutting
        Add("Označení materiálu", "Normová jakost a dodací stav.", "Označení určuje druh vstupního plechu a jeho vlastnosti. Ovlivňuje řezání, tepelné ovlivnění hran, svařitelnost, ohyb i ochranu povrchu. Ověř shodu s modelem, kusovníkem, normou materiálu a objednávkou.");
        Add("Tloušťka", "Jmenovitá tloušťka řezaného plechu.", "Tloušťka v mm ovlivňuje vhodnou metodu řezání, šířku řezné spáry, tepelný příkon, kolmost řezu a strukturu řezné plochy. Při použití ISO 9013 vyhledej limity pro skutečnou tloušťku a zvolený rozsah jakosti. U výpalku musí údaj souhlasit s objednaným materiálem a modelem.");
        Add("Počet", "Počet shodných výpalků.", "Urči množství výrobků, pro které tato poznámka platí. Výroba jej používá při plánování rozložení na plech. Ověř soulad s kusovníkem a požadovaným množstvím, zejména při rozdílu mezi výrobní dávkou a počtem dílů na sestavu.");
        Add("Metoda|Metoda řezání", "Technologie dělení materiálu.", "Laser a plazma využívají tepelnou energii. Plamen je vhodný zejména pro určité uhlíkové oceli. Vodní paprsek může omezit tepelně ovlivněnou oblast a má vlastní technologická omezení. Volbu ovlivňuje materiál, tloušťka, cena, rychlost, úkos a jakost hran. ISO 9013 pokrývá vybrané tepelné metody v definovaném rozsahu, takže vodní paprsek vyžaduje jinou specifikaci.");
        Add("Identifikace řezů", "Přiřazení požadavku ke konkrétním řezům.", "Uveď celý vnější obrys, vnitřní otvory, konkrétní hranu či odkaz na detail. Rozdílné řezy mohou mít odlišné funkční požadavky, například při navazujícím svařování nebo přesné montáži. Rozsah předpisu musí být při kontrole jednoznačný.");
        Add("Rozsah u|Kolmost nebo úhel řezu u", "Jakost úhlu a kolmosti řezné plochy.", "Parametr u podle ISO 9013 vyjadřuje šíři pásma mezi dvěma rovnoběžnými přímkami vedenými v požadovaném úhlu, do něhož se musí vejít posuzovaný profil řezu. Zahrnuje tedy zejména chybu úhlu i místní nerovnost řezné plochy. Ovlivňuje styčnou plochu, spáru ve svaru a rozměr při montáži. Čísla 1 až 5 označují rozsahy v normě, přičemž menší číslo obecně představuje přísnější požadavek. Konkrétní mez v mm závisí na tloušťce. Před měřením ověř stanovenou část řezné plochy, protože se neměří celý profil včetně přechodů u horní a spodní hrany. Zvol rozsah podle funkce a schopností technologie.");
        Add("Rozsah Rz5|Struktura povrchu Rz5", "Jakost struktury tepelného řezu.", "Rz5 charakterizuje drsnost řezné plochy prostřednictvím průměru výšek profilových prvků z pěti sousedních dílčích měřených úseků. Vliv mají například rýhy po procesu řezání. Hodnota se měří v µm v předepsaném místě na řezu. Čísla 1 až 4 jsou rozsahy podle ISO 9013 a jejich číselné meze závisí na tloušťce. Nižší rozsah vyžaduje jemnější řeznou plochu. Volba má souviset s navazujícím zpracováním, únavou, těsněním nebo pohledovou funkcí.");
        Add("Rozměrová třída", "Třída rozměrové přesnosti tepelného řezání.", "Rozměrová třída ISO 9013 omezuje odchylky vybraných rozměrů řezu podle pravidel normy. Ověř, že platí pro metodu a skutečné rozměry výpalku. Jakost u a Rz5 lze požadovat nezávisle na rozměrové přesnosti. Kritické otvory či dosedací plochy uveď s vlastní tolerancí.");

        // Welding
        Add("Typ svaru", "Geometrie svaru a způsob přípravy spoje.", "Koutový svar spojuje obvykle šikmé nebo kolmé plochy. Tupé svary mohou vyžadovat přípravu hran typu I, V, U nebo další tvar. Bodové a švové svary mají vlastní symboliku. Typ vybírej podle konstrukce spoje, přístupu, zatížení, tloušťky, proveditelnosti a technologického postupu. Symbol musí odpovídat skutečné geometrii.");
        Add("Umístění", "Kam se značka nebo svar vztahuje.", "U svaru rozliš stranu šipky, opačnou stranu či oboustranný svar v souladu se systémem značení. U poznámky z knihovny SOLIDWORKS vyber vazbu na konkrétní prvek nebo volné vložení na list. Ověř, že šipka a zobrazená geometrie vedou k jedinému výkladu.");
        Add("Rozměr", "Velikost účinného svaru.", "U koutového svaru a vyjadřuje jmenovitou výšku účinného průřezu a z délku odvěsny. Například a3 znamená požadavek na účinnou výšku 3 mm. U ostatních typů závisí význam rozměru na symbolu. Velikost se stanovuje z pevnostního návrhu, únavy, tloušťky spojovaných dílů a technologie.");
        Add("Délka nebo úseky", "Délka a opakování svarových úseků.", "Pro souvislý svar může být uvedena konkrétní délka. Přerušovaný svar má počet a délky úseků a rozestupy podle zvoleného systému ISO 2553. Délka a rozmístění ovlivňují únosnost, tuhost, vnášené teplo a deformace. Při těsnicí funkci posuď vhodnost přerušovaného svaru.");
        Add("Proces / WPS|Označení WPS a revize", "Identifikace svařovací technologie.", "WPS je specifikace postupu svařování. Obsahuje zejména důležité parametry použité na daném spoji, například přípravu, proces, materiál, přídavný materiál a pracovní parametry. Označení a revize umožňují dohledat správný postup a případnou požadovanou kvalifikaci.");
        Add("Po obvodu", "Svar je požadován kolem označeného spoje.", "Obvodový symbol má být použit tam, kde skutečně požaduješ svar po obvodu příslušného spoje. Pro neuzavřený, částečný nebo geometricky složitý rozsah doplň jednoznačné vymezení a zvaž proveditelnost ze všech stran.");
        Add("Montážní svar", "Svar prováděný na místě montáže.", "Značka umožňuje odlišit svařování v dílně od svařování při montáži. Rozhodnutí ovlivňuje přístup, podmínky práce, ochranu proti okolí, dopravu a kontrolu. Ujasni odpovědnost a vhodný postup svařování na místě.");
        Add("Střídavé úseky", "Přerušované svary na protilehlých stranách.", "Střídání znamená posun svarových úseků mezi stranami spoje, pokud to předpis dovoluje. Může ovlivnit tepelný příkon, deformace, tuhost a zatížení jednotlivých úseků. Vymez obě strany, délky, počet a rozteče podle zvoleného systému.");
        Add("Proces", "Číslo svařovacího procesu dle ISO 4063.", "111 označuje ruční obloukové svařování obalenou elektrodou, 131 MIG s plným drátem, 135 MAG s plným drátem a 141 TIG s plným přídavným materiálem. 121 je svařování pod tavidlem. Volba procesu ovlivňuje vhodnost pro materiál, produktivitu, vnesené teplo a jakost. Proces sám neurčuje všechny podmínky svaru; doplň WPS podle potřeby.");
        Add("Délky a úhly", "Třída obecných tolerancí svařence.", "ISO 13920 rozlišuje třídy A až D pro délkové a úhlové rozměry. Konkrétní mez se odečte podle druhu a velikosti rozměru, přičemž třída A je obecně nejpřísnější. Ověř stav svařence a dosažitelnost po svaření a rovnání.");
        Add("Geometrie", "Třída obecných geometrických tolerancí svařence.", "ISO 13920 používá samostatné třídy E až H pro příslušné geometrické odchylky. Zvol třídu s ohledem na velikost svařence, deformaci, měření a náklady na rovnání. Funkční plochy či jiné kritické charakteristiky toleruj zvlášť.");
        Add("Výrobní stav a rozsah", "Stav výrobku a platnost tolerancí.", "Urči např. stav po svaření a rovnání nebo po obrábění. Mezi těmito stavy se mohou geometrie a rozměry měnit. Předejdeš sporům o to, kdy požadavek měřit a které části jsou zahrnuté.");
        Add("Systém značek", "Konvence pro stranu svaru a symboliku.", "ISO 2553 stanovuje systém A s dvojicí referenčních čar a systém B s jednou referenční čarou. Zvolený systém určuje čtení strany svaru. Na dokumentu používej konzistentní značení a ověř nastavení nativního editoru SOLIDWORKS.");
        Add("Identifikace svarů", "Které svary předpis zahrnuje.", "Urči označení svarů, skupinu spojů nebo jednoznačný rozsah. Je to důležité při přiřazení WPS, úrovně kvality, kontroly a záznamů o výsledcích. Rozdílné požadavky na kritické spoje označ samostatně.");
        Add("Stupeň kvality", "Požadovaná mez vad svaru.", "Úrovně B, C a D stanovují různou přísnost přípustných nedokonalostí v rámci zvolené normy, B bývá nejpřísnější. Zvaž funkci, zatížení, důsledky poruchy, způsob provozu a kontrolní přístup. Stupeň kvality nenahrazuje pevnostní návrh spoje ani plán kontroly.");
        Add("Norma kvality", "Pravidla hodnocení nedokonalostí svaru.", "ISO 5817 se vztahuje na vybrané tavně svařované spoje u oceli, niklu a titanu a jejich slitin. ISO 10042 pokrývá příslušné obloukově svařované spoje hliníku a jeho slitin. Ověř přesný rozsah, materiál, postup a vydání normy.");
        Add("Rozsah vizuální kontroly", "Kolik a které svary se vizuálně zkouší.", "Například všechny označené svary nebo přesně definovaný výběr. ISO 17637 se používá při vizuálním zkoušení příslušných svarových spojů. Vizuální zkoušení zjišťuje především viditelné vady. Případná potřeba dalších metod a jejich rozsah vychází z požadavků návrhu, zakázky a kontrolního plánu.");

        // Surface texture, undefined edges and geometry
        Add("Hlavní parametr|Parametr", "Měřená vlastnost drsnosti povrchu.", "Ra popisuje střední velikost absolutních odchylek profilu. Rz vyjadřuje výškové charakteristiky profilu citlivější na výraznější nerovnosti. Pro stejný povrch nelze Ra a Rz obecně převádět pevným poměrem. Volbu přizpůsob funkci, směru stop, těsnění, tření, únavě či pohledovým nárokům. Podrobnosti předpisu vycházejí z ISO 21920.");
        Add("Hodnota", "Mez zvoleného parametru drsnosti v µm.", "Menší hodnota Ra obvykle vyžaduje jemnější povrch, jiný dokončovací postup a pečlivější měření. Například Ra 3,2 µm může být výrobně snazší než Ra 0,4 µm. Výsledná drsnost závisí na materiálu, technologii a podmínkách měření; vhodnost urči podle funkce a zkontroluj požadovanou interpretaci značky.");
        Add("Uspořádání", "Způsob zápisu obecné drsnosti a výjimek.", "Hlavní značka umožňuje zadat požadavek pro obecně zahrnuté povrchy. Závorka může signalizovat, že existují místní požadavky; konkrétní výjimky vyznač u příslušných ploch v pohledu. Zvol přehledný zápis a ověř, že odpovídá edici normy a šabloně výkresu.");
        Add("Výjimky", "Drsnosti odlišné od hlavního požadavku.", "Seznam umožní uvést další hodnoty drsnosti, například Ra 0,8 a Ra 6,3 µm. Každou výjimku zároveň přiřaď příslušné ploše v pohledu. To umožní výrobě určit, které plochy vyžadují zvláštní dokončení.");
        Add("Úběr", "Zda smí být materiál odebrán.", "Základní značka dovoluje způsob výroby zvolit, příčka požaduje odebrání materiálu a kroužek odebrání materiálu zakazuje. Rozhodnutí je důležité například u neobrobených odlitků, hotových funkčních povlaků či broušených dosedacích ploch. I při volné metodě musí být splněna požadovaná textura.");
        Add("Platnost", "Místní nebo obecná platnost hrany.", "Místní značka popisuje konkrétní identifikovanou hranu. Obecná specifikace může platit pro další neurčené hrany v definovaném rozsahu. Přesnou geometrii zkosení nebo zaoblení urči kótou, pokud je pro funkci rozhodující.");
        Add("Směr", "Požadovaný úbytek nebo dovolený přesah.", "Ve specifikaci hrany neurčitého tvaru znamená mínus požadovaný úbytek materiálu a plus dovolený přesah vzhledem k teoretické hraně. Znak ± připouští obě možnosti v uvedených mezích. Volba závisí na typu hrany a její funkci. Případný otřep může vadit při manipulaci, těsnění či montáži. Značka má vycházet z ISO 13715 a odpovídat konkrétnímu místu.");
        Add("Mez odchylky", "Mez přípustné neurčité hrany v mm.", "Určuje velikost dovolené odchylky vzhledem k teoretické hraně podle druhu značky a znaménka. Ovlivňuje bezpečnou manipulaci, montáž, těsnost a užitný rozměr. Předepsaný tvar nebo přesný úhel zkosení vyžaduje odpovídající kótu.");
        Add("Identifikace hran", "Které hrany podléhají požadavku.", "Označ funkční přechody a konkrétní hrany v pohledu nebo detailu. Ujasni, zda předpis zahrnuje vnější i vnitřní hrany. Rozdílné požadavky mohou vzniknout například kvůli montáži, únavě či těsnění.");
        Add("Detail s grafickým předpisem|Detail se značkou", "Odkaz na konkrétní grafický předpis.", "Detail má obsahovat skutečnou značku a její přiřazení, případně nominální geometrii, toleranci a meze. Odkaz umožňuje jasně propojit text s grafickou specifikací, a tím brání použití požadavku na nesprávný prvek.");
        Add("Plochy|Lakované plochy|Obráběné plochy", "Vymezení platnosti požadavku na povrchu.", "Vyjmenuj plochy nebo odkaž na pohled či číselně či graficky označenou oblast. V případě ochranné úpravy vyznač i oblasti s maskováním. U obrábění rozliš povrchy, které mají zůstat v původním stavu, od těch, na nichž je předepsán úběr.");
        Add("Charakteristika", "Která geometrická vlastnost se omezuje.", "Tolerance tvaru posuzuje např. přímost nebo rovinnost. Orientace hodnotí např. kolmost k základně, poloha vztah prvku k teoreticky přesné geometrii a házení odchylku při otáčení kolem základní osy. Zvol charakteristiku podle konkrétního funkčního rizika a pravidel ISO 1101. Každá může mít jiné toleranční pole a podmínky kontroly.");
        Add("Tolerance", "Šířka nebo průměr tolerančního pole.", "Číslo v mm určuje dovolený rozsah geometrické odchylky podle symbolu a zvoleného tvaru pole. Při zpřísnění tolerance mohou růst náklady na výrobu, upnutí a měření. Hodnota se odvozuje z funkce součásti a tolerančního rozboru sestavy.");
        Add("Toleranční pole", "Tvar prostoru přípustné geometrie.", "Symbol ⌀ znamená válcové či kruhové toleranční pole tam, kde je tento způsob specifikace použitelný. Příklad je tolerování polohy osy otvoru ve válcové oblasti. Bez ⌀ určuje pole konkrétní geometrická charakteristika a související pravidla.");
        Add("Modifikátor", "Vazba geometrie na množství materiálu.", "M značí požadavek maxima materiálu, často využitelný při zajištění montovatelnosti. L je požadavek minima materiálu, využitelný například při ochraně minimální tloušťky stěny. Použitelnost a výsledné hranice se řídí ISO 2692 a vyžadují vhodné tolerované prvky velikosti.");
        Add("Základna 1", "Primární základna geometrické specifikace.", "Základna vychází z fyzického prvku součásti a vytváří referenci měření. Primární základna má nejvyšší prioritu v soustavě. Například dosedací rovina může při vhodném uspořádání omezit tři stupně volnosti. Vyber ji podle skutečné funkce, způsobu montáže a měření.");
        Add("Základna 2", "Sekundární základna po primární.", "Druhá základna zpřesňuje polohování po uplatnění primární základny. Může například omezovat další volnost bočního posunu nebo natočení. Její pořadí vychází z montážní funkce; použij označení uvedené na výkresu.");
        Add("Základna 3", "Terciární základna soustavy.", "Třetí základna doplňuje orientaci a polohu po uplatnění primární a sekundární reference. Je vhodná pouze tehdy, když ji funkční požadavek vyžaduje. Dbej na jednoznačné pořadí a úplné označení fyzických referenčních prvků.");
        Add("Vložení", "Způsob připojení tolerančního rámečku.", "Vazba na vybraný prvek přiřazuje požadavek konkrétnímu prvku výkresu. Volný rámeček musí mít následně jednoznačně definovanou platnost. Bez správného přiřazení by kontrola nevěděla, co měřit.");
        Add("Označení základny", "Písmenný identifikátor základny.", "Písmeno odkazuje na referenční prvek a propojuje značku základny s tolerančním rámečkem. Použij jednoznačné označení a ověř přípustný zápis podle příslušných pravidel GPS. Stejný odkaz musí označovat stejnou základnu v odpovídajícím kontextu.");
        Add("Třída dle ISO 2768:2026|Historická třída", "Třída obecných rozměrových tolerancí.", "Třída je zkratka pro soubor mezí odchylek podle druhu a velikosti rozměru. Vybírej podle funkce rozměrů a technologických schopností, ne pouze podle zvyklosti. ISO 2768:2026 určuje obecné tolerance rozměrů velikosti ve vymezeném rozsahu. Pro starší ISO 2768-1:1989 existují třídy f, m, c a v. U nové edice ověř přesné znění, tabulky, rozsah a smluvní použití.");
        Add("Rozsah rozměrů velikosti a výjimky|Rozsah a výjimky", "Vymezení rozměrů nebo prvků s obecným předpisem.", "Určuje, které rozměry, plochy nebo části podléhají obecnému požadavku a které jsou vyňaty nebo mají vlastní specifikaci. Ověř, že rozsah souhlasí s normou a že souběh různých požadavků je jednoznačný. Funkční rozměry s vlastním požadavkem označ v pohledu.");
        Add("Odkaz na toleranční rámeček", "Grafický předpis obecné geometrie.", "ISO 22081 umožňuje obecnou geometrickou specifikaci, která musí být správně vymezena. Rámeček profilu povrchu a soustava základen mají určit referenci i rozsah. Uveď jednoznačný odkaz, aby nevznikl konflikt s místními požadavky.");

        // Coatings, machining and casting
        Add("RAL Classic", "Čtyřmístné označení barevného odstínu.", "Ověř odstín pomocí fyzického vzorníku RAL Classic nebo schváleného referenčního vzorku. Shodné číslo odstínu automaticky nezaručuje stejný lesk, strukturu a vzhled na různých podkladech. U pohledových dílů dohodni tyto požadavky samostatně.");
        Add("Dolní mez tloušťky|Horní mez tloušťky", "Přípustná tloušťka vrstvy v µm.", "Dolní mez musí zajistit potřebné ochranné a povrchové vlastnosti. Horní mez může omezovat rozměry uložení, riziko vzhledových vad a náklady. Vymez měření po vytvrzení či vyschnutí vrstvy a zohledni hrany, rohy a přesné funkční plochy.");
        Add("Specifikace povrchu a předúpravy", "Stav podkladu a výsledný vzhled.", "Příprava povrchu ovlivňuje přilnavost a trvanlivost. Popiš čištění a vhodnou předúpravu, dále případný lesk, strukturu, zkušební podmínky a maskování. Požadavky zvol podle prostředí a podle konkrétního nátěrového systému.");
        Add("Specifikace systému", "Odkaz na úplný systém ochranného nátěru.", "Uveď jednoznačné označení systému, vrstvy a technologické podmínky dle použitých produktů a projektu. Trvanlivost ochrany souvisí s přípravou podkladu, tvorbou vrstvy, prostředím a údržbou. Firemní označení musí odkazovat na dostupný schválený popis.");
        Add("Kategorie prostředí", "Korozní podmínky provozu.", "Podle ISO 12944 se prostředí rozlišuje podle jeho korozního působení, například při atmosférickém vystavení či ponoření. Vlhkost, chemikálie, soli, UV záření a další vlivy pomáhají určit vhodný systém. Kategorie prostředí není sama o sobě zárukou trvanlivosti; zohledni požadovanou dobu do údržby.");
        Add("Jmenovitá tloušťka NDFT", "Jmenovitá suchá tloušťka nátěru v µm.", "NDFT označuje jmenovitou tloušťku suché vrstvy. Je předepsaným parametrem systému, který kontrola vyhodnocuje stanovenou metodou. Upřesni, zda se vztahuje na celkový systém, nebo dílčí vrstvu, a jaké podmínky měření a přípustné odchylky platí.");
        Add("Značka", "Symbol z knihovny technického výkresu.", "Vyber symbol podle skutečného charakteru rozměru či podmínky. Průměr, hloubka a zahloubení rozlišují různé geometrické údaje. Obalová podmínka a materiálové modifikátory mají specifický normový význam. Přiřaď symbol k odpovídající kótě nebo prvku a ověř interpretaci podle normy výkresu.");
        Add("Hodnota nebo popis", "Číselný či doplňkový údaj ke značce.", "Samostatná značka knihovny doplní zadaný text. Pro rozměr, který se má aktualizovat s modelem, použij přímo odpovídající nativní kótu nebo popis díry. Doplň jednotku jen tehdy, když je v kontextu dokumentu potřeba.");
        Add("Označení otvorů", "Přiřazení závitu ke konkrétním otvorům.", "Uveď skupinu nebo odkaz na pohled. Shodný závit může mít na různých místech jinou délku, stoupání nebo toleranci. Přesný popis u díry usnadňuje obrábění a kontrolu.");
        Add("Jmenovitý průměr", "Jmenovitá velikost metrického závitu.", "Například M8 označuje metrický závit jmenovitého průměru 8 mm. Je třeba zvolit standardní kombinaci se stoupáním a toleranční třídou. Jmenovitý průměr vnitřního závitu se liší od doporučeného průměru předvrtání.");
        Add("Stoupání", "Axiální vzdálenost sousedních závitových profilů.", "Například pro běžný M8 se používá stoupání 1,25 mm, existují i jemnější stoupání. Volba ovlivňuje kompatibilitu protikusu, nástroj a profil závitu. Ověř standardní kombinaci podle metrických závitových tabulek.");
        Add("Třída vnitřního závitu", "Toleranční třída vnitřního závitu.", "Příkladem je 6H; číslo označuje stupeň tolerance a písmeno polohu tolerančního pole. Volba musí být kompatibilní s vnějším závitem. Povlak, tepelné zpracování nebo funkce spoje mohou vyžadovat odlišné tolerance či kontrolní podmínky.");
        Add("Délka plného profilu", "Použitelná hloubka úplného závitu.", "Délka plného profilu ovlivňuje nosnost závitového spoje a možnost zašroubování. Ve slepém otvoru zohledni prostor pro neúplné závity, výběh nástroje a případný volný prostor pod šroubem. Délku urči podle zatížení, materiálu a návrhu spoje.");
        Add("Hloubka předvrtání", "Celková požadovaná hloubka vrtaného otvoru.", "U slepého závitu poskytuje prostor pro použitelný profil, výběh závitníku, jeho náběh a tvar dna vrtaného otvoru. Potřebná rezerva závisí na nástroji a technologii. Ověř zbytkovou tloušťku stěny a skutečný způsob kótování hloubky.");
        Add("Rozměrový stupeň DCTG", "Stupeň obecných rozměrových tolerancí odlitku.", "DCTG určuje rozměrové tolerance příslušných odlitků podle ISO 8062-3. Mez závisí na rozměru a stupni. Volba souvisí s metodou odlévání, materiálem, velikostí a výrobní způsobilostí. Ověř zvlášť funkční rozměry, tloušťku stěn a rozměry obráběných ploch.");
        Add("Geometrický stupeň GCTG", "Stupeň obecných geometrických tolerancí odlitku.", "GCTG se vztahuje na příslušné geometrické charakteristiky vymezené normou ISO 8062-3, například rovinnost a některé orientační odchylky. Záleží na velikosti prvků a vyjádření na výkresu. Kritické geometrické požadavky a nezahrnuté charakteristiky předepiš samostatně.");
        Add("Stupeň RMAG", "Stupeň požadovaného přídavku na obrábění.", "ISO 8062-3 stanovuje stupně přídavků pro obrábění odlitků. Potřebný přídavek se volí podle technologie odlévání, rozměrů a obrábění. Má zajistit odstranění nerovností a splnění finálních rozměrů při hospodárné výrobě.");
        Add("Přídavek na plochu", "Tloušťka materiálu pro následné obrábění.", "Přídavek RMA se vyjadřuje v mm na příslušnou plochu. U protilehlých obráběných ploch může být nutné zohlednit přídavky na obou stranách. Posuď toleranci odlitku, deformace, tloušťky stěn a navazující operace, aby po obrábění zůstal požadovaný rozměr.");

        // Examples illustrate what belongs in the field. Numerical examples are not design recommendations.
        AddExample("Název", "Příruba převodovky (název je shodný s položkou v kusovníku).");
        AddExample("Číslo|Číslo výkresu", "VP-042-001 (pouze příklad interního číslování).");
        AddExample("Revize", "B (výkres ve druhém vydání podle firemního pravidla A, B, C).");
        AddExample("Druh|Druh dokumentu", "Výrobní výkres pro soustruženou přírubu. Sestavný výkres pro skříň s přírubou a spojovacími díly.");
        AddExample("Polotovar", "Kruhová tyč Ø50 × 72 mm pro finální součást Ø48 × 70 mm. Přídavky je třeba stanovit dle upnutí a technologie.");
        AddExample("Všeobecné tolerance", "ISO 2768:2026 / m, pokud je tato třída schválená pro danou zakázku. Přesné uložení Ø20 H7 má vlastní předpis. Svařenec může mít například ISO 13920 BF, jen pokud jsou obě třídy odůvodněné.");
        AddExample("Projekt|Projekt / zakázka", "ZAK-2026-041 (stejný identifikátor ve výrobní dokumentaci a zakázce).");
        AddExample("Číslo sestavy|Nadřazená sestava", "VP-042-000 (sestava, ve které je daný díl použit).");
        AddExample("Ks na sestavu", "4 (v montáži jsou čtyři stejné podložky). Pro tři sestavy jde bez dalších potřeb o 12 ks.");
        AddExample("Číslo kusovníku", "BOM-VP042-00 rev. B (odpovídá vydání sestavného výkresu).");
        AddExample("Jazyk", "CS (výrobní dokumentace v češtině podle podnikového značení).");
        AddExample("Hrubá hmotnost", "1,20 kg pro vstupní polotovar, který po obrábění váží 0,95 kg.");
        AddExample("Materiál", "S355J2 (v modelu i v kusovníku musí být zavedena správná skutečná jakost a její vlastnosti).");
        AddExample("Čistá hmotnost", "0,95 kg, pokud model skutečně obsahuje všechna tělesa dokončeného dílu se správnou hustotou.");
        AddExample("Technologie", "Soustružit, poté brousit funkční průměr dle označení na výkresu.");
        AddExample("Povrch", "Práškový lak RAL 7035 na plochách označených A, dosedací plochy bez povlaku.");
        AddExample("Vyhotovil", "Jméno nebo firemní identifikátor konstruktéra, například J. Novák.");
        AddExample("Schválil", "Jméno schvalující osoby po provedení předepsaného schvalovacího procesu.");
        AddExample("Datum schválení|Datum vydání", "17.12.2026 (datum skutečného schválení nebo vydání příslušné revize).");

        AddExample("Dolní mez", "48 HRC, pokud funkční rozbor a zkouška materiálu potvrdily interval 48 až 52 HRC.");
        AddExample("Horní mez", "52 HRC k dolní mezi 48 HRC. Jde o ukázku dvojice navzájem slučitelných hodnot.");
        AddExample("Zkušební místa", "A a B dle detailu C. Kontrola je tak navázána na konkrétní místa označená na výkresu.");
        AddExample("Cementované plochy", "Boky a dna zubů označené A, ostatní oblasti podle vyznačeného maskování.");
        AddExample("Nitridované plochy", "Funkční válcová plocha A, závit a přesné dosednutí mimo vyznačené pásmo.");
        AddExample("Dolní mez CHD", "0,8 mm při předem zdůvodněném rozsahu CHD 0,8 až 1,2 mm.");
        AddExample("Horní mez CHD", "1,2 mm k dolní mezi 0,8 mm.");
        AddExample("Dolní mez NHD", "0,3 mm při předem zdůvodněném rozsahu NHD 0,3 až 0,4 mm.");
        AddExample("Horní mez NHD", "0,4 mm k dolní mezi 0,3 mm.");
        AddExample("Dolní mez SHD", "1,5 mm při předem zdůvodněném rozsahu SHD 1,5 až 2,0 mm.");
        AddExample("Horní mez SHD", "2,0 mm k dolní mezi 1,5 mm.");
        AddExample("Detail", "A (na detailu A jsou graficky vyznačené začátky a konce kalených pásů).");
        AddExample("Kritérium a měřicí postup", "dle kontrolního plánu KP-07, který uvádí mez tvrdosti, zatížení a místa měření.");
        AddExample("Tvrdost a kontrola", "dle KP-08 rev. B, který určuje měřicí podmínky, kritérium NHD a povrchovou tvrdost.");

        AddExample("Označení materiálu", "S235JR (pouze příklad označení jakosti).");
        AddExample("Tloušťka", "5 mm (zadaná tloušťka plechu se musí shodovat s modelem a podkladem pro posouzení jakosti řezu).");
        AddExample("Počet", "12 ks stejného výpalku na výrobní dávku podle kusovníku.");
        AddExample("Metoda řezání|Metoda", "Plazma pro ocelový plech, pokud vyhovuje předepsané jakosti a aplikačním podmínkám.");
        AddExample("Identifikace řezů", "vnější obrys (odlišné požadavky na vnitřní otvory jsou popsány zvlášť).");
        AddExample("Rozsah u|Kolmost nebo úhel řezu u", "3 (požadovaný rozsah kolmosti nebo úhlu). Číselná mez v mm se určí z tloušťky a normy.");
        AddExample("Rozsah Rz5|Struktura povrchu Rz5", "3 (požadovaný rozsah struktury řezné plochy). Číselná mez v µm se určí z tloušťky a normy.");
        AddExample("Rozměrová třída", "2 (pokud je pro daný proces a rozměr použitelná a lze ji výrobně splnit).");

        AddExample("Typ svaru", "Koutový (spoj dvou plechů do T, pokud geometrie spoje vyžaduje koutový svar).");
        AddExample("Umístění", "Na straně šipky při svařování pouze ze strany, na kterou odkazuje šipka.");
        AddExample("Rozměr", "a3 pro koutový svar, tedy účinná výška 3 mm. Alternativní hodnota z5 označuje odvěsnu o délce 5 mm. Obě velikosti jsou ilustrační a nejsou vzájemně totožné.");
        AddExample("Délka nebo úseky", "40 pro souvislý úsek délky 40 mm. U přerušovaného svaru 3x20(15) vyjadřuje způsob zápisu počtu, délky a mezery podle příslušného systému.");
        AddExample("Proces / WPS", "135 nebo WPS-01, pokud tím skutečně odkazuješ na schválený vhodný postup.");
        AddExample("Po obvodu", "Ano (jen pokud má svar probíhat v celém označeném obvodu).");
        AddExample("Montážní svar", "Ano (pokud se nosný držák svařuje k konstrukci až v místě montáže).");
        AddExample("Střídavé úseky", "Ano při požadovaném oboustranném přerušovaném svaru se střídáním jednotlivých úseků.");
        AddExample("Proces", "135 – MAG, plný drát (jednoznačné číslo procesu v poznámce).");
        AddExample("Délky a úhly", "B, například jako první písmeno kombinace BF. Ověřit mez podle velikosti rozměru.");
        AddExample("Geometrie", "F, například jako druhé písmeno kombinace BF. Ověřit mez pro příslušnou geometrickou charakteristiku.");
        AddExample("Výrobní stav a rozsah", "po svaření a rovnání, před obráběním (výrobní postup a kontrola používají stejný stav).");
        AddExample("Systém značek", "A (používá dvojici referenčních čar).");
        AddExample("Identifikace svarů", "S1 až S3 (na výkresu jsou označeny svary S1, S2 a S3).");
        AddExample("Označení WPS a revize", "WPS-01 rev. A (odkaz na skutečně vypracovaný a schválený dokument).");
        AddExample("Stupeň kvality", "C, pokud je tento stupeň stanoven pro uvedené spoje příslušným návrhem.");
        AddExample("Norma kvality", "ISO 5817:2023 pro příslušné tavně svařované ocelové spoje. Pro příslušné obloukově svařované hliníkové spoje ISO 10042:2018.");
        AddExample("Rozsah vizuální kontroly", "100 % označených svarů, pokud to požaduje kontrolní plán.");

        AddExample("Hlavní parametr|Parametr", "Ra (hodnota 3,2 µm se potom vztahuje k tomuto konkrétnímu parametru).");
        AddExample("Hodnota", "3,2 µm jako ukázka meze Ra. Pro Rz se stejnou číselnou hodnotou platí odlišná definice.");
        AddExample("Uspořádání", "Výjimky v závorce při hlavním Ra 3,2 a místním Ra 0,8. Místní značku Ra 0,8 doplň do pohledu.");
        AddExample("Výjimky", "0,8; 6,3 (při hlavním parametru Ra, pokud dotčené plochy skutečně mají oba odlišné požadavky).");
        AddExample("Úběr", "Povinný, například na funkční obrobené ploše. Výběr se provádí odpovídající grafickou značkou.");
        AddExample("Platnost", "Vybraná hrana po označení konkrétního vrcholu nebo hrany, případně obecně na listu pro předepsaný rozsah.");
        AddExample("Směr", "- pro požadavek úbytku materiálu. Plus připouští přesah a ± připouští obě možnosti.");
        AddExample("Mez odchylky", "0,3 mm se znaménkem - jako příklad meze neurčité hrany. Pro přesné zkosení s úhlem se vyžaduje odpovídající kóta.");
        AddExample("Identifikace hran", "vnější hrany A a B dle detailu C.");
        AddExample("Detail s grafickým předpisem", "B (detail B obsahuje symbol podle ISO 21204 a příslušné geometrické vymezení).");
        AddExample("Detail se značkou", "A (detail A obsahuje nativní značku textury, její přiřazení a případné měřicí podmínky).");
        AddExample("Plochy|Lakované plochy|Obráběné plochy", "A a B, které jsou na výkresu očíslovány nebo vyznačeny šrafováním.");
        AddExample("Charakteristika", "Rovinnost pro dosedací plochu. Kolmost pro kontrolu jejího vztahu k základně, pokud to funkce vyžaduje.");
        AddExample("Tolerance", "0,05 mm u rovinnosti. Skutečná plocha musí v předepsaném rozsahu splnit podmínku mezi dvěma rovnoběžnými rovinami oddělenými 0,05 mm.");
        AddExample("Toleranční pole", "⌀ u polohy osy otvoru s válcovým polem, nebo Bez ⌀ u rovinnosti.");
        AddExample("Modifikátor", "M u vhodné polohy otvoru, pokud byl požadavek maxima materiálu zohledněn při funkčním návrhu spoje.");
        AddExample("Základna 1", "A, dosedací rovina v příslušném pohledu s vyznačenou značkou základny A.");
        AddExample("Základna 2", "B, vhodná referenční plocha navazující na základnu A podle konstrukce.");
        AddExample("Základna 3", "C, prvek doplňující polohování po uplatnění základen A a B.");
        AddExample("Vložení", "Na vybraný prvek (před vložením označit odpovídající konkrétní prvek).");
        AddExample("Označení základny", "A (stejné písmeno se uvádí v navazujícím tolerančním rámečku).");
        AddExample("Třída dle ISO 2768:2026", "m (konkrétní volbu dolož rozborem funkce a tabulkami platné edice normy).");
        AddExample("Historická třída", "m v zápisu ISO 2768-1:1989, jestliže zakázka výslovně předepisuje tuto historickou edici.");
        AddExample("Rozsah rozměrů velikosti a výjimky|Rozsah a výjimky", "jednotlivě netolerované rozměry velikosti, s individuálně tolerovanými funkčními rozměry vyznačenými v pohledech.");
        AddExample("Odkaz na toleranční rámeček", "v detailu A, který má skutečně zakreslenou obecnou geometrickou specifikaci.");

        AddExample("RAL Classic", "7035, podle schváleného barevného vzorku.");
        AddExample("Dolní mez tloušťky", "60 µm, při předem schváleném rozsahu vrstvy 60 až 80 µm.");
        AddExample("Horní mez tloušťky", "80 µm k dolní mezi 60 µm.");
        AddExample("Specifikace povrchu a předúpravy", "TP-17 rev. B, který stanoví schválenou předúpravu, strukturu, lesk a kontrolu.");
        AddExample("Specifikace systému", "nátěrový plán NP-03 rev. A s definovanými materiály vrstev a technologickým postupem.");
        AddExample("Kategorie prostředí", "C3, pokud posouzení korozního prostředí podle ISO 12944-2 tuto kategorii skutečně potvrdilo.");
        AddExample("Jmenovitá tloušťka NDFT", "160 µm celkové suché tloušťky, pokud ji předepisuje ověřený konkrétní nátěrový systém.");
        AddExample("Značka", "Průměr u rozměru válcového prvku.");
        AddExample("Hodnota nebo popis", "10 pro značku průměru (výsledné označení ⌀10, pokud je právě tento průměr požadován).");
        AddExample("Označení otvorů", "1 až 4, pokud všem čtyřem otvorům přísluší shodná závitová specifikace.");
        AddExample("Jmenovitý průměr", "8 u závitu M8 × 1,25.");
        AddExample("Stoupání", "1,25 mm u běžného metrického závitu M8.");
        AddExample("Třída vnitřního závitu", "6H (standardní příklad označení; kompatibilitu s protikusem a případným povlakem ověřit).");
        AddExample("Délka plného profilu", "12 mm v uvažovaném slepém závitu M8, pokud to pevnostní a montážní návrh dovoluje.");
        AddExample("Hloubka předvrtání", "18 mm k plnému profilu 12 mm jako příklad rozdílných údajů. Potřebná skutečná rezerva se ověřuje podle vrtáku a závitníku.");
        AddExample("Rozměrový stupeň DCTG", "8, pokud skutečná technologie a rozměry odlitku splní příslušné mezní odchylky.");
        AddExample("Geometrický stupeň GCTG", "5, pokud odpovídá požadované geometrii a dosažitelné výrobní kvalitě.");
        AddExample("Stupeň RMAG", "F, jestliže příslušné tabulky ISO 8062-3 a technologické podmínky dávají vhodný přídavek.");
        AddExample("Přídavek na plochu", "3 mm na plochu. Mezi dvěma protilehlými rovinami to ilustračně znamená 6 mm navíc před obráběním, k čemuž je nutné zohlednit tolerance odlitku.");

        // Same label can refer to a different object or inspection activity, depending on the selected recipe.
        AddContext("Výpalek z plechu", "Tloušťka", "Tloušťka polotovaru před řezáním.", "Tloušťka zde popisuje jmenovitý vstupní plech pro výpalek. Ovlivňuje objednávku materiálu, hmotnost, rozložení výpalků, nastavení řezu i případný navazující ohyb. Například model plechu tloušťky 5 mm musí mít objednaný odpovídající polotovar. Zkontroluj také materiál a jeho běžné dodací tolerance.", "5 mm pro model výpalku z plechu P5.");
        AddContext("Jakost tepelného řezu", "Tloušťka", "Tloušťka, z níž se posuzuje jakost řezu.", "Pro zvolený proces řezání potřebuje norma ISO 9013 skutečnou tloušťku řezané oblasti. Ovlivňuje normové mezní hodnoty u a Rz5, možnosti kontroly a výrobní dosažitelnost. Je třeba odlišit tloušťku plechu od délky řezu a od šířky spáry.", "5 mm při plazmovém řezu plechu 5 mm, s rozsahy u a Rz5 určenými samostatně.");
        AddContext("Kód jakosti ISO 9013", "Tloušťka", "Tloušťka jako podklad pro kód jakosti.", "Kód ISO 9013 spojuje rozsahy u, Rz5 a případnou rozměrovou třídu. Tloušťka určuje použitelnost konkrétních tříd a hodnoty příslušných mezí. Kód uvedený v poznámce nemusí obsahovat tloušťku přímo, protože plyne z výkresu. Proto zkontroluj skutečný model a rozsah normy pro vybranou metodu.", "5 mm, pokud je skutečná tloušťka řezu v příslušném rozsahu normy.");
        AddContext("Jakost tepelného řezu", "Metoda", "Tepelná technologie pro posouzení u a Rz5.", "Metoda ovlivňuje kvalitu hrany a použitelnost normy. Kyslíkový plamen spoléhá na vhodný materiál s oxidační reakcí, plazma působí tepelným plazmovým paprskem a laser koncentrovaným laserovým svazkem. Při výběru zohledni materiál, tloušťku a zkušební možnosti. Požadovaná jakost musí být dosažitelná u dodavatele.", "Plazma, pokud je tento proces sjednán s výrobcem plechového výpalku.");
        AddContext("Kód jakosti ISO 9013", "Metoda", "Metoda stanovující použitelnost kódu ISO 9013.", "Kód má význam pouze ve spojení s normou a jejím rozsahem použití. Pro vybranou metodu ověř, zda lze předepsat zamýšlený rozsah u, Rz5 i rozměrovou třídu a tloušťku. Tento údaj je podkladem validace, i když nemusí být přímo ve výsledném číselném kódu.", "Laser, s potvrzením rozměrových podmínek u dodavatele.");
        AddContext("Cementace a kalení", "Kritérium a měřicí postup", "Kritérium měření hloubky CHD.", "Hloubka CHD se odvozuje z průběhu tvrdosti v průřezu cementačně kalenou oblastí. Její hodnota závisí na stanovené rozhodné mezi a podmínkách měření. Doplň zkušební metodu, místo a výrobní stav. Ověř požadovanou zkoušku dle sjednané edice ISO 18203. Při následném broušení urči, zda se CHD požaduje na hotovém povrchu.", "dle KP-07 rev. A pro CHD, včetně měřicího kritéria a ověření po dokončení.");
        AddContext("Indukční kalení", "Kritérium a měřicí postup", "Kritérium měření hloubky SHD.", "SHD vyjadřuje hloubku povrchového zpevnění stanovenou z tvrdosti v průřezu. U indukčně kalených pásů ovlivňuje výsledek místo odběru průřezu, klesání tvrdosti a přechod ke struktuře jádra. Vymez způsob kontroly po konečném obrábění a předepsanou tvrdost i kritérium pro SHD podle příslušné normy.", "dle KP-09 s měřením SHD v řezu vyznačeném na detailu A.");
        AddContext("Značky svarů a WPS", "Identifikace svarů", "Které svary se provádí podle uvedeného WPS.", "Vyber značené spoje, pro které skutečně platí stejný svařovací postup. Rozdílný materiál, tloušťka, poloha nebo typ svaru mohou vyžadovat jiný WPS. Je vhodné mít označení svarů a WPS společně ve výrobní dokumentaci.", "S1 až S3 podle WPS-01 rev. A.");
        AddContext("Kvalita a vizuální kontrola", "Identifikace svarů", "Které svary mají požadovanou kvalitu a kontrolu.", "Tento údaj přiřazuje stupeň kvality a rozsah kontroly konkrétním svarům. Rozdílná důležitost spojů může vyžadovat různý stupeň kvality, různé kontrolní metody či odlišný rozsah zkoušení. Označení je podkladem kontrolního protokolu.", "S1 (samostatný kritický svar kontrolovaný dle předepsaných podmínek).");
        AddContext("Značka svaru", "Umístění", "Určuje stranu spoje požadovaného svaru.", "Strana šipky je strana spoje, ke které odkazuje šipka. Opačná je druhá strana. Oboustranné provedení požaduje označené svary na obou stranách. Poloha značky na referenční čáře musí odpovídat systému A nebo B podle ISO 2553. Ověř přístup pro svařování a skutečnou geometrii výkresu.", "Na straně šipky při koutovém svaru přístupném z jedné označené strany.");
        AddContext("Značka z knihovny SW", "Umístění", "Určuje grafické přiřazení vložené značky.", "Vybraný prvek vytváří značku u konkrétní geometrie podle možností nativního editoru. Volně na listu umožňuje umístění textového symbolu bez takového prvku. U funkčního rozměru preferuj příslušný SW popis díry nebo skutečnou kótu propojenou s modelem, aby se údaj mohl aktualizovat.", "Vybraný prvek s označeným otvorem Ø10, nebo Volně na listu pro doplňkovou poznámku.");
        AddContext("Drsnost na listu", "Hodnota", "Obecná mez vybraného parametru textury.", "Hlavní hodnota platí v rozsahu obecné specifikace výkresu. Lokální výjimky musí být zřetelně přiřazeny k jednotlivým povrchům. Menší Ra obvykle vyžaduje jemnější obrábění a vyšší cenu. Při přechodu na Rz se změní měřená veličina, takže hodnotu je nutné znovu stanovit.", "Ra 3,2 µm jako obecná hodnota, pokud místní funkční plocha má například vlastní Ra 0,8.");
        AddContext("Drsnost u hrany", "Hodnota", "Místní mez textury vybraného povrchu.", "Hodnota se přiřadí hraně nebo povrchu v pohledu, který má být posuzován podle příslušné značky. Na ostatních površích zůstává jejich vlastní nebo obecná drsnost. Určující je konkrétní funkce povrchu, například kluzné vedení či dosedání.", "Ra 0,8 µm pro lokální funkční plochu, pokud byla taková textura ověřena jako potřebná.");
        AddContext("Textura povrchu Ra nebo Rz", "Hodnota", "Požadovaná mez textury uvedená v poznámce.", "Číselná hodnota a parametr v textu musí souhlasit se skutečně vloženou grafickou specifikací v označeném detailu. Funkci mohou ovlivnit i další parametry, směr stop a měřicí podmínky, které lze doplnit zvoleným standardem textury.", "Ra 3,2 µm pro plochu A, přičemž odpovídající značka je v detailu B.");
        AddContext("Drsnost u hrany", "Parametr", "Veličina místního požadavku na texturu.", "Ra je aritmetická průměrná velikost odchylek profilu. Rz souvisí s výškou profilových nerovností. U místní funkční plochy rozhoduje například těsnicí, kluzná nebo pohledová funkce. Hodnoty Ra a Rz nelze bez další znalosti profilu převést jedním konstantním koeficientem.", "Ra, pokud je místní požadavek skutečně specifikován parametrem Ra.");
        AddContext("Textura povrchu Ra nebo Rz", "Parametr", "Veličina svázaná s předpisem v detailu.", "Parametr zde identifikuje veličinu obecným nebo skupinovým textovým předpisem. Odkaz na detail musí zachytit stejný parametr i jeho mez a případně další podmínky měření podle ISO 21920. Záměna Ra za Rz by změnila význam požadavku.", "Rz, pokud je grafický předpis pro plochu A skutečně založen na Rz.");
        AddContext("Drsnost na listu", "Úběr", "Povolený způsob výroby pro obecnou značku a výjimky.", "Pro jednotlivé značky vyber obecně přípustnou metodu, povinný úběr nebo zákaz úběru. U obecné drsnosti má volba dopad na všechny zahrnuté povrchy. Pokud odlitek obsahuje neobrobené a obrobené plochy, musí být tento rozsah vyznačen jednoznačně a místní výjimky přiřazené v pohledech.", "Hlavní značka bez předepsaného úběru a místní Ra 0,8 s povinným úběrem na obrobeném vedení.");
        AddContext("Drsnost u hrany", "Úběr", "Povoluje, požaduje nebo zakazuje úběr na vybrané ploše.", "Grafický znak určuje způsob výroby příslušného místního povrchu. Povinný úběr je například vhodný, jestliže funkce vyžaduje obrobení plochy. Zákaz úběru se používá pro plochu, která musí zůstat ve vhodném původním výrobním stavu. Ponech výrobci volnost, pokud funkce způsob úběru neurčuje.", "Povinný na označené broušené dosedací ploše.");
        AddContext("Textura povrchu Ra nebo Rz", "Plochy", "Povrchy s konkrétním požadavkem na texturu.", "Identifikuj skutečné funkční, pohledové nebo jiné plochy, pro které platí společný parametr a mez drsnosti. Grafický detail má jednoznačně určit oblast. Pokud má plocha více odlišných oblastí, označ jejich hranice.", "plochy A a B dle pohledu C.");
        AddContext("Ochranný nátěrový systém", "Plochy", "Povrch zahrnutý do ochranného nátěrového systému.", "Uveď plochy s předepsaným ochranným systémem, včetně jednoznačného maskování závitů, dosednutí, svarových příprav nebo jiných výjimek. Přechody mezi natřenými a jinak upravenými plochami musí být výrobně proveditelné. Povlak může měnit funkční rozměry a vhodnost spojů.", "vnější plochy A, mimo závity M8 a dosedací plochy B.");
        AddContext("Historické tolerance ISO 2768-1:1989", "Rozsah a výjimky", "Platnost staršího předpisu pro netolerované rozměry.", "Vydání ISO 2768-1:1989 má vlastní tabulky a hranice použití. Pro starou dokumentaci je třeba zachovat smluvený rozsah a místní výjimky. Nová edice ISO 2768:2026 změnila zejména rozsah na rozměry velikosti, takže starý a nový zápis mohou vést k rozdílným požadavkům. Nepřepisuj existující předpis bez posouzení dopadu.", "všechny jednotlivě netolerované rozměry v rozsahu historického vydání, mimo hodnoty s vlastním mezním předpisem.");
        AddContext("Obecný profil ISO 22081", "Rozsah a výjimky", "Oblast platnosti obecné geometrické specifikace.", "Vyznač prvky, k nimž se obecná specifikace vztahuje, a rozsah jejích výjimek v souladu s příslušnou normou. Zároveň musí existovat úplný grafický předpis a použitelná soustava základen. Bez správného vymezení může obecný profil předepsat nechtěnou geometrickou podmínku i na jiný prvek.", "příslušné obrobené povrchy dle označení a grafického rámečku na výkresu, s místními výjimkami v pohledech.");
        AddContext("Obecné tolerance odlitku", "Rozsah a výjimky", "Které rozměry a geometrie odlitku jsou zahrnuté.", "ISO 8062-3 se používá pro definované obecné rozměrové a geometrické tolerance odlitků. Urči skutečný stav odlitku, vyjmi individuálně tolerované prvky a zohledni zvláštní pravidla pro některé charakteristiky. Rozměry po obrábění musí splnit vlastní funkční specifikaci a mohou vyžadovat jiný všeobecný předpis.", "odlitecké plochy v dodaném stavu, mimo jednotlivě tolerované a finálně obráběné plochy.");
    }

    private static Entry Find(string field, string recipe = null)
    {
        Entry entry;
        if (!String.IsNullOrEmpty(recipe) && ContextFields.TryGetValue(recipe + "|" + field, out entry))
            return entry;
        if (Fields.TryGetValue(field ?? "", out entry)) return entry;
        return new Entry("Údaj podle zvoleného předpisu.",
            "Zadej jednoznačnou hodnotu podle funkce výrobku, technologického postupu a požadavků zakázky. Ověř její jednotku, rozsah a způsob kontroly.");
    }

    public static string Summary(string field, string recipe = null)
    {
        return Find(field, recipe).Summary;
    }

    public static string Detail(string field, string recipe = null)
    {
        return Find(field, recipe).Detail;
    }

    public static string Example(string field, string recipe = null)
    {
        string example;
        if (!String.IsNullOrEmpty(recipe) && Examples.TryGetValue(recipe + "|" + field, out example))
            return example;
        return Examples.TryGetValue(field ?? "", out example) ? example : "";
    }

    internal static string Source(string recipe, string field)
    {
        if (field == "Všeobecné tolerance")
            return "ISO 2768:2026\r\nhttps://www.iso.org/standard/85741.html\r\nISO 22081:2021\r\nhttps://www.iso.org/standard/72514.html\r\nHistorické vydání ISO 2768-1:1989\r\nhttps://www.iso.org/standard/7748.html";
        if (String.IsNullOrEmpty(recipe)) return null;
        if (recipe.Contains("kalení") || recipe.Contains("Kalení") || recipe == "Nitridace")
            return "ISO 15787 — předepisování tepelné úpravy\r\nhttps://www.iso.org/standard/56851.html\r\nISO 18203:2026 — hloubka zpevněných vrstev\r\nhttps://www.iso.org/standard/89021.html";
        if (recipe.Contains("řezu") || recipe.Contains("9013"))
            return "ISO 9013 — tepelné řezání\r\nhttps://www.iso.org/standard/60321.html";
        if (recipe == "Metoda svařování")
            return "ISO 4063 — čísla procesů\r\nhttps://www.iso.org/standard/75108.html";
        if (recipe == "Obecné tolerance svařence")
            return "ISO 13920 — tolerance svařenců\r\nhttps://www.iso.org/standard/86032.html";
        if (recipe == "Kvalita a vizuální kontrola")
            return "ISO 5817 — úrovně kvality\r\nhttps://www.iso.org/standard/80209.html\r\nISO 10042 — kvalita svarů hliníku\r\nhttps://www.iso.org/standard/70566.html\r\nISO 17637 — vizuální kontrola\r\nhttps://www.iso.org/standard/67259.html";
        if (recipe.Contains("svar") || recipe.Contains("WPS"))
            return "ISO 2553 — značky svarů\r\nhttps://www.iso.org/standard/72740.html";
        if (recipe.Contains("Drsnost") || recipe.Contains("Textura"))
            return "ISO 21920-1 — označení textury povrchu\r\nhttps://www.iso.org/standard/72196.html\r\nISO 21920-2 — parametry profilové textury\r\nhttps://www.iso.org/standard/72226.html";
        if (recipe == "Hrany neurčitého tvaru")
            return "ISO 13715 — hrany neurčitého tvaru\r\nhttps://www.iso.org/standard/61328.html";
        if (recipe == "Přechodová hrana")
            return "ISO 21204 — specifikace přechodových hran\r\nhttps://www.iso.org/standard/70084.html";
        if (recipe.Contains("Geometrická") || recipe.Contains("Značka základny"))
            return "ISO 1101 — geometrické tolerování\r\nhttps://www.iso.org/standard/66777.html\r\nISO 2692 — maximum a minimum materiálu\r\nhttps://www.iso.org/standard/74592.html\r\nISO 5459 — základny a soustavy základen\r\nhttps://www.iso.org/standard/87855.html";
        if (recipe.Contains("22081"))
            return "ISO 22081 — obecné geometrické a rozměrové specifikace\r\nhttps://www.iso.org/standard/72514.html";
        if (recipe.Contains("Historické tolerance"))
            return "ISO 2768-1:1989 — historické vydání\r\nhttps://www.iso.org/standard/7748.html";
        if (recipe.Contains("2768"))
            return "ISO 2768:2026 — obecné tolerance rozměrů velikosti\r\nhttps://www.iso.org/standard/85741.html";
        if (recipe.Contains("odlitku"))
            return "ISO 8062-3 — tolerance a přídavky odlitků\r\nhttps://www.iso.org/standard/77952.html";
        if (recipe.Contains("nátěrový"))
            return "ISO 12944-5 — ochranné nátěrové systémy\r\nhttps://www.iso.org/standard/12944-5";
        if (recipe == "Metrický slepý závit")
            return "ISO 965-1 — tolerování metrických závitů\r\nhttps://www.iso.org/standard/57778.html";
        return null;
    }

    public static void Show(IWin32Window owner, string field, string recipe = null)
    {
        var r=Array.Find(Recipe.All(),item=>item.Name==recipe);HelpWindow.Open(owner,r==null?"Razítko":r.Category);
    }
}
