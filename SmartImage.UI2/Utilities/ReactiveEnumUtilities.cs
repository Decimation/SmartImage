using SmartImage.Lib.Engines.Search.Base;
using SmartImage.UI2.Controls;
using SmartImage.UI2.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SmartImage.UI2.Utilities;

internal static class ReactiveEnumUtilities
{

	internal static ReactiveEnumOption<TEnum>[] CreateOptions<TEnum>(IEnumerable<TEnum> options, IObservable<TEnum> values, Func<TEnum> getValue,
	                                                                 Action<TEnum>      setValue)
		where TEnum : struct, Enum
	{
		return [.. options.Select(seo => new ReactiveEnumOption<TEnum>(seo, values, getValue, setValue))];
	}

	internal static ReactiveEnumOption<TEnum>[] CreateOptions<TEnum>(IObservable<TEnum> values, Func<TEnum> getValue, Action<TEnum> setValue)
		where TEnum : struct, Enum
		=> CreateOptions(Enum.GetValues<TEnum>(), values, getValue, setValue);

}