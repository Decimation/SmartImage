// Author: Deci | Project: SmartImage.Lib | Name: HydrusSearchFilesQuery.cs
// Date: 2026/12/22 @ 00:12:18

using System.Text.Json;
using SmartImage.Lib.NetData.Model;

namespace SmartImage.Lib.Hydrus.Data;

/// <summary>
/// Arguments for <c>GET /get_files/search_files</c>. Unset (<c>null</c>) values are omitted, leaving the default to the client API.
/// <para><a href="https://hydrusnetwork.github.io/hydrus/developer_api.html#get_files_search_files">See</a></para>
/// </summary>
public class HydrusSearchFilesQuery : IKeyValueTuple
{

	/// <summary>
	/// Tags and system predicates, all of which must match. Prefix with <c>-</c> to negate; wildcards are supported.
	/// </summary>
	public IEnumerable<string> Tags { get; init; }

	/// <summary>
	/// OR groups: at least one tag of each group must match, in addition to <see cref="Tags"/>.
	/// </summary>
	public IEnumerable<IEnumerable<string>> OrTags { get; init; }

#region File domain

	/// <summary>
	/// File domain to search. Mutually exclusive with <see cref="FileServiceKeys"/>.
	/// </summary>
	public string FileServiceKey { get; init; }

	/// <summary>
	/// Union of file domains to search. Mutually exclusive with <see cref="FileServiceKey"/>.
	/// </summary>
	public IEnumerable<string> FileServiceKeys { get; init; }

	/// <summary>
	/// "Deleted from this file domain" to search. Mutually exclusive with <see cref="DeletedFileServiceKeys"/>.
	/// </summary>
	public string DeletedFileServiceKey { get; init; }

	/// <summary>
	/// Union of "deleted from this file domain" to search. Mutually exclusive with <see cref="DeletedFileServiceKey"/>.
	/// </summary>
	public IEnumerable<string> DeletedFileServiceKeys { get; init; }

#endregion

	/// <summary>
	/// Tag domain to search.
	/// </summary>
	public string TagServiceKey { get; init; }

	public bool IncludeCurrentTags { get; init; } = true;

	public bool IncludePendingTags { get; init; } = true;

	public HydrusFileSortType FileSortType { get; init; } = HydrusFileSortType.ImportTime;

	/// <summary>
	/// <c>true</c> for ascending, <c>false</c> for descending. The API documentation is contradictory about the default,
	/// so set this explicitly if order matters.
	/// </summary>
	public bool? FileSortAsc { get; init; }

	public bool ReturnFileIds { get; init; } = true;

	public bool ReturnHashes { get; init; }

	public IEnumerable<(string Name, object Value)> ToKeyValues()
	{
		// OR predicates are lists nested within the tag list
		List<object> tags = [.. Tags ?? [], .. OrTags ?? []];

		yield return ("tags", ToJson(tags));

		if (!String.IsNullOrWhiteSpace(FileServiceKey))
			yield return ("file_service_key", FileServiceKey);

		if (FileServiceKeys != null)
			yield return ("file_service_keys", ToJson(FileServiceKeys));

		if (!String.IsNullOrWhiteSpace(DeletedFileServiceKey))
			yield return ("deleted_file_service_key", DeletedFileServiceKey);

		if (DeletedFileServiceKeys != null)
			yield return ("deleted_file_service_keys", ToJson(DeletedFileServiceKeys));

		if (!String.IsNullOrWhiteSpace(TagServiceKey))
			yield return ("tag_service_key", TagServiceKey);

		yield return ("include_current_tags", ToJson(IncludeCurrentTags));
		yield return ("include_pending_tags", ToJson(IncludePendingTags));
		yield return ("file_sort_type", (int) FileSortType);

		if (FileSortAsc is { } asc)
			yield return ("file_sort_asc", ToJson(asc));

		yield return ("return_file_ids", ToJson(ReturnFileIds));
		yield return ("return_hashes", ToJson(ReturnHashes));

		static string ToJson<T>(T value) => JsonSerializer.Serialize(value, HydrusClient.HydrusOptions);
	}

}