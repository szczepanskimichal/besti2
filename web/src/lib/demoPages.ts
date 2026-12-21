// BESTI's example pages, one per kind of business (made on the server by DemoData.cs, same addresses).
// Shown on /for-bedrifter so a car workshop sees a car workshop, not a hair salon
export const DEMO_PAGES: { slug: string; label: string }[] = [
    { slug: "besti-demo-studio", label: "Frisør" },
    { slug: "besti-demo-bil", label: "Bil og dekk" },
    { slug: "besti-demo-renhold", label: "Renhold" },
    { slug: "besti-demo-pt", label: "PT" },
    { slug: "besti-demo-hund", label: "Hundefrisør" },
    { slug: "besti-demo-tatovering", label: "Tatovering" },
    { slug: "besti-demo-trafikkskole", label: "Trafikkskole" },
    { slug: "besti-demo-fotograf", label: "Fotograf" },
    { slug: "besti-demo-handverk", label: "Håndverker" },
    { slug: "besti-demo-gartner", label: "Gartner" },
    { slug: "besti-demo-kurs", label: "Kurs" },
    { slug: "besti-demo-dyrlege", label: "Dyrlege" },
];

export type ExampleReview = { name: string; stars: number; comment: string; reply: string | null };

// An example page has no real customers, so it shows how reviews look, each one marked "Eksempel"
const EXAMPLE_REVIEWS: Record<string, ExampleReview[]> = {
    "besti-demo-studio": [
        { name: "Kari", stars: 5, comment: "Superfornøyd med ny farge! Sara tok seg god tid og forklarte alt underveis.",
          reply: "Tusen takk, Kari! Velkommen tilbake." },
        { name: "Ole", stars: 5, comment: "Rask og fin herreklipp. Bestilte på to minutter i lunsjpausen.", reply: null },
        { name: "Ingrid", stars: 4, comment: "Hyggelig stemning og flinke folk. Litt vanskelig å finne parkering.", reply: null },
    ],
    "besti-demo-bil": [
        { name: "Per", stars: 5, comment: "Bestilte dekkskift kvelden før og var ferdig på en halvtime. Slapp å ringe.",
          reply: "Takk, Per! Vi ses til våren." },
        { name: "Anita", stars: 5, comment: "Fikk påminnelse om EU-kontrollen dagen før. Greit og ryddig.", reply: null },
        { name: "Jon", stars: 4, comment: "Fin vask innvendig. Litt kø ved innleveringen, men god service.", reply: null },
    ],
    "besti-demo-renhold": [
        { name: "Maria", stars: 5, comment: "Flyttevasken ble godkjent med en gang. Fast pris, ingen overraskelser.",
          reply: "Så fint å høre, Maria! Lykke til i den nye leiligheten." },
        { name: "Lars", stars: 5, comment: "Bestiller hjemmevask annenhver uke rett på nettet. Alltid presise.", reply: null },
        { name: "Sofie", stars: 4, comment: "Skinnende vinduer! Kom litt sent, men sa fra på forhånd.", reply: null },
    ],
    "besti-demo-pt": [
        { name: "Thomas", stars: 5, comment: "Prøvetimen var gratis og veldig nyttig. Nå booker jeg neste økt selv.",
          reply: "Takk, Thomas! Sterk innsats i dag." },
        { name: "Camilla", stars: 5, comment: "Elsker at jeg kan ta PT kl. 06 før jobb og booke på mobilen.", reply: null },
        { name: "Henrik", stars: 4, comment: "Gode øvelser og tydelig plan. Skulle gjerne hatt flere kveldstimer.", reply: null },
    ],
    "besti-demo-hund": [
        { name: "Eva", stars: 5, comment: "Bella kom hjem nyklippet og glad. Rolige og snille med engstelige hunder.",
          reply: "Takk, Eva! Hils Bella fra oss." },
        { name: "Mats", stars: 5, comment: "Rask kloklipp mellom to møter. Bestilte på to minutter.", reply: null },
        { name: "Silje", stars: 4, comment: "Fint resultat på puddelen. Litt lang ventetid på ledige lørdager.", reply: null },
    ],
    "besti-demo-tatovering": [
        { name: "Jonas", stars: 5, comment: "Gratis konsultasjon først, så booket jeg sesjonen selv. Linjene ble perfekte.",
          reply: "Takk, Jonas! Husk å smøre den godt de neste ukene." },
        { name: "Emilie", stars: 5, comment: "Rent og rolig studio. Piercingen grodde uten problemer.", reply: null },
        { name: "Andreas", stars: 4, comment: "Flott arbeid på armen. Måtte vente litt på en ledig heldag.", reply: null },
    ],
    "besti-demo-trafikkskole": [
        { name: "Nora", stars: 5, comment: "Booket kjøretimer selv mellom skole og trening. Bestod på første forsøk!",
          reply: "Gratulerer, Nora! God tur på veien." },
        { name: "Elias", stars: 5, comment: "Glattkjøringen var lærerik og morsom. Kristian forklarer veldig godt.", reply: null },
        { name: "Hilde", stars: 4, comment: "Fin veiledningstime for oss som øvelseskjører. Litt kort varsel på bytte av lærer.",
          reply: null },
    ],
    "besti-demo-fotograf": [
        { name: "Marte", stars: 5, comment: "Nydelige nyfødtbilder, og Linnea hadde all verdens tålmodighet.",
          reply: "Tusen takk, Marte! Det var en fryd å fotografere lille Ella." },
        { name: "Kim", stars: 5, comment: "Trengte nytt CV-bilde i en fart. Booket på kvelden og fikk bildene dagen etter.",
          reply: null },
        { name: "Familien Berg", stars: 4, comment: "Fine familiebilder ute. Litt kaldt, men verdt det.", reply: null },
    ],
    "besti-demo-handverk": [
        { name: "Knut", stars: 5, comment: "Booket befaring på nett, fikk fast pris dagen etter. Badet ble ferdig til avtalt tid.",
          reply: "Takk, Knut! Kos dere med det nye badet." },
        { name: "Lene", stars: 5, comment: "Endelig en håndverker man kan bestille som en frisørtime. Ryddig og presis.",
          reply: null },
        { name: "Geir", stars: 4, comment: "Fint malt stue. Én dag forsinket på grunn av sparkelen, men de sa fra.", reply: null },
    ],
    "besti-demo-gartner": [
        { name: "Randi", stars: 5, comment: "Vårryddingen gjorde hagen som ny. Alt avfall ble kjørt bort.",
          reply: "Tusen takk, Randi! Vi ses til hekkklippen i juni." },
        { name: "Håkon", stars: 5, comment: "Fast plenklipp annenhver uke, booket rett på mobilen.", reply: null },
        { name: "Tone", stars: 4, comment: "Pent beskåret epletre. Ville gjerne hatt time litt tidligere på våren.", reply: null },
    ],
    "besti-demo-kurs": [
        { name: "Elin", stars: 5, comment: "Excel-kurset var akkurat passe nivå. Meldte meg på på nettet og så hvor mange plasser som var igjen.",
          reply: "Tusen takk, Elin! Lykke til med regnearkene." },
        { name: "Ahmed", stars: 5, comment: "Norsk for jobb hver mandag har hjulpet meg mye i møtene på jobben.", reply: null },
        { name: "Siv", stars: 4, comment: "Nyttig kveld om KI-verktøy. Skulle gjerne hatt litt mer tid til å prøve selv.", reply: null },
    ],
    "besti-demo-dyrlege": [
        { name: "Marte", stars: 5, comment: "Bestilte vaksine til katten søndag kveld, slapp å ringe på mandag. Rolig og trygg time.",
          reply: "Tusen takk, Marte! Hils Pusen." },
        { name: "Geir", stars: 5, comment: "Hjemmebesøk til en gammel hund som hater bilen. Skrev adressen da jeg bestilte, enkelt.", reply: null },
        { name: "Lene", stars: 4, comment: "Grundig valpekontroll og gode råd. Fikk påminnelse dagen før.", reply: null },
    ],
};

export function exampleReviewsFor(slug: string): ExampleReview[] {
    return EXAMPLE_REVIEWS[slug] ?? EXAMPLE_REVIEWS["besti-demo-studio"];
}
