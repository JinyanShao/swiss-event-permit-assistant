using SwissEventPermitAssistant.Domain.Profiles;
using SwissEventPermitAssistant.Domain.Results;
using SwissEventPermitAssistant.Domain.Rules;

namespace SwissEventPermitAssistant.Tests.Rules;

public sealed class EventRulesEvaluatorTests
{
    private readonly EventRulesEvaluator _evaluator = new(new FixedTimeProvider(new DateTimeOffset(2026, 8, 14, 12, 0, 0, TimeSpan.Zero)));

    [Fact]
    public void Event_profile_defaults_are_conservative_for_unanswered_fields()
    {
        var profile = new EventProfile(
            Commune.VilleDeFribourg,
            new DateOnly(2026, 10, 10),
            ExpectedAttendance: 150,
            VenueKind.PublicSpace);

        Assert.Equal(YesNoUnknown.Unknown, profile.IsPublicEvent);
        Assert.Equal(BeverageMode.NotSure, profile.BeverageMode);
        Assert.Equal(FoodMode.NotSure, profile.FoodMode);
        Assert.Equal(AlcoholMode.NotSure, profile.AlcoholMode);
        Assert.Equal(YesNoUnknown.Unknown, profile.HasLiabilityInsurance);
    }

    [Fact]
    public void Small_public_event_without_food_or_drinks_shows_20_working_day_lead_without_guessing_a_date()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150));

        AssertAction(result, "ACT-POLICE-LOCALE");
        AssertNoAction(result, "ACT-PATENTE-K");
        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-POLICE-20"
            && deadline.Date is null
            && deadline.Status == DeadlineStatus.Unconfirmed
            && deadline.Basis.Contains("20 jours ouvrables", StringComparison.Ordinal));
    }

    [Fact]
    public void Beverages_sold_require_patente_k_and_make_60_day_deadline_earliest()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            BeverageMode = BeverageMode.BeveragesSold
        });

        AssertAction(result, "ACT-PATENTE-K");
        AssertAction(result, "ACT-SMART-CHECK");
        Assert.Equal("DL-PATENTE-K-60", result.NextImportantDeadline?.Id);
        Assert.Equal(new DateOnly(2026, 8, 11), result.NextImportantDeadline?.Date);
    }

    [Fact]
    public void Free_beverages_do_not_auto_require_patente_k()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            BeverageMode = BeverageMode.BeveragesFree
        });

        AssertNoAction(result, "ACT-PATENTE-K");
        AssertAction(result, "ACT-SMART-CHECK");
        AssertConfirmation(result, "CONF-FREE-BEVERAGES-PATENTE");
    }

    [Fact]
    public void Mid_size_cooked_food_sold_requires_patente_k_and_police_deadline_is_30_days()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 500) with
        {
            FoodMode = FoodMode.CookedFoodSold
        });

        AssertAction(result, "ACT-PATENTE-K");
        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-POLICE-30"
            && deadline.Date is null
            && deadline.Status == DeadlineStatus.Unconfirmed);
    }

    [Fact]
    public void Mid_size_free_beverages_require_smart_check_plus_with_30_day_deadline()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 500) with
        {
            BeverageMode = BeverageMode.BeveragesFree
        });

        var smart = Assert.Single(result.Actions, action => action.Id == "ACT-SMART-CHECK");
        Assert.Equal("Smart Check Plus", smart.Title);
        Assert.Equal(new DateOnly(2026, 9, 10), smart.Deadline?.Date);
        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-POLICE-30");
    }

    [Fact]
    public void Large_public_event_with_beverages_sold_requires_smart_event_plus_and_confirmation()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 1200) with
        {
            BeverageMode = BeverageMode.BeveragesSold
        });

        AssertAction(result, "ACT-PATENTE-K");
        Assert.Contains(result.Actions, action => action.Id == "ACT-SMART-CHECK" && action.Title == "Smart Event Plus");
        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-SMART-60" && deadline.Date == new DateOnly(2026, 8, 11));
        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-POLICE-60"
            && deadline.Date is null
            && deadline.Status == DeadlineStatus.Unconfirmed);
        AssertConfirmation(result, "CONF-FORM-B");
    }

    [Fact]
    public void Private_public_event_is_not_treated_as_public_space()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 80) with
        {
            VenueKind = VenueKind.PrivateVenue,
            IsPublicEvent = YesNoUnknown.Yes,
            BeverageMode = BeverageMode.BeveragesFree
        });

        AssertNoAction(result, "ACT-PATENTE-K");
        AssertNoAction(result, "ACT-POLICE-LOCALE");
        AssertNoAction(result, "ACT-SMART-CHECK");
        AssertConfirmation(result, "CONF-PRIVATE-POLICE");
    }

    [Fact]
    public void Public_space_public_event_still_triggers_public_domain_rules()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 80) with
        {
            VenueKind = VenueKind.PublicSpace,
            IsPublicEvent = YesNoUnknown.Yes,
            BeverageMode = BeverageMode.BeveragesFree
        });

        AssertAction(result, "ACT-POLICE-LOCALE");
        AssertAction(result, "ACT-SMART-CHECK");
        Assert.DoesNotContain(result.Confirmations, confirmation => confirmation.Id == "CONF-PRIVATE-POLICE");
    }

    [Fact]
    public void Private_venue_with_beverages_sold_requires_owner_authorization()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 80) with
        {
            VenueKind = VenueKind.PrivateVenue,
            BeverageMode = BeverageMode.BeveragesSold
        });

        AssertAction(result, "ACT-PATENTE-K");
        AssertDocument(result, "DOC-OWNER-AUTHORIZATION");
        AssertNoAction(result, "ACT-POLICE-LOCALE");
    }

    [Fact]
    public void Free_food_only_is_confirmation_for_patente_k_not_required_action()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 80) with
        {
            FoodMode = FoodMode.FoodFree
        });

        AssertNoAction(result, "ACT-PATENTE-K");
        AssertAction(result, "ACT-SMART-CHECK");
        AssertConfirmation(result, "CONF-FREE-FOOD-PATENTE");
        AssertInfo(result, "INFO-REUSABLE-TABLEWARE");
    }

    [Fact]
    public void Food_only_sold_in_public_space_triggers_sustainability_action()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            FoodMode = FoodMode.CookedFoodSold
        });

        var smart = Assert.Single(result.Actions, action => action.Id == "ACT-SMART-CHECK");
        Assert.Equal("Smart Check", smart.Title);
        Assert.Equal("DL-SMART-20", smart.Deadline?.Id);
        Assert.Equal(new DateOnly(2026, 9, 20), smart.Deadline?.Date);
        AssertInfo(result, "INFO-REUSABLE-TABLEWARE");
    }

    [Fact]
    public void Alcohol_sold_requires_patente_k_and_alcohol_information()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 80) with
        {
            BeverageMode = BeverageMode.NoBeverages,
            AlcoholMode = AlcoholMode.AlcoholSold
        });

        AssertAction(result, "ACT-PATENTE-K");
        AssertAction(result, "ACT-SMART-CHECK");
        AssertInfo(result, "INFO-ALCOHOL");
        AssertInfo(result, "INFO-REUSABLE-TABLEWARE");
        AssertInfo(result, "INFO-PATENTE-K-HOURS");
    }

    [Fact]
    public void Alcohol_free_needs_confirmation_and_alcohol_information()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 80) with
        {
            BeverageMode = BeverageMode.NoBeverages,
            AlcoholMode = AlcoholMode.AlcoholFree
        });

        AssertNoAction(result, "ACT-PATENTE-K");
        AssertAction(result, "ACT-SMART-CHECK");
        AssertConfirmation(result, "CONF-FREE-ALCOHOL-PATENTE");
        AssertInfo(result, "INFO-ALCOHOL");
        AssertInfo(result, "INFO-REUSABLE-TABLEWARE");
    }

    [Fact]
    public void Large_attendance_does_not_automatically_require_form_b_document()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 1200));

        Assert.DoesNotContain(result.Documents, document => document.Id.Contains("FORM-B", StringComparison.OrdinalIgnoreCase));
        AssertConfirmation(result, "CONF-FORM-B");
    }

    [Fact]
    public void Liability_insurance_false_adds_confirmation_without_claiming_upload_requirement()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            HasLiabilityInsurance = YesNoUnknown.No
        });

        var document = Assert.Single(result.Documents, item => item.Id == "DOC-LIABILITY-INSURANCE");
        Assert.Equal(RequirementStatus.NeedsConfirmation, document.Status);
        Assert.DoesNotContain("upload", document.Reason, StringComparison.OrdinalIgnoreCase);
        AssertConfirmation(result, "CONF-RC");
    }

    [Fact]
    public void Sport_competition_on_public_road_requires_ocn_authorization_two_calendar_months_before()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            IsSportCompetitionOnPublicRoad = YesNoUnknown.Yes
        });

        AssertAction(result, "ACT-OCN-SPORT");
        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-OCN-2M" && deadline.Date == new DateOnly(2026, 8, 10));
    }

    [Fact]
    public void Patente_k_deadline_passed_is_marked_as_passed()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150, eventDate: new DateOnly(2026, 9, 23)) with
        {
            BeverageMode = BeverageMode.BeveragesSold
        });

        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-PATENTE-K-60" && deadline.Status == DeadlineStatus.Passed);
    }

    [Fact]
    public void Smart_deadline_status_uses_injected_clock()
    {
        var evaluator = new EventRulesEvaluator(new FixedTimeProvider(new DateTimeOffset(2026, 9, 10, 12, 0, 0, TimeSpan.Zero)));

        var resultWithDrinks = evaluator.Evaluate(DefaultProfile(expectedAttendance: 150, eventDate: new DateOnly(2026, 10, 10)) with
        {
            BeverageMode = BeverageMode.BeveragesFree
        });

        Assert.Contains(resultWithDrinks.Deadlines, deadline => deadline.Id == "DL-SMART-20" && deadline.Status == DeadlineStatus.Approaching);
    }

    [Theory]
    [InlineData(2026, 10, 19, 21, 59, 2026, 11, 8, DeadlineStatus.Approaching)]
    [InlineData(2026, 10, 19, 22, 0, 2026, 11, 8, DeadlineStatus.Passed)]
    [InlineData(2026, 12, 10, 22, 59, 2026, 12, 30, DeadlineStatus.Approaching)]
    [InlineData(2026, 12, 10, 23, 0, 2026, 12, 30, DeadlineStatus.Passed)]
    [InlineData(2026, 12, 10, 12, 0, 2027, 1, 13, DeadlineStatus.Approaching)]
    [InlineData(2026, 12, 10, 12, 0, 2027, 1, 14, DeadlineStatus.Confirmed)]
    public void Deadline_status_uses_fribourg_civil_date_across_summer_and_winter_utc_midnight(
        int utcYear, int utcMonth, int utcDay, int utcHour, int utcMinute,
        int eventYear, int eventMonth, int eventDay,
        DeadlineStatus expectedStatus)
    {
        var now = new DateTimeOffset(utcYear, utcMonth, utcDay, utcHour, utcMinute, 0, TimeSpan.Zero);
        var evaluator = new EventRulesEvaluator(new FixedTimeProvider(now));
        var profile = DefaultProfile(expectedAttendance: 150, eventDate: new DateOnly(eventYear, eventMonth, eventDay)) with
        {
            BeverageMode = BeverageMode.BeveragesFree
        };

        var result = evaluator.Evaluate(profile);

        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-SMART-20" && deadline.Status == expectedStatus);
    }

    [Fact]
    public void Temporary_installations_create_site_plan_and_installation_description()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            HasTemporaryInstallations = YesNoUnknown.Yes
        });

        AssertDocument(result, "DOC-SITE-PLAN", RequirementStatus.NeedsConfirmation);
        AssertDocument(result, "DOC-INSTALLATION-DESCRIPTION", RequirementStatus.NeedsConfirmation);
        AssertConfirmation(result, "CONF-INSTALLATIONS");
    }

    [Fact]
    public void Traffic_and_route_require_distinct_documents_and_confirmations()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            AffectsTrafficOrParking = YesNoUnknown.Yes,
            HasProcessionOrRoute = YesNoUnknown.Yes
        });

        AssertDocument(result, "DOC-TRAFFIC-PARKING", RequirementStatus.NeedsConfirmation);
        AssertDocument(result, "DOC-ROUTE-PLAN", RequirementStatus.NeedsConfirmation);
        AssertConfirmation(result, "CONF-TRAFFIC");
        AssertConfirmation(result, "CONF-ROAD-CLOSURE");
    }

    [Fact]
    public void Municipal_material_and_advertising_have_separate_deadlines()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            NeedsMunicipalMaterialOrDecorations = true,
            NeedsAdvertisingBannerOrPublicPosting = true
        });

        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-MATERIAL-30" &&
            deadline.Date == new DateOnly(2026, 9, 10) && deadline.SourceId == "SRC-VDF-ENTRY" &&
            deadline.Basis.Contains("4 semaines"));
        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-ADVERTISING-20" && deadline.Date == new DateOnly(2026, 9, 20));
    }

    [Fact]
    public void Unknown_attendance_does_not_guess_attendance_band()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: null));

        AssertNoAction(result, "ACT-POLICE-LOCALE");
        AssertConfirmation(result, "CONF-ATTENDANCE");
    }

    [Fact]
    public void Unknown_attendance_with_confirmed_drinks_does_not_guess_smart_band()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: null) with
        {
            BeverageMode = BeverageMode.BeveragesFree
        });

        AssertNoAction(result, "ACT-SMART-CHECK");
        Assert.DoesNotContain(result.Deadlines, deadline => deadline.Id.StartsWith("DL-SMART-", StringComparison.Ordinal));
        AssertConfirmation(result, "CONF-ATTENDANCE");
        AssertInfo(result, "INFO-REUSABLE-TABLEWARE");
    }

    [Theory]
    [InlineData(150, "Smart Check", "DL-SMART-20")]
    [InlineData(500, "Smart Check Plus", "DL-SMART-30")]
    [InlineData(1200, "Smart Event Plus", "DL-SMART-60")]
    public void Smart_check_thresholds_remain_20_30_60_days(int attendance, string expectedTitle, string expectedDeadlineId)
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: attendance) with
        {
            BeverageMode = BeverageMode.BeveragesFree
        });

        var smart = Assert.Single(result.Actions, action => action.Id == "ACT-SMART-CHECK");
        Assert.Equal(expectedTitle, smart.Title);
        Assert.Equal(expectedDeadlineId, smart.Deadline?.Id);
        Assert.Contains(result.Deadlines, deadline => deadline.Id == expectedDeadlineId);
    }

    [Fact]
    public void Other_commune_is_out_of_scope_and_does_not_apply_ville_rules()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            Commune = Commune.Other,
            BeverageMode = BeverageMode.BeveragesSold
        });

        Assert.Empty(result.Actions);
        AssertConfirmation(result, "CONF-SCOPE-OUTSIDE");
        Assert.DoesNotContain(result.Confirmations, confirmation => confirmation.Id == "CONF-SCOPE-UNKNOWN");
    }

    [Fact]
    public void Unknown_commune_is_scope_to_confirm_and_does_not_apply_ville_rules()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            Commune = Commune.Unknown,
            BeverageMode = BeverageMode.BeveragesSold
        });

        Assert.Empty(result.Actions);
        AssertConfirmation(result, "CONF-SCOPE-UNKNOWN");
        Assert.DoesNotContain(result.Confirmations, confirmation => confirmation.Id == "CONF-SCOPE-OUTSIDE");
    }

    [Fact]
    public void Confirmed_ville_commune_applies_normal_ville_rules()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            Commune = Commune.VilleDeFribourg
        });

        AssertAction(result, "ACT-POLICE-LOCALE");
        Assert.Contains(result.Deadlines, deadline => deadline.Id == "DL-POLICE-20");
    }

    [Fact]
    public void Alcohol_sold_counts_as_confirmed_beverage_service_for_sustainability()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            BeverageMode = BeverageMode.NoBeverages,
            AlcoholMode = AlcoholMode.AlcoholSold
        });

        AssertAction(result, "ACT-SMART-CHECK");
        AssertInfo(result, "INFO-REUSABLE-TABLEWARE");
    }

    [Fact]
    public void Alcohol_free_counts_as_confirmed_beverage_service_for_sustainability()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            BeverageMode = BeverageMode.NoBeverages,
            AlcoholMode = AlcoholMode.AlcoholFree
        });

        AssertAction(result, "ACT-SMART-CHECK");
        AssertInfo(result, "INFO-REUSABLE-TABLEWARE");
    }

    [Theory]
    [InlineData("beverage")]
    [InlineData("food")]
    [InlineData("alcohol")]
    public void Food_drink_or_alcohol_not_sure_alone_creates_confirmation_not_required_smart_action(string uncertainField)
    {
        var profile = DefaultProfile(expectedAttendance: 150) with
        {
            BeverageMode = BeverageMode.NoBeverages,
            FoodMode = FoodMode.NoFood,
            AlcoholMode = AlcoholMode.NoAlcohol
        };

        profile = uncertainField switch
        {
            "beverage" => profile with { BeverageMode = BeverageMode.NotSure },
            "food" => profile with { FoodMode = FoodMode.NotSure },
            "alcohol" => profile with { AlcoholMode = AlcoholMode.NotSure },
            _ => profile
        };

        var result = Evaluate(profile);

        AssertNoAction(result, "ACT-SMART-CHECK");
        Assert.DoesNotContain(result.Information, item => item.Id == "INFO-REUSABLE-TABLEWARE");
        AssertConfirmation(result, "CONF-SMART-REUSE");
    }

    [Fact]
    public void Confirmed_food_or_drink_still_requires_smart_when_another_answer_is_not_sure()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            BeverageMode = BeverageMode.BeveragesFree,
            FoodMode = FoodMode.NotSure,
            AlcoholMode = AlcoholMode.NoAlcohol
        });

        AssertAction(result, "ACT-SMART-CHECK");
        AssertInfo(result, "INFO-REUSABLE-TABLEWARE");
    }

    [Fact]
    public void Multiple_triggers_deduplicate_site_plan_document_and_merge_rule_reasons()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            HasTemporaryInstallations = YesNoUnknown.Yes,
            AffectsTrafficOrParking = YesNoUnknown.Yes
        });

        var sitePlan = Assert.Single(result.Documents, document => document.Id == "DOC-SITE-PLAN");
        Assert.Contains("R-INSTALLATION-001", sitePlan.TriggeredByRuleIds);
        Assert.Contains("R-TRAFFIC-001", sitePlan.TriggeredByRuleIds);
    }

    [Fact]
    public void Liability_insurance_confirmed_still_registers_source_for_liability_document()
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: 150) with
        {
            HasLiabilityInsurance = YesNoUnknown.Yes
        });

        var document = Assert.Single(result.Documents, item => item.Id == "DOC-LIABILITY-INSURANCE");
        Assert.DoesNotContain(result.Confirmations, item => item.Id == "CONF-RC");
        Assert.Contains(result.Sources, source => source.Id == document.SourceId);
    }

    [Theory]
    [InlineData(199, "DL-POLICE-20", "DL-SMART-20", "SRC-VDF-LT200")]
    [InlineData(200, "DL-POLICE-30", "DL-SMART-30", "SRC-VDF-200-1000")]
    [InlineData(1000, "DL-POLICE-30", "DL-SMART-30", "SRC-VDF-200-1000")]
    [InlineData(1001, "DL-POLICE-60", "DL-SMART-60", "SRC-VDF-GT1000")]
    public void Attendance_band_boundaries_select_expected_deadlines_and_sources(
        int attendance,
        string expectedPoliceDeadlineId,
        string expectedSmartDeadlineId,
        string expectedVilleSourceId)
    {
        var result = Evaluate(DefaultProfile(expectedAttendance: attendance) with
        {
            BeverageMode = BeverageMode.BeveragesFree
        });

        Assert.Contains(result.Deadlines, deadline => deadline.Id == expectedPoliceDeadlineId && deadline.SourceId == expectedVilleSourceId);
        Assert.Contains(result.Deadlines, deadline => deadline.Id == expectedSmartDeadlineId && deadline.SourceId == "SRC-VDF-DURABILITY");
        AssertEveryCitedSourceIsRegistered(result);
    }

    [Fact]
    public void Every_emitted_requirement_can_be_traced_to_a_registered_source_across_scenarios()
    {
        var scenarios = new[]
        {
            DefaultProfile(expectedAttendance: 150),
            DefaultProfile(expectedAttendance: 150) with { HasLiabilityInsurance = YesNoUnknown.No },
            DefaultProfile(expectedAttendance: 500) with
            {
                BeverageMode = BeverageMode.BeveragesSold,
                FoodMode = FoodMode.CookedFoodSold,
                AlcoholMode = AlcoholMode.AlcoholSold,
                HasAmplifiedMusicOrSound = YesNoUnknown.Yes,
                EventEndTime = new TimeOnly(23, 30),
                HasTemporaryInstallations = YesNoUnknown.Yes,
                AffectsTrafficOrParking = YesNoUnknown.Yes,
                HasProcessionOrRoute = YesNoUnknown.Yes,
                IsSportCompetitionOnPublicRoad = YesNoUnknown.Yes,
                NeedsMunicipalMaterialOrDecorations = true,
                NeedsAdvertisingBannerOrPublicPosting = true,
                UsesGasGrillOrHeater = YesNoUnknown.Yes
            },
            DefaultProfile(expectedAttendance: 80) with
            {
                VenueKind = VenueKind.PrivateVenue,
                IsPublicEvent = YesNoUnknown.Yes,
                BeverageMode = BeverageMode.BeveragesSold
            },
            DefaultProfile(expectedAttendance: null) with
            {
                VenueKind = VenueKind.NotSure,
                BeverageMode = BeverageMode.NotSure,
                FoodMode = FoodMode.NotSure,
                AlcoholMode = AlcoholMode.NotSure
            },
            DefaultProfile(expectedAttendance: 150) with { Commune = Commune.Other },
            DefaultProfile(expectedAttendance: 150) with { Commune = Commune.Unknown }
        };

        foreach (var profile in scenarios)
        {
            var result = Evaluate(profile);
            AssertEveryCitedSourceIsRegistered(result);
        }
    }

    private static void AssertEveryCitedSourceIsRegistered(AssessmentResult result)
    {
        var citedSourceIds = result.Actions.Select(action => action.SourceId)
            .Concat(result.Actions.Where(action => action.Deadline is not null).Select(action => action.Deadline!.SourceId))
            .Concat(result.Documents.Select(document => document.SourceId))
            .Concat(result.Information.Select(item => item.SourceId))
            .Concat(result.Confirmations.Select(confirmation => confirmation.SourceId))
            .Concat(result.Deadlines.Select(deadline => deadline.SourceId))
            .ToHashSet(StringComparer.Ordinal);

        var registeredSourceIds = result.Sources.Select(source => source.Id).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(citedSourceIds, registeredSourceIds);
    }

    private AssessmentResult Evaluate(EventProfile profile) => _evaluator.Evaluate(profile);

    private static EventProfile DefaultProfile(int? expectedAttendance, DateOnly? eventDate = null) =>
        new(
            Commune.VilleDeFribourg,
            eventDate ?? new DateOnly(2026, 10, 10),
            expectedAttendance,
            VenueKind.PublicSpace,
            YesNoUnknown.Yes,
            BeverageMode.NoBeverages,
            FoodMode.NoFood,
            AlcoholMode.NoAlcohol,
            YesNoUnknown.No,
            null,
            YesNoUnknown.No,
            YesNoUnknown.No,
            YesNoUnknown.No,
            YesNoUnknown.No,
            false,
            false,
            YesNoUnknown.No,
            YesNoUnknown.Yes);

    private static void AssertAction(AssessmentResult result, string id) =>
        Assert.Contains(result.Actions, action => action.Id == id);

    private static void AssertNoAction(AssessmentResult result, string id) =>
        Assert.DoesNotContain(result.Actions, action => action.Id == id);

    private static void AssertDocument(AssessmentResult result, string id, RequirementStatus? status = null) =>
        Assert.Contains(result.Documents, document => document.Id == id && (status is null || document.Status == status));

    private static void AssertInfo(AssessmentResult result, string id) =>
        Assert.Contains(result.Information, item => item.Id == id);

    private static void AssertConfirmation(AssessmentResult result, string id) =>
        Assert.Contains(result.Confirmations, item => item.Id == id);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
