using System.Diagnostics.CodeAnalysis;
using SmartImage.Lib.Model;
using SmartImage.Lib.Utilities;

namespace SmartImage.Lib.Clients.Booru;

// TODO
[Experimental(AppSupport.DIAG_ID_EXPERIMENTAL)]
public abstract class BaseBooruClient : IDisposable, IUrl
{

	public Url Url { get; }

	public abstract string Name { get; }

	protected BaseBooruClient(Url url)
	{
		Url = url;
	}

	public virtual void Dispose()
	{
		GC.SuppressFinalize(this);
	}

}