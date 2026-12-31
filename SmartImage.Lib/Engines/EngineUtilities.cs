// Author: Deci | Project: SmartImage.Lib | Name: EngineUtilities.cs
// Date: 2026/12/31 @ 02:12:32

using Flurl.Http;
using Flurl.Http.Configuration;
using SmartImage.Lib.Clients;
using SmartImage.Lib.NetData.Model;

namespace SmartImage.Lib.Engines;

internal static class EngineUtilities
{

	internal static T CommonConfigure<T>(this T builder, IClient cl) where T : IFlurlClientBuilder
	{

		if (cl is ITimeout t) {
			builder.WithTimeout(t.Timeout);
		}

		return builder;
	}

}