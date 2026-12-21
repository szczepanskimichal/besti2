using besti2.Application.Bookings;
using besti2.Application.Images;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Persistence;

// The three demo businesses come from the migrations (HasData), so every new database gets them.
// On bestiapp.no they must not exist: customers would see fake businesses and could book there.
// The example pages that do exist there are the showcases below (IsDemo, no bookings, not in the search).
public static class DemoData
{
    public static readonly Guid[] BusinessIds =
    [
        new("11111111-1111-1111-1111-111111111111"), // Klipp & Stil Frisør
        new("22222222-2222-2222-2222-222222222222"), // Fjord Bygg AS
        new("33333333-3333-3333-3333-333333333333"), // Nordlys Massasje
    ];

    // Safe to run on every start: does nothing once they are gone. Returns how many businesses were removed.
    public static async Task<int> RemoveAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var businesses = await dbContext.Businesses
            .Where(b => BusinessIds.Contains(b.Id))
            .ToListAsync(cancellationToken);
        if (businesses.Count == 0)
        {
            return 0;
        }

        dbContext.OpeningHours.RemoveRange(
            await dbContext.OpeningHours.Where(h => BusinessIds.Contains(h.BusinessId)).ToListAsync(cancellationToken));
        dbContext.BookingInvites.RemoveRange(
            await dbContext.BookingInvites.Where(i => BusinessIds.Contains(i.BusinessId)).ToListAsync(cancellationToken));
        dbContext.Employees.RemoveRange(
            await dbContext.Employees.Where(e => BusinessIds.Contains(e.BusinessId)).ToListAsync(cancellationToken));
        dbContext.Services.RemoveRange(
            await dbContext.Services.Where(s => BusinessIds.Contains(s.BusinessId)).ToListAsync(cancellationToken));
        dbContext.Businesses.RemoveRange(businesses);
        await dbContext.SaveChangesAsync(cancellationToken);
        return businesses.Count;
    }

    // BESTI's own example pages for businesses: one per kind of business we talk to (salon, car, cleaning, PT, dog
    // groomer, tattoo, driving school, photographer, craftsman, gardener, courses, vet), with services, staff, opening hours and free times. Not in the search or the sitemap, and every
    // booking, group invite and waitlist is refused there
    public const string ShowcaseSlug = "besti-demo-studio";

    public const string NoBookingMessage =
        "Dette er BESTIs eksempelside, så her kan du ikke bestille. Vil du ha en slik side selv? Registrer bedriften gratis.";

    public static Task<bool> IsDemoAsync(AppDbContext dbContext, Guid businessId,
        CancellationToken cancellationToken = default) =>
        dbContext.Businesses.AnyAsync(b => b.Id == businessId && b.IsDemo, cancellationToken);

    // One example page. ImagePrefix = the start of its file names in DemoImages ("" for the salon, made first)
    private sealed record Showcase(
        string Slug,
        string Name,
        // Not real org numbers (the sign-up checks real ones in Brønnøysund, so nobody can take them)
        string OrgNumber,
        BusinessCategory Category,
        string Description,
        string PostalCode,
        string City,
        int? LoyaltyVisits,
        string? LoyaltyReward,
        Service[] Services,
        (string Name, string LastName)[] Employees,
        OpeningHours[] Hours,
        string ImagePrefix,
        int Photos);

    private const string Example = "Dette er BESTIs eksempelside. Slik kan siden til bedriften din se ut: ";

    private static Showcase[] Showcases() =>
    [
        new(ShowcaseSlug, "BESTI Demo Studio", "000000000", BusinessCategory.Frisor,
            Example + "tjenester, priser, ansatte, åpningstider og ledige tider, alt på ett sted. Her kan du ikke bestille.",
            "0150", "Oslo", 10, "Gratis vask og føn",
            [
                NewService("Dameklipp", "Klipp, vask og styling", 60, 690m),
                NewService("Herreklipp", "Klipp og vask", 30, 450m),
                NewService("Barneklipp", "For barn under 12 år", 30, 350m),
                NewService("Farge og klipp", "Hel farge, klipp og styling", 120, 1490m),
                NewService("Vask og føn", "Vask, føn og enkel styling", 30, 390m),
            ],
            [("Sara", "Berg"), ("Jonas", "Lie"), ("Mia", "Hansen")],
            // Monday to Friday 09–17 (Thursday until 19) with a lunch break, Saturday 10–15
            [
                ..Weekdays(new TimeOnly(9, 0), new TimeOnly(17, 0), new TimeOnly(19, 0), lunch: true),
                Day(DayOfWeek.Saturday, new TimeOnly(10, 0), new TimeOnly(15, 0)),
            ],
            "", 6),

        new("besti-demo-bil", "BESTI Demo Bil & Dekk", "000000001", BusinessCategory.Dekkskift,
            Example + "dekkskift, EU-kontroll, service og bilvask med faste priser, og kundene velger selv en ledig tid. " +
            "Her kan du ikke bestille.",
            "7010", "Trondheim", 5, "Gratis utvendig vask",
            [
                NewService("Dekkskift", "Skift av fire hjul, med kontroll av mønster og lufttrykk", 30, 599m),
                NewService("Dekkskift med dekkhotell", "Skift, vask og lagring av hjulene til neste sesong", 30, 1490m),
                NewService("EU-kontroll", "Periodisk kjøretøykontroll. Ta med vognkortet", 60, 990m),
                NewService("Service", "Oljeskift, filtre og sjekk etter serviceheftet", 120, 2990m),
                NewService("Utvendig bilvask", "Håndvask, felger og tørk", 45, 449m),
                NewService("Innvendig og utvendig vask", "Støvsuging, vinduer, dashbord og håndvask", 120, 1290m),
            ],
            [("Ahmed", "Rustad"), ("Line", "Moen")],
            // Monday to Friday 07:30–16:30 (Thursday until 18), Saturday 10–14
            [
                ..Weekdays(new TimeOnly(7, 30), new TimeOnly(16, 30), new TimeOnly(18, 0), lunch: false),
                Day(DayOfWeek.Saturday, new TimeOnly(10, 0), new TimeOnly(14, 0)),
            ],
            "bil-", 6),

        new("besti-demo-renhold", "BESTI Demo Renhold", "000000002", BusinessCategory.Rengjoring,
            Example + "hjemmevask, flyttevask og vindusvask med klare priser, og kundene bestiller selv. Her kan du ikke bestille.",
            "5003", "Bergen", null, null,
            [
                NewService("Gratis befaring", "Vi ser på jobben og gir en fast pris. Helt uforpliktende", 30, 0m, atCustomer: true),
                NewService("Hjemmevask", "Pris per time for én renholder. Vi tar med utstyr og midler", 120, 590m,
                    PriceType.PerTime, atCustomer: true),
                NewService("Storrengjøring", "Grundig vask av hele boligen, også skap og lister", 240, 590m,
                    PriceType.PerTime, atCustomer: true),
                NewService("Flyttevask, 2-roms", "Med garanti: vi kommer tilbake gratis hvis noe ikke blir godkjent",
                    300, 4900m, atCustomer: true),
                NewService("Vindusvask", "Innvendig og utvendig, opptil 10 vinduer", 90, 1290m, atCustomer: true),
            ],
            [("Ewa", "Nowak"), ("Tobias", "Strand"), ("Hanna", "Lund")],
            // Monday to Friday 08–16, Saturday 09–14
            [
                ..Weekdays(new TimeOnly(8, 0), new TimeOnly(16, 0), new TimeOnly(16, 0), lunch: false),
                Day(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(14, 0)),
            ],
            "renhold-", 6),

        new("besti-demo-pt", "BESTI Demo PT", "000000003", BusinessCategory.PersonligTrener,
            Example + "PT-timer, prøvetime og kostholdsveiledning, og kundene booker neste økt selv. Her kan du ikke bestille.",
            "4006", "Stavanger", 10, "Én gratis PT-time",
            [
                NewService("Prøvetime", "Bli kjent, kort test og en plan for de neste ukene", 45, 0m),
                NewService("PT-time 60 min", "Trening én til én med program tilpasset deg", 60, 790m),
                NewService("PT for to", "Tren sammen med en venn, prisen gjelder for dere begge", 60, 990m),
                NewService("Kostholdsveiledning", "Gjennomgang av kosten din og en enkel ukeplan", 45, 690m),
            ],
            [("Marius", "Dahl"), ("Ida", "Kristiansen")],
            // Monday to Friday 06–20, Saturday 09–14 (early and late for those who work)
            [
                ..Weekdays(new TimeOnly(6, 0), new TimeOnly(20, 0), new TimeOnly(20, 0), lunch: false),
                Day(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(14, 0)),
            ],
            "pt-", 6),

        new("besti-demo-hund", "BESTI Demo Hundesalong", "000000004", BusinessCategory.Hundefrisor,
            Example + "klipp, bad og kloklipp etter hundens størrelse, og kundene velger selv en ledig tid. " +
            "Her kan du ikke bestille.",
            "0150", "Oslo", 8, "Gratis kloklipp",
            [
                NewService("Klipp, liten hund", "Under 10 kg. Bad, føn, klipp og kloklipp", 90, 850m),
                NewService("Klipp, stor hund", "Over 10 kg. Bad, føn, klipp og kloklipp", 150, 1350m),
                NewService("Bad og føn", "Bad, balsam, føn og børsting", 60, 590m),
                NewService("Kloklipp", "Rask kloklipp, uten bad", 15, 199m),
            ],
            [("Nora", "Bakke"), ("Emil", "Sund")],
            // Tuesday to Saturday: the salon is closed on Mondays
            [
                Day(DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(17, 0)),
                Day(DayOfWeek.Wednesday, new TimeOnly(9, 0), new TimeOnly(17, 0)),
                Day(DayOfWeek.Thursday, new TimeOnly(9, 0), new TimeOnly(19, 0)),
                Day(DayOfWeek.Friday, new TimeOnly(9, 0), new TimeOnly(17, 0)),
                Day(DayOfWeek.Saturday, new TimeOnly(10, 0), new TimeOnly(15, 0)),
            ],
            "hund-", 6),

        new("besti-demo-tatovering", "BESTI Demo Tattoo Studio", "000000005", BusinessCategory.Tatovering,
            Example + "gratis konsultasjon, tatoveringer etter størrelse og piercing, og kundene booker selv en ledig " +
            "tid. Her kan du ikke bestille.",
            "0150", "Oslo", null, null,
            [
                NewService("Konsultasjon", "Vi ser på ideen din, plassering og størrelse, og gir en pris", 30, 0m),
                NewService("Liten tatovering", "Fra 1 500 kr. Enkle motiver opptil ca. 5 cm, ferdig på én time", 60,
                    1500m),
                NewService("Halvdagssesjon", "Tre timer for større motiver eller fortsettelse av et prosjekt", 180,
                    4500m),
                NewService("Heldagssesjon", "Seks timer med pauser, for sleeves og store motiver", 360, 8000m),
                NewService("Piercing ørebrusk", "Helix eller tragus, inkludert smykke i titan", 30, 690m),
            ],
            [("Mikkel", "Strøm"), ("Aisha", "Rahman")],
            // Tuesday to Saturday 11–19: the studio is closed on Mondays
            [
                Day(DayOfWeek.Tuesday, new TimeOnly(11, 0), new TimeOnly(19, 0)),
                Day(DayOfWeek.Wednesday, new TimeOnly(11, 0), new TimeOnly(19, 0)),
                Day(DayOfWeek.Thursday, new TimeOnly(11, 0), new TimeOnly(19, 0)),
                Day(DayOfWeek.Friday, new TimeOnly(11, 0), new TimeOnly(19, 0)),
                Day(DayOfWeek.Saturday, new TimeOnly(11, 0), new TimeOnly(17, 0)),
            ],
            "tatovering-", 6),

        new("besti-demo-trafikkskole", "BESTI Demo Trafikkskole", "000000006", BusinessCategory.Trafikkskole,
            Example + "kjøretimer, veiledningstime, glattkjøring og lån av bil til oppkjøring, og elevene booker neste " +
            "time selv. Her kan du ikke bestille.",
            "5003", "Bergen", null, null,
            [
                NewService("Kjøretime 45 min", "Én kjøretime med lærer i skolebil, henting etter avtale", 45, 790m),
                NewService("Dobbeltime 90 min", "To kjøretimer etter hverandre, fint før lengre turer", 90, 1490m),
                NewService("Veiledningstime", "Eleven og den som øvelseskjører, sammen med lærer", 90, 1290m),
                NewService("Sikkerhetskurs på glatt føre", "Glattkjøring på bane, del av trinn 4", 240, 3900m),
                NewService("Lån av bil til oppkjøring", "Oppvarmingstime og skolebil til førerprøven", 90, 2490m),
            ],
            [("Kristian", "Haugen"), ("Sara", "Ali"), ("Ole", "Myhre")],
            // Monday to Friday 08–20 (lessons after school and work), Saturday 09–15
            [
                ..Weekdays(new TimeOnly(8, 0), new TimeOnly(20, 0), new TimeOnly(20, 0), lunch: false),
                Day(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(15, 0)),
            ],
            "trafikkskole-", 6),

        new("besti-demo-fotograf", "BESTI Demo Fotograf", "000000007", BusinessCategory.Fotograf,
            Example + "portrett, familie, nyfødt og bryllup med faste priser, og kundene velger selv en ledig tid. " +
            "Her kan du ikke bestille.",
            "4611", "Kristiansand", null, null,
            [
                NewService("Portrett / CV-bilde", "Tre ferdig redigerte bilder, klare til CV og LinkedIn", 30, 990m),
                NewService("Familiefotografering", "I studio eller ute. 10 redigerte bilder i høy oppløsning", 60,
                    2490m),
                NewService("Nyfødtfotografering", "Rolig økt i studio med god tid. 15 redigerte bilder", 120, 3490m),
                NewService("Julefotografering mini", "Kort økt med julekulisse. 5 redigerte bilder", 20, 890m),
                NewService("Bryllup", "Uforpliktende samtale om dagen deres og hva dere ønsker", 60, 0m,
                    PriceType.EtterAvtale),
            ],
            [("Linnea", "Vik")],
            // Monday to Friday 10–18, Saturday 10–16
            [
                ..Weekdays(new TimeOnly(10, 0), new TimeOnly(18, 0), new TimeOnly(18, 0), lunch: false),
                Day(DayOfWeek.Saturday, new TimeOnly(10, 0), new TimeOnly(16, 0)),
            ],
            "fotograf-", 6),

        new("besti-demo-handverk", "BESTI Demo Håndverk", "000000008", BusinessCategory.Bygg,
            Example + "gratis befaring, småjobber per time, maling og oppussing, og kundene booker selv en tid " +
            "som passer. Her kan du ikke bestille.",
            "3015", "Drammen", null, null,
            [
                NewService("Gratis befaring", "Vi kommer hjem til deg, ser på jobben og gir et fast pristilbud", 45,
                    0m, atCustomer: true),
                NewService("Småjobber", "Montering, lister, dører og små reparasjoner. Pris per time", 60, 750m,
                    PriceType.PerTime, atCustomer: true),
                NewService("Maling innvendig", "Vegger og tak, inkludert sparkling og maling. Pris per m²", 240,
                    120m, PriceType.PerKvadratmeter, atCustomer: true),
                NewService("Bad og oppussing", "Totalrenovering av bad og rom. Fast pris etter befaring", 60, 0m,
                    PriceType.EtterAvtale, atCustomer: true),
                NewService("Terrasse og platting", "Ny terrasse eller utbedring av den gamle. Pris etter befaring",
                    60, 0m, PriceType.EtterAvtale, atCustomer: true),
            ],
            [("Thomas", "Eriksen"), ("Jakub", "Kowalski"), ("Martin", "Holm")],
            // Monday to Friday 07–16
            [..Weekdays(new TimeOnly(7, 0), new TimeOnly(16, 0), new TimeOnly(16, 0), lunch: false)],
            "handverk-", 6),

        new("besti-demo-gartner", "BESTI Demo Gartner", "000000009", BusinessCategory.Hage,
            Example + "befaring, plenklipp, hekk, beskjæring og vårrydding, og kundene booker selv en tid. " +
            "Her kan du ikke bestille.",
            "1383", "Asker", 10, "Gratis plenklipp",
            [
                NewService("Gratis befaring hage", "Vi ser på hagen sammen med deg og gir et pristilbud", 30, 0m, atCustomer: true),
                NewService("Plenklipp", "Klipp, kantklipp og oppsamling av gress. Pris per time", 60, 650m,
                    PriceType.PerTime, atCustomer: true),
                NewService("Hekkklipp", "Pris etter lengde og høyde, avfallet tar vi med oss", 120, 0m,
                    PriceType.EtterAvtale, atCustomer: true),
                NewService("Beskjæring av trær", "Frukttrær og prydtrær, riktig tid på året. Pris per time", 120,
                    750m, PriceType.PerTime, atCustomer: true),
                NewService("Vårrydding", "Raking, beskjæring av busker og bortkjøring av hageavfall, opptil 3 timer",
                    180, 2990m, atCustomer: true),
            ],
            [("Ingrid", "Solberg"), ("Petter", "Aas")],
            // Monday to Friday 07:30–17, Saturday 09–14
            [
                ..Weekdays(new TimeOnly(7, 30), new TimeOnly(17, 0), new TimeOnly(17, 0), lunch: false),
                Day(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(14, 0)),
            ],
            "gartner-", 6),

        new("besti-demo-kurs", "BESTI Demo Kurs", "000000010", BusinessCategory.Undervisning,
            Example + "kurs med faste datoer og et fast antall plasser, og privattimer. Deltakerne melder seg på " +
            "selv og ser hvor mange plasser som er igjen. Her kan du ikke bestille.",
            "9008", "Tromsø", null, null,
            [
                NewService("Privattime / veiledning", "En-til-en hjelp med Excel, PC eller norsk, tilpasset deg",
                    60, 790m),
                NewService("Bedriftskurs (på forespørsel)", "Kurs for ansatte hos dere, innhold og pris etter avtale",
                    60, 0m, PriceType.EtterAvtale),
            ],
            [("Jonas", "Berg"), ("Maria", "Solheim")],
            // Monday to Friday 09–21 (evening courses)
            [..Weekdays(new TimeOnly(9, 0), new TimeOnly(21, 0), new TimeOnly(21, 0), lunch: false)],
            "kurs-", 6),

        new("besti-demo-dyrlege", "BESTI Demo Dyreklinikk", "000000011", BusinessCategory.Dyrlege,
            Example + "konsultasjon, vaksinering, helsesjekk og hjemmebesøk med klare priser, og dyreeierne " +
            "booker selv en ledig tid, også til hjemmebesøk med adresse. Her kan du ikke bestille.",
            "2317", "Hamar", null, null,
            [
                NewService("Konsultasjon", "Undersøkelse og samtale om det du lurer på, hund eller katt", 30, 690m),
                NewService("Vaksinering hund", "Årlig vaksine med kort helsesjekk og oppdatert vaksinekort", 20, 790m),
                NewService("Vaksinering katt", "Vaksine med kort helsesjekk og oppdatert vaksinekort", 20, 690m),
                NewService("Valpekontroll", "Første besøk: helsesjekk, ormekur og råd om fôr og stell", 30, 890m),
                NewService("Kloklipp", "Rask kloklipp for hund, katt eller kanin", 15, 250m),
                NewService("Hjemmebesøk", "Dyrlegen kommer hjem til deg, fint for engstelige eller eldre dyr. Tillegg for behandling",
                    60, 1490m, atCustomer: true),
            ],
            [("Silje", "Nygård"), ("Henrik", "Berge")],
            // Monday to Friday 08–16 (Thursday until 19), Saturday 10–14
            [
                ..Weekdays(new TimeOnly(8, 0), new TimeOnly(16, 0), new TimeOnly(19, 0), lunch: false),
                Day(DayOfWeek.Saturday, new TimeOnly(10, 0), new TimeOnly(14, 0)),
            ],
            "dyrlege-", 6),
    ];

    // Safe to run on every start: creates each example page that is missing (by its address) and never changes one
    // after that. Returns how many were created now
    public static async Task<int> EnsureShowcaseAsync(AppDbContext dbContext, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var showcases = Showcases();
        var slugs = showcases.Select(s => s.Slug).ToArray();
        var orgNumbers = showcases.Select(s => s.OrgNumber).ToArray();
        var existing = await dbContext.Businesses
            .Where(b => slugs.Contains(b.Slug) || orgNumbers.Contains(b.OrgNumber))
            .Select(b => new { b.Slug, b.OrgNumber })
            .ToListAsync(cancellationToken);

        var created = 0;
        foreach (var showcase in showcases)
        {
            if (existing.Any(b => b.Slug == showcase.Slug || b.OrgNumber == showcase.OrgNumber))
            {
                continue;
            }

            var business = new Business
            {
                Id = Guid.NewGuid(),
                Name = showcase.Name,
                Slug = showcase.Slug,
                OrgNumber = showcase.OrgNumber,
                Category = showcase.Category,
                Description = showcase.Description,
                PhoneNumber = "+4700000000",
                Address = "Eksempelgata 1",
                PostalCode = showcase.PostalCode,
                City = showcase.City,
                IsDemo = true,
                ApprovedUtc = nowUtc,
                CreatedUtc = nowUtc,
                AutoConfirm = true,
                FreeCancelHours = 24,
                WeeklyReportOff = true,
                LoyaltyVisits = showcase.LoyaltyVisits,
                LoyaltyReward = showcase.LoyaltyReward,
                LoyaltyStartUtc = showcase.LoyaltyVisits is null ? null : nowUtc,
            };
            business.Services.AddRange(showcase.Services);
            business.Employees.AddRange(showcase.Employees.Select(e =>
                new Employee { Id = Guid.NewGuid(), Name = e.Name, LastName = e.LastName }));
            business.OpeningHours.AddRange(showcase.Hours);
            dbContext.Businesses.Add(business);
            created++;
        }

        if (created > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return created;
    }

    // Kurs on the example pages: a course service with places and coming dates, so businesses see how it looks.
    // Every N weeks on a weekday, held by one employee; days = days in a row with the same hours
    private sealed record DemoCourse(
        string Slug, string ServiceName, string Description, decimal Price, int Places,
        string EmployeeName, DayOfWeek Weekday, TimeOnly From, TimeOnly To, int Days, int EveryWeeks);

    private static DemoCourse[] Courses() =>
    [
        new("besti-demo-hund", "Valpekurs (helg)",
            "For valper 10–20 uker: kontakt, innkalling og å gå fint i bånd. Lørdag og søndag, maks 8 hunder",
            1890m, 8, "Emil", DayOfWeek.Saturday, new TimeOnly(10, 0), new TimeOnly(13, 0), 2, 2),
        new("besti-demo-pt", "Gruppetrening",
            "Styrke og kondisjon i liten gruppe med PT. Passer for alle nivåer, maks 8 deltakere",
            249m, 8, "Ida", DayOfWeek.Tuesday, new TimeOnly(18, 0), new TimeOnly(19, 0), 1, 1),
        new("besti-demo-trafikkskole", "Trafikalt grunnkurs (kveld)",
            "Obligatorisk kurs før øvelseskjøring, med førstehjelp og mørkekjøring-teori. Fire kvelder på rad",
            2900m, 16, "Sara", DayOfWeek.Monday, new TimeOnly(18, 0), new TimeOnly(21, 0), 4, 4),
        new("besti-demo-trafikkskole", "Sikkerhetskurs på glatt føre",
            "Glattkjøring på bane, del av trinn 4. Maks 6 elever per kurs",
            3900m, 6, "Ole", DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(13, 0), 1, 2),
        new("besti-demo-kurs", "Excel for nybegynnere",
            "Formler, tabeller og enkle diagrammer. To dager med egen PC, maks 12 deltakere",
            2490m, 12, "Jonas", DayOfWeek.Wednesday, new TimeOnly(9, 0), new TimeOnly(15, 0), 2, 2),
        new("besti-demo-kurs", "AI-verktøy for småbedrifter",
            "Lær å bruke KI til tekster, e-post og planlegging i hverdagen. Ett kveldskurs, maks 15 deltakere",
            990m, 15, "Maria", DayOfWeek.Thursday, new TimeOnly(18, 0), new TimeOnly(21, 0), 1, 2),
        new("besti-demo-kurs", "Norsk for jobb (B1)",
            "Muntlig norsk for arbeidslivet: møter, telefon og e-post. Hver mandag kveld, maks 10 deltakere",
            450m, 10, "Maria", DayOfWeek.Monday, new TimeOnly(18, 0), new TimeOnly(20, 0), 1, 1),
    ];

    // How far ahead the example courses have dates (the daily job keeps adding new ones)
    private const int CourseWeeksAhead = 8;

    // Adds the course services to the example pages (also to pages made before courses existed) and keeps
    // their dates in the future. Runs at start and once a day. Returns how many course dates were added
    public static async Task<int> EnsureCoursesAsync(AppDbContext dbContext, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var slugs = Courses().Select(c => c.Slug).Distinct().ToArray();
        var businesses = await dbContext.Businesses
            .Where(b => b.IsDemo && slugs.Contains(b.Slug))
            .Include(b => b.Services)
            .Include(b => b.Employees)
            .ToListAsync(cancellationToken);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, SlotCalculator.Oslo));
        var added = 0;
        foreach (var course in Courses())
        {
            var business = businesses.FirstOrDefault(b => b.Slug == course.Slug);
            var employee = business?.Employees.FirstOrDefault(e => !e.IsDeleted && e.Name == course.EmployeeName);
            if (business is null || employee is null)
            {
                continue;
            }

            var service = business.Services.FirstOrDefault(s => !s.IsDeleted && s.Name == course.ServiceName);
            if (service is null)
            {
                service = NewService(course.ServiceName, course.Description,
                    (int)(course.To - course.From).TotalMinutes, course.Price);
                service.BusinessId = business.Id;
                dbContext.Services.Add(service);
            }

            service.MaxParticipants = course.Places;
            service.Description = course.Description;

            var existing = await dbContext.CourseDates
                .Where(c => c.ServiceId == service.Id && c.StartUtc > nowUtc)
                .Select(c => c.StartUtc)
                .ToListAsync(cancellationToken);
            for (var day = today.AddDays(3); day <= today.AddDays(CourseWeeksAhead * 7); day = day.AddDays(1))
            {
                if (day.DayOfWeek != course.Weekday || day.DayNumber / 7 % course.EveryWeeks != 0
                    || IsChristmas(day) || IsChristmas(day.AddDays(course.Days - 1)))
                {
                    continue;
                }

                var startUtc = SlotCalculator.ToUtc(day, course.From);
                if (existing.Contains(startUtc))
                {
                    continue;
                }

                dbContext.CourseDates.Add(new CourseDate
                {
                    Id = Guid.NewGuid(),
                    ServiceId = service.Id,
                    EmployeeId = employee.Id,
                    StartUtc = startUtc,
                    EndUtc = SlotCalculator.ToUtc(day.AddDays(course.Days - 1), course.To),
                    Days = course.Days,
                    CreatedUtc = nowUtc
                });
                added++;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return added;
    }

    // The logo and gallery photos of the example pages, saved like a business's own uploads. Only for a page that has
    // none yet, so it also fills a page that was made before its photos existed. Returns how many were added
    public static async Task<int> EnsureShowcaseImagesAsync(AppDbContext dbContext, IBusinessImageService images,
        CancellationToken cancellationToken = default)
    {
        var assembly = typeof(DemoData).Assembly;
        var added = 0;
        foreach (var showcase in Showcases())
        {
            var id = await dbContext.Businesses.Where(b => b.IsDemo && b.Slug == showcase.Slug)
                .Select(b => (Guid?)b.Id).FirstOrDefaultAsync(cancellationToken);
            if (id is not Guid businessId
                || await dbContext.BusinessImages.AnyAsync(i => i.BusinessId == businessId, cancellationToken))
            {
                continue;
            }

            // The first gallery photo is the big cover picture at the top of the page
            var names = new[] { "logo.png" }
                .Concat(Enumerable.Range(1, showcase.Photos).Select(n => $"galleri-{n}.jpg"));
            foreach (var name in names)
            {
                await using var stream = assembly.GetManifestResourceStream($"DemoImages/{showcase.ImagePrefix}{name}");
                if (stream is null)
                {
                    continue;
                }

                var error = name == "logo.png"
                    ? await images.SetLogoAsync(businessId, stream, stream.Length, cancellationToken)
                    : await images.AddGalleryImageAsync(businessId, stream, stream.Length, cancellationToken);
                if (error is null)
                {
                    added++;
                }
            }
        }

        return added;
    }

    // No example courses in the Christmas holidays (24 December – 1 January), like a real course provider
    private static bool IsChristmas(DateOnly day) =>
        day is { Month: 12, Day: >= 24 } or { Month: 1, Day: 1 };

    private static IEnumerable<OpeningHours> Weekdays(TimeOnly opens, TimeOnly closes, TimeOnly thursdayCloses,
        bool lunch) =>
        new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday }
            .Select(day => new OpeningHours
            {
                Id = Guid.NewGuid(),
                DayOfWeek = day,
                OpensAt = opens,
                ClosesAt = day == DayOfWeek.Thursday ? thursdayCloses : closes,
                BreakStart = lunch ? new TimeOnly(12, 0) : null,
                BreakEnd = lunch ? new TimeOnly(12, 30) : null,
            });

    private static OpeningHours Day(DayOfWeek day, TimeOnly opens, TimeOnly closes) => new()
    {
        Id = Guid.NewGuid(), DayOfWeek = day, OpensAt = opens, ClosesAt = closes,
    };

    private static Service NewService(string name, string description, int minutes, decimal price,
        PriceType priceType = PriceType.FastPris, bool atCustomer = false) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Description = description,
        DurationMinutes = minutes,
        PriceType = priceType,
        AtCustomer = atCustomer,
        PriceNok = price,
    };
}