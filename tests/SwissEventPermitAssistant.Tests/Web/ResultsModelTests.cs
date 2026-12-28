using System.Text.Json;
using System.Text.Json.Serialization;
using SwissEventPermitAssistant.Domain.Profiles;
using SwissEventPermitAssistant.Domain.Rules;
using SwissEventPermitAssistant.Web.Models;
using SwissEventPermitAssistant.Web.Pages;

namespace SwissEventPermitAssistant.Tests.Web;

public sealed class ResultsModelTests
{
    [Fact]
    public void Other_commune_can_reach_scope_result_without_event_date_or_attendance()
    {
        var model = CreateModel(new AssessmentInput
        {
            Commune = Commune.Other
        });

        model.OnPost();

        Assert.True(model.ModelState.IsValid);
        Assert.NotNull(model.Result);
        Assert.Contains(model.Result.Confirmations, confirmation => confirmation.Id == "CONF-SCOPE-OUTSIDE");
        Assert.Empty(model.Result.Actions);
        Assert.Null(model.Input?.EventDate);
        Assert.Null(model.Input?.ExpectedAttendance);
    }

    [Fact]
    public void Unknown_commune_can_reach_scope_result_without_event_date_or_attendance()
    {
        var model = CreateModel(new AssessmentInput
        {
            Commune = Commune.Unknown
        });

        model.OnPost();

        Assert.True(model.ModelState.IsValid);
        Assert.NotNull(model.Result);
        Assert.Contains(model.Result.Confirmations, confirmation => confirmation.Id == "CONF-SCOPE-UNKNOWN");
        Assert.Empty(model.Result.Actions);
        Assert.Null(model.Input?.EventDate);
        Assert.Null(model.Input?.ExpectedAttendance);
    }

    [Fact]
    public void Ville_commune_still_requires_event_date_and_attendance()
    {
        var model = CreateModel(new AssessmentInput
        {
            Commune = Commune.VilleDeFribourg
        });

        model.OnPost();

        Assert.False(model.ModelState.IsValid);
        Assert.Null(model.Result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Ville_commune_rejects_non_positive_attendance(int invalidAttendance)
    {
        var model = CreateModel(new AssessmentInput
        {
            Commune = Commune.VilleDeFribourg,
            EventDate = new DateOnly(2026, 10, 10),
            ExpectedAttendance = invalidAttendance
        });

        model.OnPost();

        Assert.False(model.ModelState.IsValid);
        Assert.Null(model.Result);
        Assert.Contains(
            model.ModelState.Values.SelectMany(entry => entry.Errors),
            error => error.ErrorMessage.Contains("nombre de personnes", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Malformed_json_sets_model_error_without_throwing()
    {
        var model = CreateModelFromRawJson("{not-valid-json");

        model.OnPost();

        Assert.False(model.ModelState.IsValid);
        Assert.Null(model.Result);
        Assert.Contains(
            model.ModelState.Values.SelectMany(entry => entry.Errors),
            error => error.ErrorMessage.Contains("n’ont pas pu être lues", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Numeric_enum_values_are_rejected_as_invalid_json()
    {
        var model = CreateModelFromRawJson("""{"commune":0,"eventDate":"2026-10-10","expectedAttendance":100}""");

        model.OnPost();

        Assert.False(model.ModelState.IsValid);
        Assert.Null(model.Result);
    }

    [Fact]
    public void Valid_ville_submission_includes_registered_source_for_every_document()
    {
        var model = CreateModel(new AssessmentInput
        {
            EventName = "Fête de quartier",
            Commune = Commune.VilleDeFribourg,
            EventDate = new DateOnly(2026, 10, 10),
            ExpectedAttendance = 120,
            VenueKind = VenueKind.PublicSpace,
            IsPublicEvent = YesNoUnknown.Yes,
            BeverageMode = BeverageMode.NoBeverages,
            FoodMode = FoodMode.NoFood,
            AlcoholMode = AlcoholMode.NoAlcohol,
            HasAmplifiedMusicOrSound = YesNoUnknown.No,
            HasTemporaryInstallations = YesNoUnknown.No,
            AffectsTrafficOrParking = YesNoUnknown.No,
            HasProcessionOrRoute = YesNoUnknown.No,
            IsSportCompetitionOnPublicRoad = YesNoUnknown.No,
            UsesGasGrillOrHeater = YesNoUnknown.No,
            HasLiabilityInsurance = YesNoUnknown.Yes
        });

        model.OnPost();

        Assert.True(model.ModelState.IsValid);
        Assert.NotNull(model.Result);
        Assert.All(model.Result.Documents, document =>
            Assert.Contains(model.Result.Sources, source => source.Id == document.SourceId));
    }

    private static ResultsModel CreateModel(AssessmentInput input)
    {
        var jsonOptions = new JsonSerializerOptions();
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        return CreateModelFromRawJson(JsonSerializer.Serialize(input, jsonOptions));
    }

    private static ResultsModel CreateModelFromRawJson(string rawJson) =>
        new(
            new EventRulesEvaluator(new FixedTimeProvider(new DateTimeOffset(2026, 8, 14, 12, 0, 0, TimeSpan.Zero))),
            new FixedTimeProvider(new DateTimeOffset(2026, 8, 14, 12, 0, 0, TimeSpan.Zero)))
        {
            AssessmentJson = rawJson
        };

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
