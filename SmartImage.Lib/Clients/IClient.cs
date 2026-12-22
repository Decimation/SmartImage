// Author: Deci | Project: SmartImage.Lib | Name: IClient.cs
// Date: 2026/12/21 @ 23:12:58

using Flurl.Http;
using Flurl.Http.Configuration;
using Microsoft.Net.Http.Headers;
using SmartImage.Lib.NetData.Model;

namespace SmartImage.Lib.Clients;

public interface IClient : IName
{

	IFlurlClient Client { get; }

	void ConfigureClient(IFlurlClientBuilder builder);

	internal static void ConfigureClient2(IClient cl, IFlurlClientBuilder builder)
	{
		builder.Headers.AddOrReplace(HeaderNames.UserAgent, R1.UserAgent1);

		// builder.Settings.JsonSerializer = new DefaultJsonSerializer();

		builder.Settings.AllowedHttpStatusRange = "*";
		builder.Settings.HttpVersion            = "2.0";

		if (cl is ITimeout t) {
			builder.WithTimeout(t.Timeout);
		}

		// builder.AddMiddleware(static () => new HttpLoggingHandler(_logger));
	}

}