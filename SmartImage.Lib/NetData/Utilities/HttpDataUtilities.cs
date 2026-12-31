using System.Text.Json;
using Flurl.Http;
using Flurl.Http.Configuration;
using Flurl.Http.Content;
using Kantan.Net.Utilities;
using Microsoft.Net.Http.Headers;
using SmartImage.Lib.Clients;
using SmartImage.Lib.NetData.Model;

namespace SmartImage.Lib.NetData.Utilities;

public static class HttpDataUtilities
{

	internal static readonly JsonSerializerOptions DefaultSerializerOptions = new()
	{
		Converters =
		{
			new UrlTypeConverter()
		},
		PropertyNameCaseInsensitive = true
	};

	extension(CapturedMultipartContent content)
	{

		public CapturedMultipartContent TrimQuotesFromContentTypeBoundary()
		{
			var contentType = content.Headers.ContentType?.ToString();

			if (contentType == null) {
				return content;
			}

			content.Headers.Remove(HeaderNames.ContentType);
			var fixedContentType = new string(contentType.Where(static x => x != '\"').Select(static x => x).ToArray());
			content.Headers.TryAddWithoutValidation(HeaderNames.ContentType, fixedContentType);

			return content;
		}

	}

	extension(IFlurlRequest req)
	{

		public IFlurlRequest AddKeyValueQueryParams(IKeyValueTuple q)
		{
			var enc   = q.ToKeyValues();
			var query = req.SetQueryParams(enc);
			return query;
		}

	}

	public const string CONTENT_TYPE_CBOR = "application/cbor";

	public static readonly string[] HttpSchemes = ["http", "https"];

	internal const char URL_DELIM = '/';

	public static IFlurlClientCache ClientBase { get; } = FlurlHttp.Clients.WithDefaults(builder =>
	{
		builder.Headers.AddOrReplace(HeaderNames.UserAgent, R1.UserAgent1);

		builder.Settings.AllowedHttpStatusRange = "*";
		builder.Settings.HttpVersion            = "2.0";

		// builder.AddMiddleware(static () => new HttpLoggingHandler(_logger));
	});

	public static bool IsInDomain(string host, string domain)
	{
		host = host.TrimStart('.');

		return host.Equals(domain, StringComparison.OrdinalIgnoreCase) || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);
	}

}