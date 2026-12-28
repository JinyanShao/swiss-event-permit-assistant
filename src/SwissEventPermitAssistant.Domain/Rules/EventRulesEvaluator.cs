using SwissEventPermitAssistant.Domain.Profiles;
using SwissEventPermitAssistant.Domain.Results;
using SwissEventPermitAssistant.Domain.Sources;

namespace SwissEventPermitAssistant.Domain.Rules;

public sealed class EventRulesEvaluator
{
    private readonly TimeProvider _timeProvider;

    public EventRulesEvaluator(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public AssessmentResult Evaluate(EventProfile profile)
    {
        var actions = new List<ActionRequirement>();
        var documents = new List<DocumentRequirement>();
        var information = new List<InformationItem>();
        var confirmations = new List<ConfirmationItem>();
        var deadlines = new List<Deadline>();
        var sourceIds = new HashSet<string>();

        if (profile.Commune == Commune.Other)
        {
            AddConfirmation(confirmations, "CONF-SCOPE-OUTSIDE", "Manifestation hors Ville de Fribourg", "V0.1 couvre uniquement les manifestations sur le territoire de la Ville de Fribourg.", "Vérifier les exigences auprès de la commune compétente.", "Commune compétente", "SRC-VDF-ENTRY", sourceIds);
            return Build(actions, documents, information, confirmations, deadlines, sourceIds);
        }

        if (profile.Commune == Commune.Unknown)
        {
            AddConfirmation(confirmations, "CONF-SCOPE-UNKNOWN", "Commune à confirmer", "La commune de la manifestation n’est pas confirmée. V0.1 ne peut appliquer les règles Ville de Fribourg que si la manifestation a lieu sur son territoire.", "Confirmer le lieu exact avant de préparer les démarches.", "Commune compétente", "SRC-VDF-ENTRY", sourceIds);
            return Build(actions, documents, information, confirmations, deadlines, sourceIds);
        }

        AddPoliceLocaleRule(profile, actions, confirmations, deadlines, sourceIds);
        AddPatenteKRules(profile, actions, documents, information, confirmations, deadlines, sourceIds);
        AddSmartAndReuseRules(profile, actions, information, confirmations, deadlines, sourceIds);
        AddSetupRules(profile, documents, information, confirmations, sourceIds);
        AddMobilityRules(profile, actions, documents, confirmations, deadlines, sourceIds);
        AddInsuranceRules(profile, documents, confirmations, sourceIds);
        AddOptionalVilleRules(profile, actions, deadlines, sourceIds);

        return Build(actions, documents, information, confirmations, deadlines, sourceIds);
    }

    private void AddPoliceLocaleRule(EventProfile profile, List<ActionRequirement> actions, List<ConfirmationItem> confirmations, List<Deadline> deadlines, HashSet<string> sourceIds)
    {
        if (profile.VenueKind != VenueKind.PublicSpace)
        {
            return;
        }

        if (profile.ExpectedAttendance is null)
        {
            AddConfirmation(confirmations, "CONF-ATTENDANCE", "Nombre de personnes à confirmer", "Le nombre attendu est nécessaire pour orienter les démarches et les délais applicables.", "Indiquer une estimation avant de déposer le dossier.", "Ville de Fribourg", "SRC-VDF-ENTRY", sourceIds);
            return;
        }

        var (sourceId, deadlineId, workingDays) = profile.ExpectedAttendance < 200
            ? ("SRC-VDF-LT200", "DL-POLICE-20", 20)
            : profile.ExpectedAttendance <= 1000
                ? ("SRC-VDF-200-1000", "DL-POLICE-30", 30)
                : ("SRC-VDF-GT1000", "DL-POLICE-60", 60);
        var deadline = new Deadline(
            deadlineId,
            "Autorisation Police locale",
            null,
            $"Au moins {workingDays} jours ouvrables avant la manifestation. V0.1 ne calcule pas encore cette date.",
            DeadlineStatus.Unconfirmed,
            sourceId);

        Use(sourceIds, sourceId);
        deadlines.AddUnique(deadline);
        actions.AddUnique(new ActionRequirement("ACT-POLICE-LOCALE", "Autorisation Police locale", RequirementStatus.Required, "Ville de Fribourg - Police locale", "La manifestation se trouve dans le périmètre Ville de Fribourg V0.1.", sourceId, deadline));
    }

    private void AddPatenteKRules(EventProfile profile, List<ActionRequirement> actions, List<DocumentRequirement> documents, List<InformationItem> information, List<ConfirmationItem> confirmations, List<Deadline> deadlines, HashSet<string> sourceIds)
    {
        var patenteRequired = profile.BeverageMode == BeverageMode.BeveragesSold
            || profile.FoodMode is FoodMode.CookedFoodSold or FoodMode.OtherFoodSoldOrUnsure
            || profile.AlcoholMode == AlcoholMode.AlcoholSold;

        if (patenteRequired)
        {
            var deadline = CreateDaysBefore("DL-PATENTE-K-60", "Patente K", profile.EventDate, 60, "SRC-FR-PATENTE-K");
            Use(sourceIds, "SRC-FR-PATENTE-K");
            deadlines.AddUnique(deadline);
            actions.AddUnique(new ActionRequirement("ACT-PATENTE-K", "Patente K", RequirementStatus.Required, "Préfecture du district", "Vous avez indiqué une vente de boissons, d’alcool ou de nourriture.", "SRC-FR-PATENTE-K", deadline));
            information.AddUnique(new InformationItem("INFO-EGOV", "Démarche en ligne", "La Patente K se dépose via egov.fr.ch avec inscription.", "SRC-FR-PATENTE-K"));
            information.AddUnique(new InformationItem("INFO-PATENTE-K-HOURS", "Horaires de la manifestation", "La demande de Patente K doit inclure les horaires de la manifestation. V0.1 rappelle cette information sans demander une heure de début séparée.", "SRC-FR-PATENTE-K"));

            if (profile.VenueKind == VenueKind.PrivateVenue)
            {
                documents.AddMerge(new DocumentRequirement("DOC-OWNER-AUTHORIZATION", "Autorisation signée du propriétaire", RequirementStatus.Required, "Nécessaire pour une Patente K sur fonds privé.", ["R-OWNER-001"], "SRC-FR-PATENTE-K"));
            }
        }

        if (profile.BeverageMode is BeverageMode.BeveragesFree or BeverageMode.NotSure)
        {
            AddConfirmation(confirmations, "CONF-FREE-BEVERAGES-PATENTE", "Patente K pour boissons gratuites", "Les sources publiques consultées confirment la vente de boissons, mais pas clairement la distribution gratuite.", "Confirmer avec la Préfecture si des boissons sont offertes.", "Préfecture du district", "SRC-FR-PATENTE-K", sourceIds);
        }

        if (profile.FoodMode is FoodMode.FoodFree or FoodMode.NotSure)
        {
            AddConfirmation(confirmations, "CONF-FREE-FOOD-PATENTE", "Patente K pour nourriture gratuite", "Les sources publiques consultées confirment la vente de mets, mais pas clairement la distribution gratuite.", "Confirmer avec la Préfecture si de la nourriture est offerte.", "Préfecture du district", "SRC-FR-PATENTE-K", sourceIds);
        }

        if (profile.AlcoholMode is AlcoholMode.AlcoholFree or AlcoholMode.NotSure)
        {
            AddConfirmation(confirmations, "CONF-FREE-ALCOHOL-PATENTE", "Patente K pour alcool offert", "Les sources publiques consultées ne permettent pas de confirmer automatiquement si l’alcool offert gratuitement exige une Patente K.", "Confirmer avec la Préfecture avant de déposer le dossier.", "Préfecture du district", "SRC-FR-PATENTE-K", sourceIds);
        }

        if (profile.AlcoholMode is AlcoholMode.AlcoholSold or AlcoholMode.AlcoholFree or AlcoholMode.NotSure)
        {
            information.AddUnique(new InformationItem("INFO-ALCOHOL", "Boissons alcoolisées", "Prévoir les informations et obligations de prévention liées aux boissons alcoolisées.", "SRC-FR-PATENTE-K"));
            Use(sourceIds, "SRC-FR-PATENTE-K");
        }

        if (patenteRequired || profile.ExpectedAttendance > 1000 || profile.AffectsTrafficOrParking == YesNoUnknown.Yes || profile.HasProcessionOrRoute == YesNoUnknown.Yes)
        {
            AddConfirmation(confirmations, "CONF-FORM-B", "Formulaire B", "Le Formulaire B concerne les manifestations d’importance, mais aucun seuil objectif public n’a été confirmé pour V0.1.", "Ne pas le considérer automatiquement requis; vérifier si l’autorité le demande.", "Préfecture du district", "SRC-FR-FORM-B", sourceIds);
        }
    }

    private void AddSmartAndReuseRules(EventProfile profile, List<ActionRequirement> actions, List<InformationItem> information, List<ConfirmationItem> confirmations, List<Deadline> deadlines, HashSet<string> sourceIds)
    {
        var confirmedBeverageService = profile.BeverageMode is BeverageMode.BeveragesSold or BeverageMode.BeveragesFree
            || profile.AlcoholMode is AlcoholMode.AlcoholSold or AlcoholMode.AlcoholFree;
        var confirmedFoodService = profile.FoodMode is FoodMode.CookedFoodSold or FoodMode.OtherFoodSoldOrUnsure or FoodMode.FoodFree;
        var confirmedFoodOrDrinkService = confirmedBeverageService || confirmedFoodService;
        var foodOrDrinkUncertain = profile.BeverageMode == BeverageMode.NotSure
            || profile.FoodMode == FoodMode.NotSure
            || profile.AlcoholMode == AlcoholMode.NotSure;

        if (confirmedFoodOrDrinkService && profile.VenueKind == VenueKind.PublicSpace)
        {
            information.AddUnique(new InformationItem("INFO-REUSABLE-TABLEWARE", "Vaisselle réutilisable", "La Ville prévoit l'utilisation de vaisselle réutilisable pour les manifestations servant des mets et/ou des boissons; les cas d'exemption doivent être vérifiés dans la directive.", "SRC-VDF-DURABILITY"));
            Use(sourceIds, "SRC-VDF-DURABILITY");
        }

        if (profile.VenueKind == VenueKind.PublicSpace && confirmedFoodOrDrinkService)
        {
            if (profile.ExpectedAttendance is null)
            {
                AddConfirmation(confirmations, "CONF-ATTENDANCE", "Nombre de personnes à confirmer", "Le nombre attendu est nécessaire pour orienter les démarches et les délais applicables.", "Indiquer une estimation avant de déposer le dossier.", "Ville de Fribourg", "SRC-VDF-ENTRY", sourceIds);
                return;
            }

            var attendance = profile.ExpectedAttendance.Value;
            var smartAction = SmartAction(attendance);
            var deadline = CreateDaysBefore(SmartDeadlineId(attendance), smartAction, profile.EventDate, SmartDeadlineDays(attendance), "SRC-VDF-DURABILITY");
            deadlines.AddUnique(deadline);
            actions.AddUnique(new ActionRequirement("ACT-SMART-CHECK", smartAction, RequirementStatus.Required, "Ville de Fribourg", "Vous avez indiqué des mets ou des boissons dans l’espace public.", "SRC-VDF-DURABILITY", deadline));
            Use(sourceIds, "SRC-VDF-DURABILITY");
        }

        if (profile.VenueKind == VenueKind.PublicSpace && !confirmedFoodOrDrinkService && foodOrDrinkUncertain)
        {
            AddConfirmation(confirmations, "CONF-SMART-REUSE", "Smart Check et vaisselle réutilisable à confirmer", "L’applicabilité du Smart Check et de la vaisselle réutilisable dépend de la présence effective de mets ou de boissons.", "Confirmer si des mets ou des boissons seront servis.", "Ville de Fribourg", "SRC-VDF-DURABILITY", sourceIds);
        }

        if (profile.VenueKind == VenueKind.NotSure)
        {
            AddConfirmation(confirmations, "CONF-VENUE", "Lieu à confirmer", "Le type de lieu détermine certaines obligations liées à l’espace public.", "Confirmer si la manifestation utilise l’espace public.", "Ville de Fribourg - Police locale", "SRC-VDF-LT200", sourceIds);
        }

        if (profile.VenueKind == VenueKind.PrivateVenue && profile.IsPublicEvent == YesNoUnknown.Yes)
        {
            AddConfirmation(confirmations, "CONF-PRIVATE-POLICE", "Autorisation Police locale sur terrain privé", "Les sources publiques mentionnent les manifestations publiques sur fonds privé, mais ne permettent pas de confirmer automatiquement le besoin d’autorisation.", "Contacter la Police locale avant de déposer le dossier.", "Ville de Fribourg - Police locale", "SRC-VDF-LT200", sourceIds);
        }
    }

    private static void AddSetupRules(EventProfile profile, List<DocumentRequirement> documents, List<InformationItem> information, List<ConfirmationItem> confirmations, HashSet<string> sourceIds)
    {
        if (profile.HasTemporaryInstallations == YesNoUnknown.Yes)
        {
            documents.AddMerge(new DocumentRequirement("DOC-SITE-PLAN", "Plan du site", RequirementStatus.NeedsConfirmation, "Le formulaire Police locale indique un plan « si disponible »; le Formulaire B le demande si ce formulaire s'applique.", ["R-INSTALLATION-001"], "SRC-FR-FORM-B"));
            documents.AddMerge(new DocumentRequirement("DOC-INSTALLATION-DESCRIPTION", "Description des installations temporaires", RequirementStatus.NeedsConfirmation, "Le Formulaire B demande une description si ce formulaire s'applique; confirmer les pièces requises pour cette manifestation.", ["R-INSTALLATION-001"], "SRC-FR-FORM-B"));
            AddConfirmation(confirmations, "CONF-INSTALLATIONS", "Pièces pour installations temporaires", "Les exigences varient selon le dossier et l'applicabilité du Formulaire B.", "Confirmer auprès de la Police locale si un plan et une description sont exigés.", "Ville de Fribourg - Police locale", "SRC-FR-FORM-B", sourceIds);
            Use(sourceIds, "SRC-FR-FORM-B");
        }
        else if (profile.HasTemporaryInstallations == YesNoUnknown.Unknown)
        {
            AddConfirmation(confirmations, "CONF-INSTALLATIONS", "Installations temporaires", "Cette réponse peut changer les documents à préparer.", "Confirmer si des installations temporaires sont prévues.", "Ville de Fribourg - Police locale", "SRC-FR-FORM-B", sourceIds);
        }

        if (profile.HasAmplifiedMusicOrSound != YesNoUnknown.No)
        {
            information.AddUnique(new InformationItem("INFO-SOUND", "Musique et sonorisation", "La musique amplifiée ou la sonorisation peut entraîner des conditions liées au bruit ou aux horaires.", SourceForAttendance(profile.ExpectedAttendance)));
            Use(sourceIds, SourceForAttendance(profile.ExpectedAttendance));

            if (profile.HasAmplifiedMusicOrSound == YesNoUnknown.Unknown || profile.EventEndTime is not null)
            {
                AddConfirmation(confirmations, "CONF-SOUND", "Conditions liées au son", "Les conditions exactes dépendent du lieu, de l’horaire et de l’autorité compétente.", "Vérifier les conditions applicables avec la Police locale ou l’autorité compétente.", "Ville de Fribourg - Police locale", SourceForAttendance(profile.ExpectedAttendance), sourceIds);
            }
        }

        if (profile.UsesGasGrillOrHeater != YesNoUnknown.No)
        {
            information.AddUnique(new InformationItem("INFO-GAS", "Gril ou chauffage à gaz", "Prévoir le respect des normes GPL mentionnées par la Ville.", SourceForAttendance(profile.ExpectedAttendance)));
            Use(sourceIds, SourceForAttendance(profile.ExpectedAttendance));
        }
    }

    private void AddMobilityRules(EventProfile profile, List<ActionRequirement> actions, List<DocumentRequirement> documents, List<ConfirmationItem> confirmations, List<Deadline> deadlines, HashSet<string> sourceIds)
    {
        if (profile.AffectsTrafficOrParking == YesNoUnknown.Yes)
        {
            documents.AddMerge(new DocumentRequirement("DOC-SITE-PLAN", "Plan du site", RequirementStatus.NeedsConfirmation, "La demande Police locale indique un plan « si disponible »; confirmer si ce dossier l'exige.", ["R-TRAFFIC-001"], "SRC-FR-FORM-B"));
            documents.AddMerge(new DocumentRequirement("DOC-TRAFFIC-PARKING", "Concept de circulation ou stationnement", RequirementStatus.NeedsConfirmation, "La Ville peut exiger un concept selon la manifestation; les mesures exactes doivent être validées.", ["R-TRAFFIC-001"], "SRC-FR-FORM-B"));
            AddConfirmation(confirmations, "CONF-TRAFFIC", "Mesures de circulation", "Les mesures exactes doivent être validées par l’autorité compétente.", "Confirmer les besoins de signalisation, fermeture ou stationnement.", "Police cantonale / Police locale", "SRC-FR-FORM-B", sourceIds);
        }
        else if (profile.AffectsTrafficOrParking == YesNoUnknown.Unknown)
        {
            AddConfirmation(confirmations, "CONF-TRAFFIC-UNKNOWN", "Impact circulation à confirmer", "Un impact sur la circulation peut changer les documents et autorisations.", "Vérifier si la manifestation influence la circulation ou le stationnement.", "Police locale", "SRC-FR-FORM-B", sourceIds);
        }

        if (profile.HasProcessionOrRoute == YesNoUnknown.Yes)
        {
            documents.AddMerge(new DocumentRequirement("DOC-ROUTE-PLAN", "Plan du parcours", RequirementStatus.NeedsConfirmation, "Le Formulaire B demande un plan si ce formulaire s'applique; confirmer les pièces requises pour cette manifestation.", ["R-ROUTE-001"], "SRC-FR-FORM-B"));
            AddConfirmation(confirmations, "CONF-ROAD-CLOSURE", "Fermeture ou restriction de route", "Une fermeture ou restriction peut nécessiter une validation spécifique.", "Confirmer avec l’autorité compétente.", "Police locale / Police cantonale", "SRC-FR-FORM-B", sourceIds);
        }
        else if (profile.HasProcessionOrRoute == YesNoUnknown.Unknown)
        {
            AddConfirmation(confirmations, "CONF-ROUTE-UNKNOWN", "Parcours à confirmer", "Un parcours ou cortège peut changer les documents à préparer.", "Confirmer si un parcours est prévu.", "Police locale", "SRC-FR-FORM-B", sourceIds);
        }

        if (profile.IsSportCompetitionOnPublicRoad == YesNoUnknown.Yes)
        {
            var deadline = CreateMonthsBefore("DL-OCN-2M", "Autorisation OCN", profile.EventDate, 2, "SRC-OCN-SPORT");
            deadlines.AddUnique(deadline);
            actions.AddUnique(new ActionRequirement("ACT-OCN-SPORT", "Autorisation OCN", RequirementStatus.Required, "Office de la circulation et de la navigation", "Vous avez indiqué une compétition sportive sur la voie publique.", "SRC-OCN-SPORT", deadline));
            Use(sourceIds, "SRC-OCN-SPORT");
        }
    }

    private static void AddInsuranceRules(EventProfile profile, List<DocumentRequirement> documents, List<ConfirmationItem> confirmations, HashSet<string> sourceIds)
    {
        Use(sourceIds, "SRC-FR-FORM-B");
        documents.AddMerge(new DocumentRequirement("DOC-LIABILITY-INSURANCE", "Assurance responsabilité civile valable", RequirementStatus.NeedsConfirmation, "Les conditions et le formulaire Police locale actuels ne confirment pas une obligation générale; une RC peut être demandée selon l’événement.", ["R-RC-001"], "SRC-FR-FORM-B"));

        if (profile.HasLiabilityInsurance != YesNoUnknown.Yes)
        {
            AddConfirmation(confirmations, "CONF-RC", "Assurance responsabilité civile", "L’assurance RC n’est pas confirmée dans vos réponses.", "Prévoir une RC valable ou vérifier ce point avant de déposer la demande.", "Ville de Fribourg", "SRC-FR-FORM-B", sourceIds);
        }
    }

    private void AddOptionalVilleRules(EventProfile profile, List<ActionRequirement> actions, List<Deadline> deadlines, HashSet<string> sourceIds)
    {
        if (profile.NeedsMunicipalMaterialOrDecorations)
        {
            var deadline = CreateDaysBefore("DL-MATERIAL-30", "Matériel ou décorations communales", profile.EventDate, 30, "SRC-VDF-ENTRY") with
            {
                Basis = "La Ville indique 30 jours pour le matériel et les décorations florales. Pour le matériel, les conditions générales (§ 11.3) indiquent 4 semaines. Confirmez le délai avec la Voirie."
            };
            deadlines.AddUnique(deadline);
            actions.AddUnique(new ActionRequirement("ACT-MUNICIPAL-MATERIAL", "Matériel ou décorations communales", RequirementStatus.Required, "Ville de Fribourg", "Vous avez indiqué un besoin de matériel ou de décorations communales.", "SRC-VDF-ENTRY", deadline));
            Use(sourceIds, SourceForAttendance(profile.ExpectedAttendance));
        }

        if (profile.NeedsAdvertisingBannerOrPublicPosting)
        {
            var deadline = CreateDaysBefore("DL-ADVERTISING-20", "Affichage public ou banderole", profile.EventDate, 20, SourceForAttendance(profile.ExpectedAttendance));
            deadlines.AddUnique(deadline);
            actions.AddUnique(new ActionRequirement("ACT-ADVERTISING", "Affichage public ou banderole", RequirementStatus.Required, "Ville de Fribourg - Police locale", "Vous avez indiqué un besoin d’affichage public ou de banderole.", SourceForAttendance(profile.ExpectedAttendance), deadline));
            Use(sourceIds, SourceForAttendance(profile.ExpectedAttendance));
        }
    }

    private static AssessmentResult Build(List<ActionRequirement> actions, List<DocumentRequirement> documents, List<InformationItem> information, List<ConfirmationItem> confirmations, List<Deadline> deadlines, HashSet<string> sourceIds)
    {
        foreach (var action in actions)
        {
            Use(sourceIds, action.SourceId);
            if (action.Deadline is not null)
            {
                Use(sourceIds, action.Deadline.SourceId);
            }
        }

        foreach (var document in documents)
        {
            Use(sourceIds, document.SourceId);
        }

        foreach (var item in information)
        {
            Use(sourceIds, item.SourceId);
        }

        foreach (var confirmation in confirmations)
        {
            Use(sourceIds, confirmation.SourceId);
        }

        foreach (var deadline in deadlines)
        {
            Use(sourceIds, deadline.SourceId);
        }

        return new(
            actions.OrderBy(action => action.Id).ToArray(),
            documents.OrderBy(document => document.Id).ToArray(),
            information.OrderBy(item => item.Id).ToArray(),
            confirmations.OrderBy(confirmation => confirmation.Id).ToArray(),
            deadlines.OrderBy(deadline => deadline.Date ?? DateOnly.MaxValue).ThenBy(deadline => deadline.Id).ToArray(),
            sourceIds.Select(id => OfficialSources.All[id]).OrderBy(source => source.Id).ToArray());
    }

    private Deadline CreateDaysBefore(string id, string label, DateOnly eventDate, int days, string sourceId)
    {
        var date = eventDate.AddDays(-days);
        return new Deadline(id, label, date, $"Au moins {days} jours avant la manifestation.", DeadlineStatusFor(date), sourceId);
    }

    private Deadline CreateMonthsBefore(string id, string label, DateOnly eventDate, int months, string sourceId)
    {
        var date = eventDate.AddMonths(-months);
        return new Deadline(id, label, date, $"Au moins {months} mois avant la manifestation.", DeadlineStatusFor(date), sourceId);
    }

    private DeadlineStatus DeadlineStatusFor(DateOnly date)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        if (date < today)
        {
            return DeadlineStatus.Passed;
        }

        return date <= today.AddDays(14) ? DeadlineStatus.Approaching : DeadlineStatus.Confirmed;
    }

    private static string SourceForAttendance(int? attendance) =>
        attendance is null || attendance < 200
            ? "SRC-VDF-LT200"
            : attendance <= 1000
                ? "SRC-VDF-200-1000"
                : "SRC-VDF-GT1000";

    private static string SmartAction(int attendance) =>
        attendance < 200
            ? "Smart Check"
            : attendance <= 1000
                ? "Smart Check Plus"
                : "Smart Event Plus";

    private static int SmartDeadlineDays(int attendance) =>
        attendance < 200
            ? 20
            : attendance <= 1000
                ? 30
                : 60;

    private static string SmartDeadlineId(int attendance) =>
        attendance < 200
            ? "DL-SMART-20"
            : attendance <= 1000
                ? "DL-SMART-30"
                : "DL-SMART-60";

    private static void AddConfirmation(List<ConfirmationItem> confirmations, string id, string title, string reason, string whatToDo, string authority, string sourceId, HashSet<string> sourceIds)
    {
        Use(sourceIds, sourceId);
        confirmations.AddUnique(new ConfirmationItem(id, title, reason, whatToDo, authority, sourceId));
    }

    private static void Use(HashSet<string> sourceIds, string sourceId) => sourceIds.Add(sourceId);
}

internal static class RuleCollectionExtensions
{
    public static void AddUnique(this List<ActionRequirement> items, ActionRequirement item)
    {
        if (items.All(existing => existing.Id != item.Id))
        {
            items.Add(item);
        }
    }

    public static void AddUnique(this List<InformationItem> items, InformationItem item)
    {
        if (items.All(existing => existing.Id != item.Id))
        {
            items.Add(item);
        }
    }

    public static void AddUnique(this List<ConfirmationItem> items, ConfirmationItem item)
    {
        if (items.All(existing => existing.Id != item.Id))
        {
            items.Add(item);
        }
    }

    public static void AddUnique(this List<Deadline> items, Deadline item)
    {
        if (items.All(existing => existing.Id != item.Id))
        {
            items.Add(item);
        }
    }

    public static void AddMerge(this List<DocumentRequirement> items, DocumentRequirement item)
    {
        var existing = items.FirstOrDefault(document => document.Id == item.Id);
        if (existing is null)
        {
            items.Add(item);
            return;
        }

        items.Remove(existing);
        items.Add(existing with
        {
            TriggeredByRuleIds = existing.TriggeredByRuleIds.Concat(item.TriggeredByRuleIds).Distinct().Order().ToArray(),
            Reason = existing.Reason == item.Reason ? existing.Reason : $"{existing.Reason} {item.Reason}"
        });
    }
}
