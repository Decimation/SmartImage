// Author: Deci | Project: SmartImage.Lib | Name: FlareSolverrClient.cs
// Date: 2024/10/25 @ 12:10:45

using FlareSolverrSharp;
using FlareSolverrSharp.Solvers;
using FlareSolverrSharp.Types;
using Microsoft.Extensions.Logging;
using SmartImage.Lib.Model;
using SmartImage.Lib.Utilities;

namespace SmartImage.Lib.Clients;

public sealed class FlareSolverrClient : IDisposable
{

	[MNNW(true, nameof(Clearance))]
	public bool HasClearance => Clearance != null;

	[MNNW(true, nameof(Clearance))]
	public bool IsInitialized => HasClearance;

	public ClearanceHandler Clearance { get; private set; }

	private static readonly ILogger s_logger = AppSupport.Factory.CreateLogger("FlareSolverr");

	public const string API_URL_DEFAULT = "http://localhost:8191";

	public FlareSolverrClient([CBN] string api = API_URL_DEFAULT)
	{
		Configure(api);
	}


	public bool Configure(string api)
	{
		Dispose();

		Clearance = new ClearanceHandler(api)
		{
			EnsureResponseIntegrity = false,
		};

		s_logger.LogTrace("Init with {Api}", api);

		return IsInitialized;
	}

	public Task<FlareSolverrIndexResponse> GetIndexAsync()
		=> Clearance.Solverr.GetIndexAsync();


	public void Dispose()
	{
		Clearance?.Dispose();
		Clearance = null;
	}

}