using System.Text.RegularExpressions;

namespace KnfxHub.Core.Discord;

/// <summary>
/// Alphapedia's callouts in French: "Castform Swarm at Route 210 (Sinnoh)"
/// becomes "Essaim de Morphéo · Route 210 (Sinnoh)". The Pokémon of the five
/// regions in their official French names; the places whose French name is
/// sure, the others left as Alphapedia writes them (2026-11-25).
/// </summary>
public static partial class CalloutFrench
{
    /// <summary>English name to French, Gen 1 to 5; those the same in both left out.</summary>
    private static readonly Dictionary<string, string> Pokemon = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Bulbasaur"] = "Bulbizarre",
        ["Ivysaur"] = "Herbizarre",
        ["Venusaur"] = "Florizarre",
        ["Charmander"] = "Salamèche",
        ["Charmeleon"] = "Reptincel",
        ["Charizard"] = "Dracaufeu",
        ["Squirtle"] = "Carapuce",
        ["Wartortle"] = "Carabaffe",
        ["Blastoise"] = "Tortank",
        ["Caterpie"] = "Chenipan",
        ["Metapod"] = "Chrysacier",
        ["Butterfree"] = "Papilusion",
        ["Weedle"] = "Aspicot",
        ["Kakuna"] = "Coconfort",
        ["Beedrill"] = "Dardargnan",
        ["Pidgey"] = "Roucool",
        ["Pidgeotto"] = "Roucoups",
        ["Pidgeot"] = "Roucarnage",
        ["Raticate"] = "Rattatac",
        ["Spearow"] = "Piafabec",
        ["Fearow"] = "Rapasdepic",
        ["Ekans"] = "Abo",
        ["Sandshrew"] = "Sabelette",
        ["Sandslash"] = "Sablaireau",
        ["Clefairy"] = "Mélofée",
        ["Clefable"] = "Mélodelfe",
        ["Vulpix"] = "Goupix",
        ["Ninetales"] = "Feunard",
        ["Jigglypuff"] = "Rondoudou",
        ["Wigglytuff"] = "Grodoudou",
        ["Zubat"] = "Nosferapti",
        ["Golbat"] = "Nosferalto",
        ["Oddish"] = "Mystherbe",
        ["Gloom"] = "Ortide",
        ["Vileplume"] = "Rafflesia",
        ["Venonat"] = "Mimitoss",
        ["Venomoth"] = "Aéromite",
        ["Diglett"] = "Taupiqueur",
        ["Dugtrio"] = "Triopikeur",
        ["Meowth"] = "Miaouss",
        ["Psyduck"] = "Psykokwak",
        ["Golduck"] = "Akwakwak",
        ["Mankey"] = "Férosinge",
        ["Primeape"] = "Colossinge",
        ["Growlithe"] = "Caninos",
        ["Arcanine"] = "Arcanin",
        ["Poliwag"] = "Ptitard",
        ["Poliwhirl"] = "Têtarte",
        ["Poliwrath"] = "Tartard",
        ["Machop"] = "Machoc",
        ["Machoke"] = "Machopeur",
        ["Machamp"] = "Mackogneur",
        ["Bellsprout"] = "Chétiflor",
        ["Weepinbell"] = "Boustiflor",
        ["Victreebel"] = "Empiflor",
        ["Geodude"] = "Racaillou",
        ["Graveler"] = "Gravalanch",
        ["Golem"] = "Grolem",
        ["Rapidash"] = "Galopa",
        ["Slowpoke"] = "Ramoloss",
        ["Slowbro"] = "Flagadoss",
        ["Magnemite"] = "Magnéti",
        ["Magneton"] = "Magnéton",
        ["Farfetch'd"] = "Canarticho",
        ["Seel"] = "Otaria",
        ["Dewgong"] = "Lamantine",
        ["Grimer"] = "Tadmorv",
        ["Muk"] = "Grotadmorv",
        ["Shellder"] = "Kokiyas",
        ["Cloyster"] = "Crustabri",
        ["Gastly"] = "Fantominus",
        ["Haunter"] = "Spectrum",
        ["Gengar"] = "Ectoplasma",
        ["Drowzee"] = "Soporifik",
        ["Hypno"] = "Hypnomade",
        ["Kingler"] = "Krabboss",
        ["Voltorb"] = "Voltorbe",
        ["Electrode"] = "Électrode",
        ["Exeggcute"] = "Nœunœuf",
        ["Exeggutor"] = "Noadkoko",
        ["Cubone"] = "Osselait",
        ["Marowak"] = "Ossatueur",
        ["Hitmonlee"] = "Kicklee",
        ["Hitmonchan"] = "Tygnon",
        ["Lickitung"] = "Excelangue",
        ["Koffing"] = "Smogo",
        ["Weezing"] = "Smogogo",
        ["Rhyhorn"] = "Rhinocorne",
        ["Rhydon"] = "Rhinoféros",
        ["Chansey"] = "Leveinard",
        ["Tangela"] = "Saquedeneu",
        ["Kangaskhan"] = "Kangourex",
        ["Horsea"] = "Hypotrempe",
        ["Seadra"] = "Hypocéan",
        ["Goldeen"] = "Poissirène",
        ["Seaking"] = "Poissoroy",
        ["Staryu"] = "Stari",
        ["Starmie"] = "Staross",
        ["Mr. Mime"] = "M. Mime",
        ["Scyther"] = "Insécateur",
        ["Jynx"] = "Lippoutou",
        ["Electabuzz"] = "Élektek",
        ["Pinsir"] = "Scarabrute",
        ["Magikarp"] = "Magicarpe",
        ["Gyarados"] = "Léviator",
        ["Lapras"] = "Lokhlass",
        ["Ditto"] = "Métamorph",
        ["Eevee"] = "Évoli",
        ["Vaporeon"] = "Aquali",
        ["Jolteon"] = "Voltali",
        ["Flareon"] = "Pyroli",
        ["Omanyte"] = "Amonita",
        ["Omastar"] = "Amonistar",
        ["Aerodactyl"] = "Ptéra",
        ["Snorlax"] = "Ronflex",
        ["Articuno"] = "Artikodin",
        ["Zapdos"] = "Électhor",
        ["Moltres"] = "Sulfura",
        ["Dratini"] = "Minidraco",
        ["Dragonair"] = "Draco",
        ["Dragonite"] = "Dracolosse",
        ["Chikorita"] = "Germignon",
        ["Bayleef"] = "Macronium",
        ["Meganium"] = "Méganium",
        ["Cyndaquil"] = "Héricendre",
        ["Quilava"] = "Feurisson",
        ["Totodile"] = "Kaiminus",
        ["Croconaw"] = "Crocrodil",
        ["Feraligatr"] = "Aligatueur",
        ["Sentret"] = "Fouinette",
        ["Furret"] = "Fouinar",
        ["Noctowl"] = "Noarfang",
        ["Ledyba"] = "Coxy",
        ["Ledian"] = "Coxyclaque",
        ["Spinarak"] = "Mimigal",
        ["Ariados"] = "Migalos",
        ["Crobat"] = "Nostenfer",
        ["Chinchou"] = "Loupio",
        ["Cleffa"] = "Mélo",
        ["Igglybuff"] = "Toudoudou",
        ["Mareep"] = "Wattouat",
        ["Flaaffy"] = "Lainergie",
        ["Ampharos"] = "Pharamp",
        ["Bellossom"] = "Joliflor",
        ["Sudowoodo"] = "Simularbre",
        ["Politoed"] = "Tarpaud",
        ["Hoppip"] = "Granivol",
        ["Skiploom"] = "Floravol",
        ["Jumpluff"] = "Cotovol",
        ["Aipom"] = "Capumain",
        ["Sunkern"] = "Tournegrin",
        ["Sunflora"] = "Héliatronc",
        ["Wooper"] = "Axoloto",
        ["Quagsire"] = "Maraiste",
        ["Espeon"] = "Mentali",
        ["Umbreon"] = "Noctali",
        ["Murkrow"] = "Cornèbre",
        ["Slowking"] = "Roigada",
        ["Misdreavus"] = "Feuforêve",
        ["Unown"] = "Zarbi",
        ["Wobbuffet"] = "Qulbutoké",
        ["Pineco"] = "Pomdepic",
        ["Forretress"] = "Foretress",
        ["Dunsparce"] = "Insolourdo",
        ["Gligar"] = "Scorplane",
        ["Scizor"] = "Cizayox",
        ["Shuckle"] = "Caratroc",
        ["Heracross"] = "Scarhino",
        ["Sneasel"] = "Farfuret",
        ["Slugma"] = "Limagma",
        ["Magcargo"] = "Volcaropod",
        ["Swinub"] = "Marcacrin",
        ["Piloswine"] = "Cochignon",
        ["Corsola"] = "Corayon",
        ["Remoraid"] = "Rémoraid",
        ["Delibird"] = "Cadoizo",
        ["Mantine"] = "Démanta",
        ["Skarmory"] = "Airmure",
        ["Houndour"] = "Malosse",
        ["Houndoom"] = "Démolosse",
        ["Kingdra"] = "Hyporoi",
        ["Stantler"] = "Cerfrousse",
        ["Smeargle"] = "Queulorior",
        ["Tyrogue"] = "Debugant",
        ["Hitmontop"] = "Kapoera",
        ["Smoochum"] = "Lippouti",
        ["Elekid"] = "Élekid",
        ["Miltank"] = "Écrémeuh",
        ["Blissey"] = "Leuphorie",
        ["Larvitar"] = "Embrylex",
        ["Pupitar"] = "Ymphect",
        ["Tyranitar"] = "Tyranocif",
        ["Treecko"] = "Arcko",
        ["Grovyle"] = "Massko",
        ["Sceptile"] = "Jungko",
        ["Torchic"] = "Poussifeu",
        ["Combusken"] = "Galifeu",
        ["Blaziken"] = "Braségali",
        ["Mudkip"] = "Gobou",
        ["Marshtomp"] = "Flobio",
        ["Swampert"] = "Laggron",
        ["Poochyena"] = "Medhyèna",
        ["Mightyena"] = "Grahyèna",
        ["Zigzagoon"] = "Zigzaton",
        ["Linoone"] = "Linéon",
        ["Wurmple"] = "Chenipotte",
        ["Silcoon"] = "Armulys",
        ["Beautifly"] = "Charmillon",
        ["Cascoon"] = "Blindalys",
        ["Dustox"] = "Papinox",
        ["Lotad"] = "Nénupiot",
        ["Seedot"] = "Grainipiot",
        ["Nuzleaf"] = "Pifeuil",
        ["Shiftry"] = "Tengalice",
        ["Taillow"] = "Nirondelle",
        ["Swellow"] = "Hélédelle",
        ["Wingull"] = "Goélise",
        ["Pelipper"] = "Bekipan",
        ["Ralts"] = "Tarsal",
        ["Surskit"] = "Arakdo",
        ["Masquerain"] = "Maskadra",
        ["Shroomish"] = "Balignon",
        ["Breloom"] = "Chapignon",
        ["Slakoth"] = "Parecool",
        ["Slaking"] = "Monaflèmit",
        ["Nincada"] = "Ningale",
        ["Shedinja"] = "Munja",
        ["Whismur"] = "Chuchmur",
        ["Loudred"] = "Ramboum",
        ["Exploud"] = "Brouhabam",
        ["Nosepass"] = "Tarinor",
        ["Sableye"] = "Ténéfix",
        ["Mawile"] = "Mysdibule",
        ["Aron"] = "Galekid",
        ["Lairon"] = "Galegon",
        ["Aggron"] = "Galeking",
        ["Meditite"] = "Méditikka",
        ["Medicham"] = "Charmina",
        ["Electrike"] = "Dynavolt",
        ["Manectric"] = "Élecsprint",
        ["Plusle"] = "Posipi",
        ["Minun"] = "Négapi",
        ["Volbeat"] = "Muciole",
        ["Illumise"] = "Lumivole",
        ["Roselia"] = "Rosélia",
        ["Gulpin"] = "Gloupti",
        ["Swalot"] = "Avaltout",
        ["Numel"] = "Chamallot",
        ["Camerupt"] = "Camérupt",
        ["Torkoal"] = "Chartor",
        ["Grumpig"] = "Groret",
        ["Trapinch"] = "Kraknoix",
        ["Vibrava"] = "Vibraninf",
        ["Flygon"] = "Libégon",
        ["Swablu"] = "Tylton",
        ["Zangoose"] = "Mangriff",
        ["Seviper"] = "Séviper",
        ["Lunatone"] = "Séléroc",
        ["Solrock"] = "Solaroc",
        ["Barboach"] = "Barloche",
        ["Whiscash"] = "Barbicha",
        ["Corphish"] = "Écrapince",
        ["Crawdaunt"] = "Colhomard",
        ["Baltoy"] = "Balbuto",
        ["Claydol"] = "Kaorine",
        ["Lileep"] = "Lilia",
        ["Cradily"] = "Vacilys",
        ["Feebas"] = "Barpau",
        ["Milotic"] = "Milobellus",
        ["Castform"] = "Morphéo",
        ["Shuppet"] = "Polichombr",
        ["Banette"] = "Branette",
        ["Duskull"] = "Skelénox",
        ["Dusclops"] = "Téraclope",
        ["Chimecho"] = "Éoko",
        ["Wynaut"] = "Okéoké",
        ["Snorunt"] = "Stalgamin",
        ["Glalie"] = "Oniglali",
        ["Spheal"] = "Obalie",
        ["Sealeo"] = "Phogleur",
        ["Walrein"] = "Kaimorse",
        ["Clamperl"] = "Coquiperl",
        ["Huntail"] = "Serpang",
        ["Gorebyss"] = "Rosabyss",
        ["Luvdisc"] = "Lovdisc",
        ["Bagon"] = "Draby",
        ["Shelgon"] = "Drackhaus",
        ["Salamence"] = "Drattak",
        ["Beldum"] = "Terhal",
        ["Metang"] = "Métang",
        ["Metagross"] = "Métalosse",
        ["Turtwig"] = "Tortipouss",
        ["Grotle"] = "Boskara",
        ["Chimchar"] = "Ouisticram",
        ["Monferno"] = "Chimpenfeu",
        ["Infernape"] = "Simiabraz",
        ["Piplup"] = "Tiplouf",
        ["Prinplup"] = "Prinplouf",
        ["Empoleon"] = "Pingoléon",
        ["Starly"] = "Étourmi",
        ["Staravia"] = "Étourvol",
        ["Staraptor"] = "Étouraptor",
        ["Bidoof"] = "Keunotor",
        ["Bibarel"] = "Castorno",
        ["Kricketot"] = "Crikzik",
        ["Kricketune"] = "Mélokrik",
        ["Shinx"] = "Lixy",
        ["Budew"] = "Rozbouton",
        ["Cranidos"] = "Kranidos",
        ["Rampardos"] = "Charkos",
        ["Shieldon"] = "Dinoclier",
        ["Burmy"] = "Cheniti",
        ["Wormadam"] = "Cheniselle",
        ["Mothim"] = "Papilord",
        ["Combee"] = "Apitrini",
        ["Vespiquen"] = "Apireine",
        ["Buizel"] = "Mustébouée",
        ["Floatzel"] = "Mustéflott",
        ["Cherubi"] = "Ceribou",
        ["Cherrim"] = "Ceriflor",
        ["Shellos"] = "Sancoki",
        ["Gastrodon"] = "Tritosor",
        ["Ambipom"] = "Capidextre",
        ["Drifloon"] = "Baudrive",
        ["Drifblim"] = "Grodrive",
        ["Buneary"] = "Laporeille",
        ["Lopunny"] = "Lockpin",
        ["Mismagius"] = "Magirêve",
        ["Honchkrow"] = "Corboss",
        ["Glameow"] = "Chaglam",
        ["Purugly"] = "Chaffreux",
        ["Chingling"] = "Korillon",
        ["Stunky"] = "Moufouette",
        ["Skuntank"] = "Moufflair",
        ["Bronzor"] = "Archéomire",
        ["Bronzong"] = "Archéodong",
        ["Bonsly"] = "Manzaï",
        ["Happiny"] = "Ptiravi",
        ["Chatot"] = "Pijako",
        ["Gible"] = "Griknot",
        ["Gabite"] = "Carmache",
        ["Garchomp"] = "Carchacrok",
        ["Munchlax"] = "Goinfrex",
        ["Hippowdon"] = "Hippodocus",
        ["Skorupi"] = "Rapion",
        ["Drapion"] = "Drascore",
        ["Croagunk"] = "Cradopaud",
        ["Toxicroak"] = "Coatox",
        ["Carnivine"] = "Vortente",
        ["Finneon"] = "Écayon",
        ["Lumineon"] = "Luminéon",
        ["Mantyke"] = "Babimanta",
        ["Snover"] = "Blizzi",
        ["Abomasnow"] = "Blizzaroi",
        ["Weavile"] = "Dimoret",
        ["Magnezone"] = "Magnézone",
        ["Lickilicky"] = "Coudlangue",
        ["Rhyperior"] = "Rhinastoc",
        ["Tangrowth"] = "Bouldeneu",
        ["Electivire"] = "Élekable",
        ["Magmortar"] = "Maganon",
        ["Yanmega"] = "Yanméga",
        ["Leafeon"] = "Phyllali",
        ["Glaceon"] = "Givrali",
        ["Gliscor"] = "Scorvol",
        ["Mamoswine"] = "Mammochon",
        ["Gallade"] = "Gallame",
        ["Probopass"] = "Tarinorme",
        ["Dusknoir"] = "Noctunoir",
        ["Froslass"] = "Momartik",
        ["Rotom"] = "Motisma",
        ["Uxie"] = "Créhelf",
        ["Mesprit"] = "Créfollet",
        ["Azelf"] = "Créfadet",
        ["Snivy"] = "Vipélierre",
        ["Servine"] = "Lianaja",
        ["Serperior"] = "Majaspic",
        ["Tepig"] = "Gruikui",
        ["Pignite"] = "Grotichon",
        ["Emboar"] = "Roitiflam",
        ["Oshawott"] = "Moustillon",
        ["Dewott"] = "Mateloutre",
        ["Samurott"] = "Clamiral",
        ["Patrat"] = "Ratentif",
        ["Watchog"] = "Miradar",
        ["Lillipup"] = "Ponchiot",
        ["Herdier"] = "Ponchien",
        ["Stoutland"] = "Mastouffe",
        ["Purrloin"] = "Chacripan",
        ["Liepard"] = "Léopardus",
        ["Pansage"] = "Feuillajou",
        ["Simisage"] = "Feuiloutan",
        ["Pansear"] = "Flamajou",
        ["Simisear"] = "Flamoutan",
        ["Panpour"] = "Flotajou",
        ["Simipour"] = "Flotoutan",
        ["Musharna"] = "Mushana",
        ["Pidove"] = "Poichigeon",
        ["Tranquill"] = "Colombeau",
        ["Unfezant"] = "Déflaisan",
        ["Blitzle"] = "Zébibron",
        ["Zebstrika"] = "Zéblitz",
        ["Roggenrola"] = "Nodulithe",
        ["Boldore"] = "Géolithe",
        ["Gigalith"] = "Gigalithe",
        ["Woobat"] = "Chovsourir",
        ["Swoobat"] = "Rhinolove",
        ["Drilbur"] = "Rototaupe",
        ["Excadrill"] = "Minotaupe",
        ["Audino"] = "Nanméouïe",
        ["Timburr"] = "Charpenti",
        ["Gurdurr"] = "Ouvrifier",
        ["Conkeldurr"] = "Bétochef",
        ["Tympole"] = "Tritonde",
        ["Palpitoad"] = "Batracné",
        ["Seismitoad"] = "Crapustule",
        ["Throh"] = "Judokrak",
        ["Sawk"] = "Karaclée",
        ["Sewaddle"] = "Larveyette",
        ["Swadloon"] = "Couverdure",
        ["Leavanny"] = "Manternel",
        ["Venipede"] = "Venipatte",
        ["Whirlipede"] = "Scobolide",
        ["Scolipede"] = "Brutapode",
        ["Cottonee"] = "Doudouvet",
        ["Whimsicott"] = "Farfaduvet",
        ["Petilil"] = "Chlorobule",
        ["Lilligant"] = "Fragilady",
        ["Basculin"] = "Bargantua",
        ["Sandile"] = "Mascaïman",
        ["Krokorok"] = "Escroco",
        ["Krookodile"] = "Crocorible",
        ["Darumaka"] = "Darumarond",
        ["Darmanitan"] = "Darumacho",
        ["Maractus"] = "Maracachi",
        ["Dwebble"] = "Crabicoque",
        ["Crustle"] = "Crabaraque",
        ["Scraggy"] = "Baggiguane",
        ["Scrafty"] = "Baggaïd",
        ["Sigilyph"] = "Cryptéro",
        ["Yamask"] = "Tutafeh",
        ["Cofagrigus"] = "Tutankafer",
        ["Tirtouga"] = "Carapagos",
        ["Carracosta"] = "Mégapagos",
        ["Archen"] = "Arkéapti",
        ["Archeops"] = "Aéroptéryx",
        ["Trubbish"] = "Miamiasme",
        ["Garbodor"] = "Miasmax",
        ["Minccino"] = "Chinchidou",
        ["Cinccino"] = "Pashmilla",
        ["Gothita"] = "Scrutella",
        ["Gothorita"] = "Mesmérella",
        ["Gothitelle"] = "Sidérella",
        ["Solosis"] = "Nucléos",
        ["Duosion"] = "Méios",
        ["Reuniclus"] = "Symbios",
        ["Ducklett"] = "Couaneton",
        ["Swanna"] = "Lakmécygne",
        ["Vanillite"] = "Sorbébé",
        ["Vanillish"] = "Sorboul",
        ["Vanilluxe"] = "Sorbouboul",
        ["Deerling"] = "Vivaldaim",
        ["Sawsbuck"] = "Haydaim",
        ["Karrablast"] = "Carabing",
        ["Escavalier"] = "Lançargot",
        ["Foongus"] = "Trompignon",
        ["Amoonguss"] = "Gaulet",
        ["Frillish"] = "Viskuse",
        ["Jellicent"] = "Moyade",
        ["Alomomola"] = "Mamanbo",
        ["Joltik"] = "Statitik",
        ["Galvantula"] = "Mygavolt",
        ["Ferroseed"] = "Grindur",
        ["Ferrothorn"] = "Noacier",
        ["Klink"] = "Tic",
        ["Klang"] = "Clic",
        ["Klinklang"] = "Cliticlic",
        ["Tynamo"] = "Anchwatt",
        ["Eelektrik"] = "Lampéroie",
        ["Eelektross"] = "Ohmassacre",
        ["Elgyem"] = "Lewsor",
        ["Beheeyem"] = "Neitram",
        ["Litwick"] = "Funécire",
        ["Lampent"] = "Mélancolux",
        ["Chandelure"] = "Lugulabre",
        ["Axew"] = "Coupenotte",
        ["Fraxure"] = "Incisache",
        ["Haxorus"] = "Tranchodon",
        ["Cubchoo"] = "Polarhume",
        ["Beartic"] = "Polagriffe",
        ["Cryogonal"] = "Hexagel",
        ["Shelmet"] = "Escargaume",
        ["Accelgor"] = "Limaspeed",
        ["Stunfisk"] = "Limonde",
        ["Mienfoo"] = "Kungfouine",
        ["Mienshao"] = "Shaofouine",
        ["Druddigon"] = "Drakkarmin",
        ["Golett"] = "Gringolem",
        ["Golurk"] = "Golemastoc",
        ["Pawniard"] = "Scalpion",
        ["Bisharp"] = "Scalproie",
        ["Bouffalant"] = "Frison",
        ["Rufflet"] = "Furaiglon",
        ["Braviary"] = "Gueriaigle",
        ["Vullaby"] = "Vostourno",
        ["Mandibuzz"] = "Vaututrice",
        ["Heatmor"] = "Aflamanoir",
        ["Durant"] = "Fermite",
        ["Deino"] = "Solochi",
        ["Zweilous"] = "Diamat",
        ["Hydreigon"] = "Trioxhydre",
        ["Larvesta"] = "Pyronille",
        ["Volcarona"] = "Pyrax",
        ["Cobalion"] = "Cobaltium",
        ["Terrakion"] = "Terrakium",
        ["Virizion"] = "Viridium",
        ["Tornadus"] = "Boréas",
        ["Thundurus"] = "Fulguris",
        ["Landorus"] = "Démétéros",
    };

    private static readonly Dictionary<string, string> Places = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Abandoned Ship"] = "Épave",
        ["Aqua Hideout"] = "Repaire Aqua",
        ["Battle Frontier"] = "Zone de Combat",
        ["Bell Tower"] = "Tour Carillon",
        ["Burned Tower"] = "Tour Cendrée",
        ["Celestial Tower"] = "Tour des Cieux",
        ["Cerulean Cave"] = "Caverne Azurée",
        ["Chargestone Cave"] = "Grotte Électrolithe",
        ["Dark Cave"] = "Antre Noir",
        ["Desert Resort"] = "Désert Délassant",
        ["Diglett's Cave"] = "Cave Taupiqueur",
        ["Dragon's Den"] = "Antre du Dragon",
        ["Dragonspiral Tower"] = "Tour Dragospire",
        ["Dreamyard"] = "Site Rêverie",
        ["Eterna Forest"] = "Forêt de Vestigion",
        ["Fiery Path"] = "Chemin Ardent",
        ["Floaroma Meadow"] = "Pré de Floraville",
        ["Fuego Ironworks"] = "Forge Fuego",
        ["Giant Chasm"] = "Grotte Cyclopéenne",
        ["Granite Cave"] = "Grotte Granite",
        ["Great Marsh"] = "Grand Marais",
        ["Ice Path"] = "Route de Glace",
        ["Ilex Forest"] = "Bois aux Chênes",
        ["Iron Island"] = "Île de Fer",
        ["Jagged Pass"] = "Chemin Cahoteux",
        ["Lake Acuity"] = "Lac Savoir",
        ["Lake Valor"] = "Lac Courage",
        ["Lake Verity"] = "Lac Vérité",
        ["Lake of Rage"] = "Lac Colère",
        ["Lake Of Rage"] = "Lac Colère",
        ["Magma Hideout"] = "Repaire Magma",
        ["Meteor Falls"] = "Chutes Météore",
        ["Mt. Chimney"] = "Mont Chimnée",
        ["Mt. Coronet"] = "Mont Couronné",
        ["Mt. Moon"] = "Mont Sélénite",
        ["Mt. Mortar"] = "Mont Creuset",
        ["Mt. Pyre"] = "Mont Mémoria",
        ["Mt. Silver Cave"] = "Grotte du Mont Argenté",
        ["Mt. Ember"] = "Mont Braise",
        ["National Park"] = "Parc Naturel",
        ["New Mauville"] = "New Lavandia",
        ["Old Chateau"] = "Vieux Château",
        ["Oreburgh Mine"] = "Mine de Charbourg",
        ["Petalburg Woods"] = "Bois Clémenti",
        ["Pinwheel Forest"] = "Forêt d'Empoigne",
        ["Pinwheel Forrest"] = "Forêt d'Empoigne",
        ["Pokemon Mansion"] = "Manoir Pokémon",
        ["Pokemon Tower"] = "Tour Pokémon",
        ["Power Plant"] = "Centrale",
        ["Relic Castle"] = "Château Enfoui",
        ["Ruins of Alph"] = "Ruines d'Alpha",
        ["Rusturf Tunnel"] = "Tunnel Mérazon",
        ["Seafoam Islands"] = "Îles Écume",
        ["Sky Pillar"] = "Pilier Céleste",
        ["Slowpoke Well"] = "Puits Ramoloss",
        ["Snowpoint Temple"] = "Temple de Frimapic",
        ["Sprout Tower"] = "Tour Chétiflor",
        ["Stark Mountain"] = "Mont Abrupt",
        ["Team Rocket HQ"] = "QG Team Rocket",
        ["Twist Mountain"] = "Mont Foré",
        ["Union Cave"] = "Caves Jumelles",
        ["Valley Windworks"] = "Les Éoliennes",
        ["Victory Road"] = "Route Victoire",
        ["Viridian Forest"] = "Forêt de Jade",
        ["Wayward Cave"] = "Grotte Égarée",
        ["Whirl Islands"] = "Îles Tourbillon",
        ["Turnback Cave"] = "Grotte Retour",
        ["Shoal Cave"] = "Grotte Tréfonds",

        // Unova, where the phenos are (2026-11-25), checked against Poképédia and Pokébip.
        ["Abundant Shrine"] = "Autel Abondance",
        ["Lostlorn Forest"] = "Bois des Illusions",
        ["Skyarrow Bridge"] = "Pont Sagiciel",
        ["Village Bridge"] = "Pont du Hameau",
        ["Tubeline Bridge"] = "Pont Ferroviaire",
        ["Driftveil Drawbridge"] = "Pont Yoneuve",
        ["Undella Bay"] = "Baie Vaguelone",
        ["Mistralton Cave"] = "Grotte Parsemille",
        ["Seaside Cave"] = "Grotte Littorale",
        ["Moor of Icirrus"] = "Tourbière Flocombe",
        ["Reversal Mountain"] = "Mont Renenvers",
        ["Challenger's Cave"] = "Antre d'Entraînement",
        ["Relic Passage"] = "Chemin Enfoui",
        ["Castelia Sewers"] = "Égouts de Volucité",
        ["Strange House"] = "Manoir de l'Étrange",
    };

    private static readonly Dictionary<string, string> Regions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Unova"] = "Unys",
    };

    public static string Pokemon1(string name) => Pokemon.TryGetValue(name.Trim(), out var french) ? french : name.Trim();

    public static string Place(string name) => Places.TryGetValue(name.Trim(), out var french) ? french : name.Trim();

    /// <summary>
    /// The place of a callout line that has no French name here yet, as
    /// Alphapedia writes it; null when it has one, or is a numbered route,
    /// or the line names no place. The app logs those, to be added.
    /// </summary>
    public static string? UntranslatedPlace(string text)
    {
        var match = PhenoLine().Match(text);

        if (!match.Success)
        {
            match = AtLine().Match(text);
        }

        if (!match.Success)
        {
            return null;
        }

        var place = match.Groups[2].Value.Trim();

        return place.Length == 0 || Places.ContainsKey(place) || NumberedRoute().IsMatch(place) ? null : place;
    }

    public static string Region(string name) => Regions.TryGetValue(name.Trim(), out var french) ? french : name.Trim();

    /// <summary>
    /// A pheno's kind in French, by the word Alphapedia puts before "Pheno":
    /// the moving grass, the ripples on water, the dust in caves, the shadows on bridges.
    /// </summary>
    private static readonly Dictionary<string, string> PhenoKinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Grass"] = "Herbe mouvante",
        ["Water"] = "Tourbillons",
        ["Cave"] = "Poussières",
        ["Dust"] = "Poussières",
        ["Shadow"] = "Ombre",
        ["Flying"] = "Ombre",
        ["Bridge"] = "Ombre",
    };

    /// <summary>The HMs a pheno card asks for, by their French names.</summary>
    private static readonly Dictionary<string, string> Hms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cut"] = "Coupe",
        ["Fly"] = "Vol",
        ["Surf"] = "Surf",
        ["Strength"] = "Force",
        ["Flash"] = "Flash",
        ["Rock Smash"] = "Éclate-Roc",
        ["Waterfall"] = "Cascade",
        ["Dive"] = "Plongée",
        ["Whirlpool"] = "Siphon",
        ["Rock Climb"] = "Escalade",
    };

    /// <summary>True for a pheno's title ("Water Pheno at Abundant Shrine").</summary>
    public static bool IsPheno(string text) => PhenoLine().IsMatch(text);

    /// <summary>
    /// A line under a callout, in French and cut to what helps on the spot;
    /// <c>null</c> for a line that only says what the player already knows.
    /// </summary>
    public static string? Detail(string text)
    {
        var line = text.Trim();

        if (line.Length == 0 || line.Contains("fly there", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (line.Contains("suicidal", StringComparison.OrdinalIgnoreCase))
        {
            return "⚠ Suicidaire";
        }

        if (FoundLine().Match(line) is { Success: true } found)
        {
            return "Pokémon possible : " + Names(found.Groups[1].Value.Trim());
        }

        if (HmLine().Match(line) is { Success: true } hm)
        {
            return "CS : " + string.Join(", ", hm.Groups[1].Value.Split(',', '/').Select(m => m.Trim()).Where(m => m.Length > 0)
                .Select(m => Hms.TryGetValue(m, out var french) ? french : m));
        }

        if (NoteLine().Match(line) is { Success: true } note)
        {
            var said = note.Groups[1].Value.Trim().Trim('(', ')').Trim();
            return Spot(said) is { } spot ? "Position : " + spot : "Note : " + Names(said);
        }

        return Line(line);
    }

    private static readonly char[] SpotSeparators = [' ', '-'];

    /// <summary>"Top Center" as "en haut au centre"; null for a note of another kind.</summary>
    private static string? Spot(string text)
    {
        var words = text.Split(SpotSeparators, StringSplitOptions.RemoveEmptyEntries);
        List<string> said = [];

        foreach (var word in words)
        {
            var french = word.ToUpperInvariant() switch
            {
                "TOP" or "UPPER" => "en haut",
                "BOTTOM" or "LOWER" => "en bas",
                "LEFT" => "à gauche",
                "RIGHT" => "à droite",
                "CENTER" or "CENTRE" or "MIDDLE" => "au centre",
                "NORTH" => "au nord",
                "SOUTH" => "au sud",
                "EAST" => "à l'est",
                "WEST" => "à l'ouest",
                "SIDE" or "PART" or "OF" or "THE" or "AREA" => string.Empty,
                _ => null,
            };

            if (french is null)
            {
                return null;
            }

            if (french.Length > 0)
            {
                said.Add(french);
            }
        }

        return said.Count > 0 ? string.Join(" ", said) : null;
    }

    /// <summary>A callout's line in French; a line of another shape gets its names translated only.</summary>
    public static string Line(string text)
    {
        if (PhenoLine().Match(text) is { Success: true } pheno)
        {
            var region = pheno.Groups[3].Success ? Region(pheno.Groups[3].Value) : "Unys";
            return $"{PhenoKind(pheno.Groups[1].Value)} · {Place(pheno.Groups[2].Value)} ({region})";
        }

        if (SwarmLine().Match(text) is { Success: true } swarm)
        {
            return $"Essaim de {Pokemon1(swarm.Groups[1].Value)} · {Place(swarm.Groups[2].Value)} ({Region(swarm.Groups[3].Value)})";
        }

        if (AlphaLine().Match(text) is { Success: true } alpha)
        {
            return $"{Pokemon1(alpha.Groups[1].Value)} Alpha · {Place(alpha.Groups[2].Value)} ({Region(alpha.Groups[3].Value)})";
        }

        if (AtLine().Match(text) is { Success: true } at)
        {
            return $"{Names(at.Groups[1].Value)} · {Place(at.Groups[2].Value)} ({Region(at.Groups[3].Value)})";
        }

        return Names(text);
    }

    /// <summary>A callout's Pokémon, place and region in French; null for a line of another shape.</summary>
    public static (string Pokemon, string Place, string Region)? Parts(string text)
    {
        // A pheno names no Pokémon: its kind stands first, and its region is Unova when the card leaves it out.
        if (PhenoLine().Match(text) is { Success: true } pheno)
        {
            return (PhenoKind(pheno.Groups[1].Value), Place(pheno.Groups[2].Value),
                pheno.Groups[3].Success ? Region(pheno.Groups[3].Value) : "Unys");
        }

        var match = SwarmLine().Match(text) is { Success: true } swarm ? swarm
            : AlphaLine().Match(text) is { Success: true } alpha ? alpha
            : AtLine().Match(text) is { Success: true } at ? at
            : null;

        return match is null ? null
            : (Names(match.Groups[1].Value), Place(match.Groups[2].Value), Region(match.Groups[3].Value));
    }

    private static string PhenoKind(string word) =>
        PhenoKinds.TryGetValue(word.Trim(), out var french) ? french : "Phéno " + word.Trim();

    /// <summary>Every Pokémon, place and region name found in a free text, put in French.</summary>
    private static string Names(string text)
    {
        // Basculin's two forms, as the French games name them.
        text = StripedForm().Replace(text, m => Pokemon1(m.Groups[2].Value) + (m.Groups[1].Value.Equals("Blue", StringComparison.OrdinalIgnoreCase) ? " Motif Bleu" : " Motif Rouge"));

        text = Word().Replace(text, m => Pokemon.TryGetValue(m.Value, out var french) ? french : m.Value);

        foreach (var (english, french) in Places)
        {
            text = text.Replace(english, french, StringComparison.OrdinalIgnoreCase);
        }

        return text.Replace("Unova", "Unys", StringComparison.OrdinalIgnoreCase)
            .Replace("Swarm", "Essaim", StringComparison.Ordinal)
            .Replace("Pheno", "Phéno", StringComparison.Ordinal);
    }

    [GeneratedRegex(@"^\s*(Grass|Water|Cave|Dust|Shadow|Flying|Bridge)\s+Ph[eé]no(?:menon)?\s+at\s+(.+?)(?:\s+\(([A-Za-z]+)\))?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex PhenoLine();

    [GeneratedRegex(@"^\s*Possibly found(?: here)?\s*:\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex FoundLine();

    [GeneratedRegex(@"^\s*HMs?(?: Required)?\s*:\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex HmLine();

    [GeneratedRegex(@"^\s*Notes?\s*:\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex NoteLine();

    [GeneratedRegex(@"\b(Blue|Red)-Striped\s+(\w+)", RegexOptions.IgnoreCase)]
    private static partial Regex StripedForm();

    [GeneratedRegex(@"^Route\s+\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex NumberedRoute();

    [GeneratedRegex(@"^\s*(.+?) Swarm at (.+?) \(([A-Za-z]+)\)\s*$")]
    private static partial Regex SwarmLine();

    [GeneratedRegex(@"^\s*Alpha (.+?) at (.+?) \(([A-Za-z]+)\)\s*$")]
    private static partial Regex AlphaLine();

    [GeneratedRegex(@"^\s*(.+?) at (.+?) \(([A-Za-z]+)\)\s*$")]
    private static partial Regex AtLine();

    // Names with a dot, apostrophe, dash or sign count as one word: Mr. Mime, Farfetch'd, Ho-Oh, Nidoran♀.
    [GeneratedRegex(@"[A-Za-z][A-Za-z.'\-♀♂2]*(?: Mime| Jr\.)?")]
    private static partial Regex Word();
}
