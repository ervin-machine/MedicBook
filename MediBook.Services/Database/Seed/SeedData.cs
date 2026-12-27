namespace MediBook.Services.Database.Seed;

public record SpecializationSeed(string Name, string Description, string Keywords);
public record DoctorSeed(string UserName, string FirstName, string LastName, string Specialization,
                         string City, decimal Price, string Address, string Bio);
public record PatientSeed(string UserName, string FirstName, string LastName, DateOnly DateOfBirth, string City);
public record ClinicalSeed(string Diagnosis, string Findings, string Therapy,
                           string Medication, string Dosage, string Instructions);

/// <summary>Staticki podaci za seed. Logika koja ih koristi je u DataSeeder.</summary>
internal static class SeedData
{
    public static readonly (string Country, string[] Cities)[] CountriesWithCities =
    [
        ("Bosna i Hercegovina", ["Sarajevo", "Mostar", "Tuzla", "Zenica", "Banja Luka"]),
        ("Hrvatska", ["Zagreb", "Split"]),
        ("Srbija", ["Beograd", "Novi Sad"]),
    ];

    /// <summary>
    /// Kljucne rijeci namjerno se preklapaju kod srodnih specijalizacija
    /// (kardiologija/interna: "pritisak, srce"; neurologija/psihijatrija: "san").
    /// Na tome TF-IDF u E10 prepoznaje srodnost.
    /// </summary>
    public static readonly SpecializationSeed[] Specializations =
    [
        new("Kardiologija", "Bolesti srca i krvnih sudova.",
            "srce, pritisak, hipertenzija, aritmija, EKG, holter, bol u grudima, krvni sudovi"),
        new("Interna medicina", "Dijagnostika i liječenje bolesti unutrašnjih organa.",
            "pritisak, dijabetes, šećer, holesterol, krvna slika, umor, srce, stomak"),
        new("Neurologija", "Bolesti mozga, kičmene moždine i perifernih nerava.",
            "glavobolja, migrena, vrtoglavica, epilepsija, nervi, trnjenje, san, moždani udar"),
        new("Psihijatrija", "Mentalno zdravlje i poremećaji raspoloženja.",
            "anksioznost, depresija, stres, nesanica, san, panika, raspoloženje"),
        new("Dermatologija", "Bolesti kože, kose i noktiju.",
            "koža, osip, akne, mladež, ekcem, svrab, kosa, alergija"),
        new("Pedijatrija", "Zdravlje djece od rođenja do adolescencije.",
            "djeca, vakcinacija, temperatura, rast, razvoj, kašalj, alergija"),
        new("Ortopedija", "Kosti, zglobovi, mišići i tetive.",
            "koljeno, kičma, leđa, zglobovi, prelom, kuk, rame, sportske povrede"),
        new("Oftalmologija", "Bolesti oka i poremećaji vida.",
            "vid, oči, naočale, dioptrija, mrena, glaukom, crvenilo oka"),
        new("Ginekologija", "Zdravlje žena i reproduktivnog sistema.",
            "trudnoća, ciklus, ultrazvuk, papa test, hormoni, kontracepcija"),
        new("Otorinolaringologija", "Bolesti uha, grla i nosa.",
            "uho, grlo, nos, sinusi, sluh, krajnici, alergija, vrtoglavica"),
    ];

    public static readonly string[] BloodTypes = ["A+", "A-", "B+", "B-", "AB+", "AB-", "0+", "0-"];

    public static readonly (string Name, string Description, bool IsIdentity)[] DocumentTypes =
    [
        ("Nalaz specijaliste", "Nalaz i mišljenje ljekara specijaliste", false),
        ("Laboratorijski nalaz", "Krvna slika, biohemija, urin", false),
        ("RTG snimak", "Rendgenski snimak", false),
        ("EKG", "Elektrokardiogram", false),
        ("Uputnica", "Uputnica ljekara porodične medicine", false),
        ("Lična karta / Vozačka", "Dokument za verifikaciju identiteta", true),
    ];

    // Prvi doktor ima korisnicko ime "doktor" (test pristup za desktop).
    public static readonly DoctorSeed[] Doctors =
    [
        new("doktor", "Amir", "Hodžić", "Kardiologija", "Sarajevo", 80m, "Titova 12, Sarajevo",
            "Specijalista kardiologije s 15 godina iskustva u dijagnostici i liječenju hipertenzije i aritmija."),
        new("lejla.begic", "Lejla", "Begić", "Kardiologija", "Mostar", 70m, "Kralja Tvrtka 5, Mostar",
            "Bavi se neinvazivnom kardiologijom, ultrazvukom srca i holter monitoringom."),
        new("emir.kovacevic", "Emir", "Kovačević", "Neurologija", "Sarajevo", 90m, "Zmaja od Bosne 33, Sarajevo",
            "Neurolog s posebnim interesom za glavobolje, migrene i poremećaje sna."),
        new("selma.dedic", "Selma", "Dedić", "Neurologija", "Tuzla", 75m, "Turalibegova 18, Tuzla",
            "Iskustvo u liječenju epilepsije i neurodegenerativnih bolesti."),
        new("adnan.mujic", "Adnan", "Mujić", "Dermatologija", "Sarajevo", 60m, "Ferhadija 7, Sarajevo",
            "Dermatolog i venerolog, dermatoskopski pregledi mladeža i liječenje akni."),
        new("amra.hadzic", "Amra", "Hadžić", "Pedijatrija", "Zenica", 50m, "Masarykova 41, Zenica",
            "Pedijatar s 10 godina rada u primarnoj zdravstvenoj zaštiti djece."),
        new("tarik.softic", "Tarik", "Softić", "Ortopedija", "Sarajevo", 85m, "Bulevar Meše Selimovića 2, Sarajevo",
            "Ortoped specijalizovan za sportske povrede koljena i ramena."),
        new("ajla.karic", "Ajla", "Karić", "Oftalmologija", "Banja Luka", 65m, "Kralja Petra I 22, Banja Luka",
            "Pregled vida, određivanje dioptrije i praćenje glaukoma."),
        new("nermin.basic", "Nermin", "Bašić", "Interna medicina", "Tuzla", 55m, "Maršala Tita 60, Tuzla",
            "Internista, dijabetes i metabolički poremećaji."),
        new("dzenana.omerovic", "Dženana", "Omerović", "Ginekologija", "Sarajevo", 70m, "Hamdije Kreševljakovića 9, Sarajevo",
            "Ginekolog i akušer, ultrazvučna dijagnostika i praćenje trudnoće."),
        new("haris.zukic", "Haris", "Zukić", "Otorinolaringologija", "Mostar", 60m, "Rondo 3, Mostar",
            "ORL specijalista, liječenje hroničnog sinusitisa i problema sa sluhom."),
        new("mirela.jukic", "Mirela", "Jukić", "Psihijatrija", "Sarajevo", 95m, "Alipašina 15, Sarajevo",
            "Psihijatar i psihoterapeut, anksiozni i depresivni poremećaji."),
    ];

    // Prvi pacijent ima korisnicko ime "mobile" (test pristup za mobilnu).
    public static readonly PatientSeed[] Patients =
    [
        new("mobile", "Amina", "Selimović", new DateOnly(1995, 4, 12), "Sarajevo"),
        new("kenan.alic", "Kenan", "Alić", new DateOnly(1988, 9, 3), "Sarajevo"),
        new("lamija.hasic", "Lamija", "Hasić", new DateOnly(2001, 1, 22), "Mostar"),
        new("dino.mehic", "Dino", "Mehić", new DateOnly(1979, 11, 30), "Tuzla"),
        new("sara.kurtovic", "Sara", "Kurtović", new DateOnly(1992, 6, 17), "Zenica"),
        new("edin.halilovic", "Edin", "Halilović", new DateOnly(1965, 3, 8), "Sarajevo"),
        new("nejra.dzafic", "Nejra", "Džafić", new DateOnly(1999, 12, 1), "Banja Luka"),
        new("faruk.imamovic", "Faruk", "Imamović", new DateOnly(1984, 7, 25), "Mostar"),
        new("ilma.ramic", "Ilma", "Ramić", new DateOnly(2010, 5, 14), "Sarajevo"),
        new("jasmin.salkic", "Jasmin", "Salkić", new DateOnly(1972, 10, 19), "Tuzla"),
    ];

    public static readonly string[] Reasons =
    [
        "Kontrolni pregled", "Redovni sistematski pregled", "Bol koja traje nekoliko dana",
        "Pogoršanje simptoma nakon terapije", "Druga mišljenja o ranijem nalazu", "Prvi pregled",
    ];

    public static readonly string[] RejectionReasons =
    [
        "Doktor je spriječen u tom terminu.",
        "Termin je rezervisan za hitne slučajeve.",
        "Potrebna je uputnica prije pregleda.",
    ];

    public static readonly string[] ReviewComments =
    [
        "Izuzetno profesionalan i ljubazan pristup.",
        "Sve mi je detaljno objasnio, preporučujem.",
        "Kratko čekanje i temeljit pregled.",
        "Dobar doktor, ali se termin malo kasnio.",
        "Osjećala sam se sigurno i saslušano.",
    ];

    public static readonly Dictionary<string, ClinicalSeed> Clinical = new()
    {
        ["Kardiologija"] = new("Esencijalna hipertenzija", "TA 150/95 mmHg, EKG uredan.", "Smanjiti unos soli, kontrola za 3 mjeseca.",
                               "Amlodipin", "5 mg", "1x dnevno ujutro"),
        ["Interna medicina"] = new("Dijabetes melitus tip 2", "GUK natašte 8.2 mmol/L, HbA1c 7.1%.", "Dijeta i fizička aktivnost.",
                                   "Metformin", "850 mg", "2x dnevno uz obrok"),
        ["Neurologija"] = new("Migrena bez aure", "Neurološki status uredan.", "Voditi dnevnik glavobolja.",
                              "Sumatriptan", "50 mg", "Na početku napada, max 2 tablete dnevno"),
        ["Psihijatrija"] = new("Generalizovani anksiozni poremećaj", "Pojačana napetost i nesanica posljednjih 6 mjeseci.", "Psihoterapija jednom sedmično.",
                               "Sertralin", "50 mg", "1x dnevno ujutro"),
        ["Dermatologija"] = new("Acne vulgaris", "Komedoni i papule na licu.", "Blago čišćenje kože, izbjegavati masne kreme.",
                                "Adapalen gel", "0.1%", "Tanak sloj navečer"),
        ["Pedijatrija"] = new("Akutni bronhitis", "Kašalj, auskultatorno obostrano zviždanje.", "Mirovanje i dosta tečnosti.",
                              "Sirup ambroksol", "15 mg/5 ml", "3x dnevno po 5 ml"),
        ["Ortopedija"] = new("Distorzija koljena", "Otok lijevog koljena, stabilni ligamenti.", "Mirovanje, led, elevacija.",
                             "Ibuprofen", "400 mg", "3x dnevno nakon jela, 5 dana"),
        ["Oftalmologija"] = new("Miopija", "Vid OD -1.5, OS -1.75 dpt.", "Naočale za daljinu.",
                                "Vještačke suze", "kapi", "Po potrebi do 4x dnevno"),
        ["Ginekologija"] = new("Uredan ginekološki nalaz", "UZ male zdjelice uredan.", "Redovna kontrola za godinu dana.",
                               "Folna kiselina", "0.4 mg", "1x dnevno"),
        ["Otorinolaringologija"] = new("Hronični sinusitis", "Otok sluznice nosa, gusti sekret.", "Ispiranje nosa fiziološkom otopinom.",
                                       "Mometazon sprej", "50 mcg", "2 udaha u svaku nosnicu 1x dnevno"),
    };
}