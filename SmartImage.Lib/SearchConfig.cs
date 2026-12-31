using System.Collections.Concurrent;
using System.ComponentModel;
using System.Configuration;
using Kantan.Utilities;
using Microsoft.Extensions.Logging;
using SmartImage.Lib.Clients;
using SmartImage.Lib.Engines.Search;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.Engines.Upload.Base;
using SmartImage.Lib.Hydrus;
using SmartImage.Lib.Internal;
using SmartImage.Lib.Internal.Integration;
using SmartImage.Lib.NetData.Cookies;
using Configuration = System.Configuration.Configuration;
using ConfigurationManager = System.Configuration.ConfigurationManager;

namespace SmartImage.Lib;

public sealed class SearchConfig : INotifyPropertyChanged
{

	private static readonly ILogger s_logger = AppSupport.Factory.CreateLogger(nameof(SearchConfig));

	public SearchConfig()
	{
	}

	public static readonly SearchConfig Default = new();

#region Defaults

	/// <summary>
	/// Default value for <see cref="SearchEngines"/>
	/// </summary>
	public const SearchEngineOptions SE_DEFAULT = SearchEngineOptions.All;

	/// <summary>
	/// Default value for <see cref="PriorityEngines"/>
	/// </summary>
	public const SearchEngineOptions PE_DEFAULT = SearchEngineOptions.Auto;

	/// <summary>
	/// Default value for <see cref="OnTop"/>
	/// </summary>
	public const bool ON_TOP_DEFAULT = true;

	/// <summary>
	/// Default value for <see cref="AutoSearch"/>
	/// </summary>
	public const bool AUTOSEARCH_DEFAULT = true;

	/// <summary>
	/// Default value for <see cref="ReadCookies"/>
	/// </summary>
	public const bool READCOOKIES_DEFAULT = false;

	/// <summary>
	/// Default value for <see cref="FlareSolverr"/>
	/// </summary>
	public const bool FLARESOLVERR_DEFAULT = false;

	/// <summary>
	/// Default value for <see cref="FlareSolverrApiUrl"/>
	/// </summary>
	public const string FLARESOLVERR_API_URL_DEFAULT = FlareSolverrClient.API_URL_DEFAULT;

	/// <summary>
	/// Default value for <see cref="UploadEngine"/>
	/// </summary>	
	public const UploadEngineOption UE_DEFAULT = UploadEngineOption.TmpFiles;

	/// <summary>
	/// Default value for <see cref="HydrusApiUrl"/>
	/// </summary>
	public const string HYDRUS_API_URL_DEFAULT = HydrusClient.API_URL_DEFAULT;

#endregion

#region

	/// <summary>
	/// Engines used to search.
	/// </summary>
	public SearchEngineOptions SearchEngines
	{
		get => Get(SE_DEFAULT);
		set => Set(value);
	}

	/// <summary>
	/// Engines whose results are opened in the default browser.
	/// </summary>
	public SearchEngineOptions PriorityEngines
	{
		get => Get(PE_DEFAULT);
		set => Set(value);
	}

	/// <summary>
	/// Upload engine
	/// </summary>
	public UploadEngineOption UploadEngine
	{
		get => Get(UE_DEFAULT);
		set => Set(value);
	}

	/// <summary>
	/// Keeps console window on-top.
	/// </summary>
	public bool OnTop
	{
		get => Get(ON_TOP_DEFAULT);
		set => Set(value);
	}

	public bool OpenRaw
	{
		get => Get(false);
		set => Set(value);
	}

	/// <summary>
	/// Obsolete
	/// </summary>
	public bool Silent
	{
		get => Get(false);
		set => Set(value);
	}

	public bool Clipboard
	{
		get => Get(true);
		set => Set(value);
	}

	public bool AutoSearch
	{
		get => Get(false);
		set => Set(value);
	}

	/// <summary>
	/// <see cref="SauceNaoEngine.Authentication"/>
	/// </summary>
	public string SauceNaoKey
	{
		get => Get(String.Empty);
		set => Set(value);
	}

#endregion

#region Cookies

	/// <summary>
	/// Parse browser cookies automatically whenever necessary
	/// </summary>
	/// <remarks>
	/// <see cref="ICookiesReceiver"/>
	/// <see cref="CookiesSource"/>
	/// </remarks>
	public bool ReadCookies
	{
		get => Get(READCOOKIES_DEFAULT);
		set => Set(value);
	}

#endregion

#region FlareSolverr

	/// <remarks>
	/// Whether to use <see cref="FlareSolverrClient"/> when necessary
	/// </remarks>
	public bool FlareSolverr
	{
		get => Get(FLARESOLVERR_DEFAULT);
		set => Set(value);
	}


	/// <remarks>
	/// API URL for <see cref="FlareSolverrClient.Clearance"/>
	/// </remarks>
	public string FlareSolverrApiUrl
	{
		get => Get(FLARESOLVERR_API_URL_DEFAULT);
		set => Set(value);
	}

#endregion

#region Hydrus

	/// <remarks>
	/// API URL for <see cref="HydrusClient.Endpoint"/>
	/// </remarks>
	public string HydrusApiUrl
	{
		get => Get(HYDRUS_API_URL_DEFAULT);
		set => Set(value);
	}

	/// <remarks>
	/// API key for <see cref="HydrusClient.Key"/>
	/// </remarks>
	public string HydrusKey
	{
		get => Get(String.Empty);
		set => Set(value);
	}

#endregion

#region

	public static readonly Configuration Configuration =
		ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

	/// <summary>
	/// Session-only values, which take precedence over <see cref="Configuration"/>
	/// </summary>
	private readonly ConcurrentDictionary<string, object> m_overrides = new();

	/// <summary>
	/// Overrides the setting <paramref name="name"/> for the lifetime of this instance, without persisting it.
	/// </summary>
	/// <remarks>Subsequent changes to an overridden setting are not persisted either</remarks>
	/// <param name="name">Property name</param>
	/// <param name="value">Value; must be of the same type as the property</param>
	public void Override<T>(string name, T value)
	{
		m_overrides[name] = value;
		OnPropertyChanged(name);
	}

	private bool Set<T>(T t = default, [CMN] string name = null)
	{
		bool b = true;

		if (m_overrides.ContainsKey(name)) {
			m_overrides[name] = t;
		}
		else {
			b = Configuration.AddUpdateSetting(name, t.ToString());
		}

		OnPropertyChanged(name);
		return b;
	}

	private T Get<T>(T t = default, [CMN] string name = null)
	{
		if (m_overrides.TryGetValue(name, out var o)) {
			return (T) o;
		}

		T v = Configuration.ReadSetting(name, t);
		return v;
	}

	public void Save()
	{
		Configuration.Save(ConfigurationSaveMode.Full, true);

		s_logger.LogTrace("Saved to {CfgPath}", Configuration.FilePath);
	}

#endregion


	public event PropertyChangedEventHandler PropertyChanged;

	private void OnPropertyChanged([CMN] string propertyName = null)
	{
		s_logger.LogTrace("Changed {PropName}", propertyName);
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	public override string ToString()
	{
		return $"{nameof(SearchEngines)}: {SearchEngines} | {nameof(PriorityEngines)}: {PriorityEngines} | {nameof(UploadEngine)}: {UploadEngine} | "
		       + $"{nameof(Clipboard)}: {Clipboard} | {nameof(AutoSearch)}: {AutoSearch} | {nameof(ReadCookies)}: {ReadCookies} | "
		       + $"{nameof(FlareSolverr)}: {FlareSolverr} | {nameof(FlareSolverrApiUrl)}: {FlareSolverrApiUrl} | "
		       + $"{nameof(HydrusApiUrl)}: {HydrusApiUrl} | {nameof(HydrusKey)}: {HydrusKey}";
	}

}