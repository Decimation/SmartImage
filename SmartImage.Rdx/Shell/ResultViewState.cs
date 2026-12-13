// Author: Deci | Project: SmartImage.Rdx | Name: ResultViewState.cs
// Date: 2026/03/21 @ 14:03:16

using System.Collections.Concurrent;
using SmartImage.Lib.Engines.Results;
using SmartImage.Rdx.Commands.Search;
using Spectre.Console;

namespace SmartImage.Rdx.Shell;

public class ResultViewState
{

	public SpcTable Table { get; }

	public ConcurrentDictionary<IResultItem, SelectionPrompt<string>> Commands { get; }

	private ResultViewState(SpcTable table)
	{
		Table    = table;
		Commands = new ConcurrentDictionary<IResultItem, SelectionPrompt<string>>();
	}

	public static ResultViewState Create(SearchResult result)
	{
		var fullRows = result.GetFullRows();

		var table = SearchCommand.CreateResultTable();

		foreach (var row in fullRows) {
			table.AddRow(row);
		}


		return new ResultViewState(table);
	}

}