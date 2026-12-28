using SwissEventPermitAssistant.Domain.Sources;

namespace SwissEventPermitAssistant.Tests.Sources;

public sealed class SourceRegisterConsistencyTests
{
    private static readonly string[] AllowedOfficialHosts =
    [
        "www.ville-fribourg.ch",
        "www.fr.ch",
        "www.ocn.ch"
    ];

    [Fact]
    public void All_official_sources_use_https_on_allowlisted_swiss_authority_hosts()
    {
        Assert.NotEmpty(OfficialSources.All);

        foreach (var (key, source) in OfficialSources.All)
        {
            Assert.Equal(key, source.Id);
            Assert.Equal("https", source.Url.Scheme);
            Assert.Contains(source.Url.Host, AllowedOfficialHosts);
            Assert.False(string.IsNullOrWhiteSpace(source.Authority));
            Assert.False(string.IsNullOrWhiteSpace(source.Title));
            Assert.Contains(source.Confidence, new[] { "High", "Medium", "Low" });
        }
    }

    [Fact]
    public void Source_register_document_lists_every_registered_source_id_and_url()
    {
        var register = File.ReadAllText(ProjectFile("docs/PROJECT_STATUS.md"));

        foreach (var source in OfficialSources.All.Values)
        {
            Assert.Contains($"`{source.Id}`", register);
            Assert.Contains(source.Url.ToString(), register);
            Assert.Contains(source.Confidence, register);
        }
    }

    [Fact]
    public void Source_catalogue_resource_catalogue_readme_and_register_share_consistent_review_dates()
    {
        var checkedDates = OfficialSources.All.Values.Select(source => source.CheckedDate).Distinct().ToArray();
        var reviewDate = Assert.Single(checkedDates);
        Assert.Equal(reviewDate, OfficialResourceCatalog.LastCheckedDate);

        var readme = File.ReadAllText(ProjectFile("README.md"));
        var register = File.ReadAllText(ProjectFile("docs/PROJECT_STATUS.md"));

        Assert.Contains(reviewDate.ToString("yyyy-MM-dd"), readme);
        Assert.Contains(reviewDate.ToString("d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture), register);
    }

    [Fact]
    public void Unused_scaffold_library_assets_are_not_present_in_wwwroot()
    {
        var libDirectory = ProjectFile("src/SwissEventPermitAssistant.Web/wwwroot/lib");
        Assert.False(Directory.Exists(libDirectory));
    }

    private static string ProjectFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "SwissEventPermitAssistant.slnx")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new DirectoryNotFoundException("Could not locate the project root.");
        }

        return Path.Combine(directory.FullName, relativePath);
    }
}
