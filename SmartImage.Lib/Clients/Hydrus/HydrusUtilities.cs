using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Flurl.Http;

namespace SmartImage.Lib.Clients.Hydrus;

public static class HydrusUtilities
{

	public static readonly JsonSerializerOptions HydrusOptions = new()
	{
		PropertyNamingPolicy   = JsonNamingPolicy.SnakeCaseLower,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
	};

	public static string HyEncode(object o, bool encodeSpaceAsPlus = false)
	{
		return Url.Encode(JsonSerializer.Serialize(o, HydrusOptions), encodeSpaceAsPlus);
	}

	public static T HyDecode<T>(string s, bool interpretPlusAsSpace = true)
	{
		return JsonSerializer.Deserialize<T>(Url.Decode(s, interpretPlusAsSpace), HydrusOptions);
	}

	public static T HyDecode<T>(Stream s, bool interpretPlusAsSpace = true)
	{
		return JsonSerializer.Deserialize<T>(s, HydrusOptions);
	}

	public static IFlurlRequest AddHyQuery(this IFlurlRequest req, HydrusQuery q)
	{
		var enc   = HyEncode(q);
		var query = req.SetQueryParams(enc);
		return query;
	}

}