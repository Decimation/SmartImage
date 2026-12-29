using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Novus.Win32;
using SmartImage.Lib.Results;

namespace SmartImage.Lib.Engines;

public static class ResultUtilities
{

	private static readonly ILogger s_logger = LoggerFactory.Create(static builder => { }).CreateLogger(nameof(ResultUtilities));

	[return: MN]
	public static IResultItem GetBest(IEnumerable<SearchResult> results)
	{
		// IMPROVE: wip
		var ordered = results.Select(static x => x.GetBestResult())
		                     .Where(static x => x != null)
		                     .OrderByDescending(static x => x.Similarity);

		var item = ordered.FirstOrDefault();
		return item;
	}

	public static void OpenResult(IResultItem item)
	{
		s_logger.LogTrace("Opening result {Res}", item);
		OpenResult(item.Url);
	}

	public static void OpenResult(Url url)
	{
#if (DEBUG && !TEST) || UNITTEST
#pragma warning disable CS0162

		// ReSharper disable once MemberCanBeMadeStatic.Local
		s_logger.LogDebug("Not opening result {result}", url);
		return;
#endif

		if (url == null) {
			return;
		}

		using var proc = new Process();

		proc.StartInfo = new ProcessStartInfo(url)
		{
			UseShellExecute = true
		};

		var  ok    = proc.Start();
		nint mwHnd = default;
		bool foc   = false;

		if (ok && OperatingSystem.IsWindows()) {
			mwHnd = proc.MainWindowHandle;
			foc   = Native.FocusWindow(mwHnd);
		}

		s_logger.LogInformation("Opening {Url} [Proc: {Pid} | Mwhnd: {Hnd}] | Focus: {Foc}", url, proc, mwHnd, foc);

	}

}