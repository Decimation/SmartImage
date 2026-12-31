using System.CommandLine;
using SmartImage.Lib;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.Engines.Upload.Base;

namespace SmartImage.UI;

/// <summary>
/// Command line options, forwarded to <see cref="SearchConfig"/> as session-only overrides.
/// </summary>
/// <remarks>Option names match those of the <c>SmartImage.Rdx</c> CLI</remarks>
public sealed class LaunchOptions
{

	private static readonly Argument<string?> s_query = new("query")
	{
		Description = "Query: file or URL",
		Arity       = ArgumentArity.ZeroOrOne
	};

	private static readonly Option<SearchEngineOptions> s_searchEngines = new("--search-engines", "-e")
	{
		Description = "Search engines (comma-delimited)"
	};

	private static readonly Option<SearchEngineOptions> s_priorityEngines = new("--priority-engines", "-p")
	{
		Description = "Engines whose results to open (comma-delimited)"
	};

	private static readonly Option<UploadEngineOption> s_uploadEngine = new("--upload-engine", "-u")
	{
		Description = "Upload engine"
	};

	private static readonly Option<bool> s_autoSearch = new("--auto-search")
	{
		Description = "Search automatically once the query is uploaded"
	};

	private static readonly Option<bool> s_readCookies = new("--read-cookies")
	{
		Description = "Read cookies from browser"
	};

	private static readonly Option<bool> s_flareSolverr = new("--flaresolverr")
	{
		Description = "Use FlareSolverr"
	};

	private static readonly Option<string> s_flareSolverrApi = new("--flaresolverr-api")
	{
		Description = "FlareSolverr API URL"
	};

	private static readonly RootCommand s_root = new("SmartImage")
	{
		s_query, s_searchEngines, s_priorityEngines, s_uploadEngine, s_autoSearch,
		s_readCookies, s_flareSolverr, s_flareSolverrApi
	};

	private readonly ParseResult? m_result;

	public LaunchOptions(ParseResult? result = null)
	{
		m_result = result;
	}

	/// <summary>
	/// Initial query, or <c>null</c> if none was specified.
	/// </summary>
	public string? Query => m_result?.GetValue(s_query);

	public static ParseResult Parse(string[] args)
		=> s_root.Parse(args);

	/// <summary>
	/// Overrides the settings that were explicitly specified; others keep their saved values.
	/// </summary>
	public void ApplyTo(SearchConfig cfg)
	{
		Forward(s_searchEngines, nameof(SearchConfig.SearchEngines));
		Forward(s_priorityEngines, nameof(SearchConfig.PriorityEngines));
		Forward(s_uploadEngine, nameof(SearchConfig.UploadEngine));
		Forward(s_autoSearch, nameof(SearchConfig.AutoSearch));
		Forward(s_readCookies, nameof(SearchConfig.ReadCookies));
		Forward(s_flareSolverr, nameof(SearchConfig.FlareSolverr));
		Forward(s_flareSolverrApi, nameof(SearchConfig.FlareSolverrApiUrl));

		return;

		void Forward<T>(Option<T> option, string name)
		{
			if (m_result?.GetResult(option) is { Implicit: false }) {
				cfg.Override(name, m_result.GetValue(option));
			}
		}
	}

}
