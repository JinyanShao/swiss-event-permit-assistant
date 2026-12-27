# Project status and source review

The v0.1 pilot helps organisers prepare a dossier for temporary public events in the Ville de Fribourg. It does not submit an application, determine eligibility or issue a permit.

## Source register

The [source catalogue](../src/SwissEventPermitAssistant.Domain/Sources/OfficialSource.cs) records **17 October 2026** as the review date for all eight entries. The next review is due by **15 January 2027**. These dates describe the project review cycle. Check the issuing authority’s current instructions before acting.

| Rule source | Authority | Document |
| --- | --- | --- |
| `SRC-VDF-ENTRY` | Ville de Fribourg | [Organiser une manifestation](https://www.ville-fribourg.ch/organiser-manifestation) |
| `SRC-VDF-LT200` | Ville de Fribourg | [Conditions générales pour les manifestations - moins de 200 personnes](https://www.ville-fribourg.ch/sites/default/files/2026-09/Conditions%20generales%20pour%20les%20manifestations.pdf) |
| `SRC-VDF-200-1000` | Ville de Fribourg | [Conditions générales pour les manifestations - de 200 à 1000 personnes](https://www.ville-fribourg.ch/sites/default/files/2026-09/Conditions%20generales%20pour%20les%20manifestations.pdf) |
| `SRC-VDF-GT1000` | Ville de Fribourg | [Conditions générales pour les manifestations - plus de 1000 personnes](https://www.ville-fribourg.ch/sites/default/files/2026-09/Conditions%20generales%20pour%20les%20manifestations.pdf) |
| `SRC-VDF-DURABILITY` | Ville de Fribourg | [Directive sur la durabilité des manifestations](https://www.ville-fribourg.ch/reglements-tarifs/300-13) |
| `SRC-FR-PATENTE-K` | Canton de Fribourg | [Manifestations temporaires - Patente K](https://www.fr.ch/vie-quotidienne/demarches-et-documents/manifestations-temporaires-patente-k) |
| `SRC-FR-FORM-B` | Canton de Fribourg | [Formulaire complémentaire B - manifestation d’importance](https://www.fr.ch/vie-quotidienne/demarches-et-documents/formulaires-des-prefectures) |
| `SRC-OCN-SPORT` | Office de la circulation et de la navigation | [Compétitions sportives sur voie publique](https://www.ocn.ch/fr/conduire/autorisations/competitions-sportives) |

The three attendance bands share one municipal conditions document. The October review recorded HTTP 410 responses for the three earlier attendance pages. The corresponding source IDs were retained so that callers can still distinguish the bands.

## Questions for the authorities

- **Ville de Fribourg** — Which steps apply to public events on private land? Confirm how to count working days and when mobility or sustainability coordination is needed.
- **Préfecture de la Sarine** — Does an existing venue licence cover the event? Does the answer depend on who serves food or drinks? Confirm applicable deadlines when sources use different time units.
- **OCN** — Confirm which sporting events on public roads require separate coordination.

These are open questions. Feedback on the pilot does not establish official approval.

## Review procedure

1. Follow each link and check the document edition, relevant section, thresholds, lead times and exceptions. A successful HTTP request alone does not verify a rule.
2. Compare the findings with the [rules](../src/SwissEventPermitAssistant.Domain/Rules/EventRulesEvaluator.cs) and [regression tests](../tests/SwissEventPermitAssistant.Tests/Rules/EventRulesEvaluatorTests.cs). Keep ambiguous cases flagged for confirmation.
3. Record the review date, affected source IDs and any changes. Update the catalogue, tests and README together. Publish only the resulting rule clarification and its public basis.
