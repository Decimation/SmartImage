// Author: Deci | Project: SmartImage.UI2 | Name: ReactiveEnumOption.cs
// Date: 2026/08/22 @ 03:08:03

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Kantan.Utilities;
using ReactiveUI;
using ReactiveUI.Primitives;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.UI2.ViewModels;

namespace SmartImage.UI2.Controls;

/// <summary>
/// Two-way bindable toggle for a single flag of a <c>[Flags]</c> enum value.
/// </summary>
/// <remarks>
/// <see cref="IsChecked"/> follows <c>values</c>; setting <see cref="IsChecked"/> writes the updated flags
/// back through <c>setValue</c>.
/// </remarks>
[DebuggerDisplay($"{{{nameof(GetDebuggerDisplay)}(),nq}}")]
public sealed class ReactiveEnumOption<TEnum> : ViewModelBase where TEnum : struct, Enum
{

	public TEnum Option { get; }

	public string Name => Option.ToString();

	private readonly Func<TEnum> m_getValue;

	private readonly Action<TEnum> m_setValue;

	private bool m_isChecked;

	/// <remarks>
	/// Setting writes the toggled flag to the source; the property itself only changes when the source
	/// reports the new value. (Generated bindings can't observe a generic type, so this is hand-written.)
	/// </remarks>
	public bool IsChecked
	{
		get => m_isChecked;
		set
		{
			var current = m_getValue();
			var updated = value ? current.Or(Option) : current.And(Option.Not());

			if (!updated.Equals(current)) {
				m_setValue(updated);
			}
		}
	}

	/// <param name="option">The flag this option toggles</param>
	/// <param name="values">Emits the current flags value, initially and on every change</param>
	/// <param name="getValue">Reads the current flags value</param>
	/// <param name="setValue">Writes a new flags value</param>
	public ReactiveEnumOption(TEnum option, IObservable<TEnum> values, Func<TEnum> getValue, Action<TEnum> setValue)
	{
		ArgumentNullException.ThrowIfNull(values);
		ArgumentNullException.ThrowIfNull(getValue);
		ArgumentNullException.ThrowIfNull(setValue);

		Option     = option;
		m_getValue = getValue;
		m_setValue = setValue;

		values.Select(v => v.HasFlag(option))
		      .Subscribe(isChecked => this.RaiseAndSetIfChanged(ref m_isChecked, isChecked, nameof(IsChecked)))
		      .DisposeWith(Disposables);
	}

	public override string ToString()
	{
		return $"[{Option}] ({Name}) : {IsChecked} ({m_isChecked})";
	}

	private string GetDebuggerDisplay()
	{
		return ToString();
	}
}
