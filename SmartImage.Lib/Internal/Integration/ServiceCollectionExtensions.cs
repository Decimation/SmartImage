using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartImage.Lib.NetData.Cookies;

namespace SmartImage.Lib.Internal.Integration;

public static class ServiceCollectionExtensions
{

	/// <summary>
	/// Registers shared library services.
	/// </summary>
	public static IServiceCollection AddSmartImage(this IServiceCollection services)
	{
		//todo
		services.TryAddSingleton<CookiesSource>();

		return services;
	}

}