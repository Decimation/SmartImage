// Author: Deci | Project: SmartImage.Lib | Name: IClient.cs
// Date: 2026/12/21 @ 23:12:58

using Flurl.Http;
using Flurl.Http.Configuration;
using Microsoft.Net.Http.Headers;
using SmartImage.Lib.NetData.Model;
using SmartImage.Lib.NetData.Utilities;

namespace SmartImage.Lib.Clients;

public interface IClient
{

	IFlurlClient Client { get; }

	void ConfigureClient(IFlurlClientBuilder builder);

}