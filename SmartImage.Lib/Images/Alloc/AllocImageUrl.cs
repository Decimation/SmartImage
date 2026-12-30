// Author: Deci | Project: SmartImage.Lib | Name: AllocImageUrl.cs
// Date: 2024/07/17 @ 02:07:26

using Flurl.Http;
using Kantan.Net.Utilities;
using SmartImage.Lib.Images.Scan;
using SmartImage.Lib.NetData.Model;
using SmartImage.Lib.NetData.Utilities;

namespace SmartImage.Lib.Images.Alloc;

public class AllocImageUrl : AllocImage, IUrl, ISourceTypeValidator<Url>
{

	[MN]
	[JPN("url")]
	public Url Url { get; protected set; }

	public override string Name => Url.GetFileName();


	// public override string Name => Url?.GetFileName();


	internal AllocImageUrl(Url url) : base(url?.ToString(), AllocImageType.Url)
	{
		Url = url;
	}

	public override async Task<bool> AllocSourceAsync(CancellationToken ct = default)
	{
		IFlurlResponse response = null;

		if (HasSource) {
			goto ret;
		}

		// todo
		response = await ImageScanner.Client.Request(Url).GetAsync(cancellationToken: ct);

		if (response is null or { StatusCode: 403 }) {
			goto ret;
		}

		Source = await response.GetBytesAsync();

		CalculateCryptoHash();

	ret:

		response?.Dispose();
		return HasSource;

	}


	public static bool IsValidType(object o, out Url u)
	{
		u = o switch
		{
			Url u2                       => u2,
			string s when Url.IsValid(s) => s,
			_                            => null
		};

		if (u == null) {
			return false;
		}

		var scheme = u.Scheme;

		return HttpDataUtilities.HttpSchemes.Contains(scheme);
	}

}