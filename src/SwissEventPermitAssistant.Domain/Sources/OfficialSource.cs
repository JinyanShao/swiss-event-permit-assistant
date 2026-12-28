namespace SwissEventPermitAssistant.Domain.Sources;

public sealed record OfficialSource(
    string Id,
    string Authority,
    string Title,
    Uri Url,
    DateOnly CheckedDate,
    string Confidence,
    string? Notes = null);

public static class OfficialSources
{
    public static readonly IReadOnlyDictionary<string, OfficialSource> All =
        new Dictionary<string, OfficialSource>
        {
            ["SRC-VDF-ENTRY"] = new(
                "SRC-VDF-ENTRY",
                "Ville de Fribourg",
                "Organiser une manifestation",
                new Uri("https://www.ville-fribourg.ch/organiser-manifestation"),
                new DateOnly(2026, 12, 27),
                "High",
                "Links to Conditions générales v8.1 (2026-12) and Police locale form. States 30 days for material rental, while Conditions générales §11.3 states 4 weeks."),
            ["SRC-VDF-LT200"] = new(
                "SRC-VDF-LT200",
                "Ville de Fribourg",
                "Conditions générales pour les manifestations - moins de 200 personnes (v8.1 du 30.09.2026)",
                new Uri("https://www.ville-fribourg.ch/sites/default/files/2026-12/Conditions_generales_pour_manifestations.pdf"),
                new DateOnly(2026, 12, 27),
                "High",
                "Version 8.1 du 30.09.2026 (§2: min. 20 jours ouvrables). Published on /organiser-manifestation; /form/po-manifestation still links to v8 (2026-09)."),
            ["SRC-VDF-200-1000"] = new(
                "SRC-VDF-200-1000",
                "Ville de Fribourg",
                "Conditions générales pour les manifestations - de 200 à 1000 personnes (v8.1 du 30.09.2026)",
                new Uri("https://www.ville-fribourg.ch/sites/default/files/2026-12/Conditions_generales_pour_manifestations.pdf"),
                new DateOnly(2026, 12, 27),
                "High",
                "Version 8.1 du 30.09.2026 (§2: min. 30 jours ouvrables). Published on /organiser-manifestation; /form/po-manifestation still links to v8 (2026-09)."),
            ["SRC-VDF-GT1000"] = new(
                "SRC-VDF-GT1000",
                "Ville de Fribourg",
                "Conditions générales pour les manifestations - plus de 1000 personnes (v8.1 du 30.09.2026)",
                new Uri("https://www.ville-fribourg.ch/sites/default/files/2026-12/Conditions_generales_pour_manifestations.pdf"),
                new DateOnly(2026, 12, 27),
                "High",
                "Version 8.1 du 30.09.2026 (§2: min. 60 jours ouvrables). Published on /organiser-manifestation; /form/po-manifestation still links to v8 (2026-09)."),
            ["SRC-VDF-DURABILITY"] = new(
                "SRC-VDF-DURABILITY",
                "Ville de Fribourg",
                "Directive sur la durabilité des manifestations (300.13)",
                new Uri("https://www.ville-fribourg.ch/reglements-tarifs/300-13"),
                new DateOnly(2026, 12, 27),
                "High",
                "Adopted 16.12.2024, in force since 01.01.2025. Art. 3-5 confirm 20/30/60-day deadlines; art. 6 covers reusable tableware and exemptions."),
            ["SRC-FR-PATENTE-K"] = new(
                "SRC-FR-PATENTE-K",
                "Canton de Fribourg",
                "Manifestations temporaires - Patente K",
                new Uri("https://www.fr.ch/vie-quotidienne/demarches-et-documents/manifestations-temporaires-patente-k"),
                new DateOnly(2026, 12, 27),
                "High",
                "Last modified 30.04.2026. Confirms 60-day minimum lead time for sales of food/drinks via egov.fr.ch and owner authorization on private land; free distribution and existing-licence coverage remain unconfirmed."),
            ["SRC-FR-FORM-B"] = new(
                "SRC-FR-FORM-B",
                "Canton de Fribourg",
                "Formulaire complémentaire B - manifestation d’importance",
                new Uri("https://www.fr.ch/vie-quotidienne/demarches-et-documents/formulaires-des-prefectures"),
                new DateOnly(2026, 12, 27),
                "Medium",
                "Page last modified 18.03.2025; PDF (document/104241) valid since June 2023. No objective public threshold defines when Formulaire B is mandatory."),
            ["SRC-OCN-SPORT"] = new(
                "SRC-OCN-SPORT",
                "Office de la circulation et de la navigation",
                "Compétitions sportives sur voie publique",
                new Uri("https://www.ocn.ch/fr/conduire/autorisations/competitions-sportives"),
                new DateOnly(2026, 12, 27),
                "High",
                "Confirms 2-month minimum lead time for sporting competitions on public roads; form (2025-10) and aide-mémoire (2024-08) confirm case-by-case review.")
        };
}
