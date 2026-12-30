using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartImage.Lib.NetData.Cookies;

namespace SmartImage.Lib;

public static class ServiceCollectionExtensions
{

	/// <summary>
	/// Registers shared library services.
	/// </summary>
	public static IServiceCollection AddSmartImage(this IServiceCollection services)
	{
		services.TryAddSingleton<CookiesSource>();

		return services;
	}

}