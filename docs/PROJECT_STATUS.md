# Project status and source review

The v0.1 pilot helps organisers prepare a dossier for temporary public events in the Ville de Fribourg. It does not submit an application, determine eligibility or issue a permit.

## Source register

The [source catalogue](../src/SwissEventPermitAssistant.Domain/Sources/OfficialSource.cs) records **27 December 2026** as the review date for all eight entries (matching the resource catalogue). The next review is due by **27 March 2027**. These dates describe the project review cycle. Check the issuing authority’s current instructions before acting.

| Rule source | Authority | Document | Edition / last modified | Confidence |
| --- | --- | --- | --- | --- |
| `SRC-VDF-ENTRY` | Ville de Fribourg | [Organiser une manifestation](https://www.ville-fribourg.ch/organiser-manifestation) | Web page checked 2026-12-27 | High |
| `SRC-VDF-LT200` | Ville de Fribourg | [Conditions générales pour les manifestations - moins de 200 personnes](https://www.ville-fribourg.ch/sites/default/files/2026-12/Conditions_generales_pour_manifestations.pdf) | Version 8.1 du 30.09.2026 (published 2026-12-07) | High |
| `SRC-VDF-200-1000` | Ville de Fribourg | [Conditions générales pour les manifestations - de 200 à 1000 personnes](https://www.ville-fribourg.ch/sites/default/files/2026-12/Conditions_generales_pour_manifestations.pdf) | Version 8.1 du 30.09.2026 (published 2026-12-07) | High |
| `SRC-VDF-GT1000` | Ville de Fribourg | [Conditions générales pour les manifestations - plus de 1000 personnes](https://www.ville-fribourg.ch/sites/default/files/2026-12/Conditions_generales_pour_manifestations.pdf) | Version 8.1 du 30.09.2026 (published 2026-12-07) | High |
| `SRC-VDF-DURABILITY` | Ville de Fribourg | [Directive sur la durabilité des manifestations](https://www.ville-fribourg.ch/reglements-tarifs/300-13) | Adopted 16.12.2024, in force since 01.01.2025 | High |
| `SRC-FR-PATENTE-K` | Canton de Fribourg | [Manifestations temporaires - Patente K](https://www.fr.ch/vie-quotidienne/demarches-et-documents/manifestations-temporaires-patente-k) | Last modified 30.04.2026 (online guide: 11.06.2024) | High |
| `SRC-FR-FORM-B` | Canton de Fribourg | [Formulaire complémentaire B - manifestation d’importance](https://www.fr.ch/vie-quotidienne/demarches-et-documents/formulaires-des-prefectures) | Page modified 18.03.2025; PDF valid since 06.2023 | Medium |
| `SRC-OCN-SPORT` | Office de la circulation et de la navigation | [Compétitions sportives sur voie publique](https://www.ocn.ch/fr/conduire/autorisations/competitions-sportives) | Form 2025-10; aide-mémoire 08.2024 | High |

The three attendance bands share one municipal conditions document. The October 2026 review recorded HTTP 410 responses for the three earlier attendance pages; the corresponding source IDs were retained so that callers can still distinguish the bands. The December 2026 review updated the municipal PDF link from v8 (`2026-09`) to v8.1 (`2026-12`), which adds lighting rules (§5) and updates the material-rental contact address (§11.3) while keeping the 20/30/60 working-day Police locale deadlines unchanged.

## Confirmed rules vs. ambiguous wording

- **Confirmed official information** — Police locale lead times on communal domain are 20 / 30 / 60 working days by attendance band (Conditions générales v8.1, §2). Sustainability forms Smart Check / Smart Check Plus / Smart Event Plus are due 20 / 30 / 60 days ahead (Directive 300.13, art. 3–5). Patente K is required for the sale of food or drinks at least 60 days ahead via `egov.fr.ch`, with signed owner authorisation on private land (`SRC-FR-PATENTE-K`). Sporting competitions on public roads require OCN authorisation at least 2 months ahead (`SRC-OCN-SPORT`). Banner reservations require a written request at least 20 days ahead (Conditions générales v8.1, §11.1).
- **Ambiguous wording and source discrepancies** —
  - Municipal material rental: `/organiser-manifestation` states "au minimum 30 jours", whereas Conditions générales v8.1 §11.3 states "au minimum 4 semaines". V0.1 keeps the more conservative 30-day reminder until confirmed.
  - Municipal PDF link discrepancy: `/organiser-manifestation` links to v8.1 (`2026-12`), whereas `/form/po-manifestation` still links to v8 (`2026-09`).
  - Sustainability scope: Directive 300.13 art. 1 al. 1 refers to events involving food and drinks on public communal domain, while art. 1 al. 2 states more broadly that authorised public-domain events generally require a sustainability concept.
  - Formulaire B (`SRC-FR-FORM-B`): no objective public threshold defines a "manifestation d’importance", so it remains `NeedsConfirmation` (`Medium` confidence).
  - General liability insurance (RC): Conditions générales v8.1 and `/form/po-manifestation` do not confirm a blanket requirement for all events, whereas Formulaire B (§12) and Patente K list an insurance policy copy conditionally, and OCN requires a dedicated CHF 5,000,000 certificate for road competitions. V0.1 keeps general RC as `NeedsConfirmation`.

## Questions for the authorities

- **Ville de Fribourg** — Which steps apply to public events on private land (given that `/organiser-manifestation` lists a fee range for public events on private land while Conditions générales §1 covers communal domain)? Confirm how working days are counted, whether 30 days or 4 weeks governs material rental, and when mobility or sustainability coordination applies without food/drinks.
- **Préfecture de la Sarine** — Does an existing venue licence cover the event? Does the answer depend on who serves food or drinks, or whether food/drinks/alcohol are offered for free? What objective criteria trigger Formulaire B?
- **OCN** — Confirm which sporting events on public roads require separate coordination.

These are open questions. Feedback on the pilot does not establish official approval.

## Review procedure

1. Follow each link and check the document edition, relevant section, thresholds, lead times and exceptions. A successful HTTP request alone does not verify a rule.
2. Compare the findings with the [rules](../src/SwissEventPermitAssistant.Domain/Rules/EventRulesEvaluator.cs) and [regression tests](../tests/SwissEventPermitAssistant.Tests/Rules/EventRulesEvaluatorTests.cs). Keep ambiguous cases flagged for confirmation.
3. Record the review date, affected source IDs and any changes. Update the catalogue, tests and README together. Publish only the resulting rule clarification and its public basis.
