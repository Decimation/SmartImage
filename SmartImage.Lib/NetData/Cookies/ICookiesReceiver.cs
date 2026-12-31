// Author: Deci | Project: SmartImage.Lib | Name: ICookiesReceiver.cs
// Date: 2024/06/06 @ 17:06:56

using System.Net;
using Flurl.Http;
using Kantan.Net.Web;

namespace SmartImage.Lib.NetData.Cookies;

public interface ICookiesReceiver
{
	string[] CookieHosts {get;}

	CookieJar Jar { get; }

	CookiesSource CookiesSource { get; }

	ValueTask<bool> AddCookies();

}