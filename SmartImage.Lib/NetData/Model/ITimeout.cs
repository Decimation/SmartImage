// Author: Deci | Project: SmartImage.Lib | Name: ITimeout.cs
// Date: 2026/02/21 @ 17:02:42

using SmartImage.Lib.Engines;

namespace SmartImage.Lib.NetData.Model;

public interface ITimeout
{

	TimeSpan Timeout { get; }

	/// <summary>
	/// Default value for <see cref="BaseEngine{TOption}.Timeout"/>
	/// </summary>
	public static TimeSpan DefaultTimeout { get; set; } = TimeSpan.FromSeconds(30);

}