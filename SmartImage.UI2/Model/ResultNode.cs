// Author: Deci | Project: SmartImage.UI2 | Name: ResultNode.cs
// Date: 2026/12/06

using System.Collections.ObjectModel;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using SmartImage.Lib.Engines.Results;

namespace SmartImage.UI2.Model;

/// <summary>
/// Tree node wrapping an <see cref="IResultItem"/> in the results view; child nodes are <see cref="IChildResultItem"/> (<see cref="ScannedResultItem"/>)
/// </summary>
public sealed partial class ResultNode : ReactiveObject
{

	public ResultNode(IResultItem item)
	{
		Item = item;
	}

	public IResultItem Item { get; }

	public ObservableCollection<ResultNode> Children { get; } = [];

	[Reactive]
	public partial bool IsExpanded { get; set; }

}
