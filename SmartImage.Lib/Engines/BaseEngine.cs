// Author: Deci | Project: SmartImage.Lib | Name: BaseEngine.cs
// Date: 2026/12/21 @ 23:12:48

using Flurl.Http;
using Flurl.Http.Configuration;
using Microsoft.Extensions.Logging;
using SmartImage.Lib.Clients;
using SmartImage.Lib.Engines.Upload.Base;
using SmartImage.Lib.Images.Model;
using SmartImage.Lib.Internal;
using SmartImage.Lib.NetData.Model;
using SmartImage.Lib.NetData.Utilities;

namespace SmartImage.Lib.Engines;

public abstract class BaseEngine<TOption> : INamedEnumOption<TOption>, IDisposable, IUrl, IMaxLength, ITimeout, IClient where TOption : Enum
{

	protected ILogger m_logger;

	public virtual IFlurlClient Client => HttpDataUtilities.ClientBase.GetOrAdd(Name, null, ConfigureClient);

	public virtual void ConfigureClient(IFlurlClientBuilder builder)
	{
		EngineUtilities.CommonConfigure(builder, this);

		builder.OnError(f =>
		{
			//
			m_logger.LogError(f.Exception, "[{Eng}] | Error: {Req}", Name, f.Request);
		});

	}

	/// <summary>
	/// Base URI
	/// </summary>
	public virtual Url Url { get; }

	public virtual string Name => Option.ToString();

	public abstract TOption Option { get; }

	[JI]
	public TimeSpan Timeout { get; protected set; }

	[JI]
	public long? MaxLength { get; protected init; }

	public virtual bool VerifyQuery(SearchQuery q)
	{
		bool b = true;

		if (MaxLength is { } ml) {
			b = q.AllocImage.Length <= ml;
		}

		return b;
	}

	protected BaseEngine([NN] Url url)
	{
		Url       = url;
		Timeout   = TimeSpan.FromSeconds(30);
		MaxLength = null;
		m_logger  = AppSupport.Factory.CreateLogger(Name);
	}

	public virtual void Dispose()
	{
		m_logger.LogDebug("Disposing engine {Name}", Name);
	}

	public override bool Equals(object obj)
	{
		if (obj is null) {
			return false;
		}

		if (ReferenceEquals(this, obj)) {
			return true;
		}

		if (obj.GetType() != GetType()) {
			return false;
		}

		return Equals((BaseEngine<TOption>) obj);
	}

	public bool Equals(BaseEngine<TOption> other)
	{
		if (ReferenceEquals(this, other)) {
			return true;
		}

		if (other is null) {
			return false;
		}

		return Option.Equals(other.Option);
	}

	/// <inheritdoc />
	public override int GetHashCode()
	{
		return (Name != null ? Name.GetHashCode() : 0);
	}

}

public static class EngineUtilities
{

	internal static T CommonConfigure<T>(this T builder, IClient cl) where T : IFlurlClientBuilder
	{

		if (cl is ITimeout t) {
			builder.WithTimeout(t.Timeout);
		}

		return builder;
	}

}