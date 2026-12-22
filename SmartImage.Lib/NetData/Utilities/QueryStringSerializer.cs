// Author: Deci | Project: SmartImage.Lib | Name: QueryStringSerializer.cs
// Date: 2026/12/21

using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Flurl.Http.Configuration;

namespace SmartImage.Lib.NetData.Utilities;

/// <summary>
/// How collection-valued properties are written to the query string.
/// </summary>
public enum QueryArrayFormat
{

	/// <summary>
	/// <c>ids=[1,2,3]</c> (URL-encoded JSON; the format the Hydrus API expects)
	/// </summary>
	Json,

	/// <summary>
	/// <c>ids=1&amp;ids=2&amp;ids=3</c>
	/// </summary>
	Repeat,

	/// <summary>
	/// <c>ids=1,2,3</c>
	/// </summary>
	Comma,

}

/// <summary>
/// <see cref="ISerializer"/> that converts between objects and URL query strings (<c>a=1&amp;b=2</c>).
/// </summary>
/// <remarks>
/// Objects are first projected through <see cref="System.Text.Json"/> using <see cref="Options"/>,
/// so naming policies, <c>[JsonPropertyName]</c>, <c>[JsonIgnore]</c>, ignore conditions, and converters all apply.
/// <list type="bullet">
/// <item>Top-level scalar properties are written as their raw value (strings unquoted).</item>
/// <item>Collections are written according to <see cref="ArrayFormat"/>.</item>
/// <item>Nested objects are written as URL-encoded JSON.</item>
/// <item><c>null</c> properties are omitted.</item>
/// </list>
/// </remarks>
[RequiresUnreferencedCode("Serialization")]
public sealed class QueryStringSerializer : ISerializer
{

	public JsonSerializerOptions Options { get; }

	public QueryArrayFormat ArrayFormat { get; init; } = QueryArrayFormat.Json;

	/// <summary>
	/// Encode spaces as <c>+</c> rather than <c>%20</c>.
	/// </summary>
	public bool EncodeSpaceAsPlus { get; init; }

	/// <summary>
	/// Whether a leading <c>?</c> is emitted by <see cref="Serialize"/>.
	/// </summary>
	public bool IncludeQuestionMark { get; init; }

	public QueryStringSerializer(JsonSerializerOptions options = null)
	{
		Options = options ?? JsonSerializerOptions.Web;
		Options.MakeReadOnly(populateMissingResolver: true);
	}

#region Serialize

	public string Serialize(object obj)
	{
		if (obj == null) {
			return String.Empty;
		}

		var node = JsonSerializer.SerializeToNode(obj, obj.GetType(), Options);

		if (node is not JsonObject jo) {
			throw new ArgumentException(
				$"Cannot serialize {obj.GetType()} to a query string: it must serialize to a JSON object " +
				$"(got {node?.GetValueKind().ToString() ?? "null"})", nameof(obj));
		}

		var sb = new StringBuilder();

		foreach (var (name, value) in jo) {
			if (value == null) {
				continue;
			}

			if (value is JsonArray arr) {
				switch (ArrayFormat) {
					case QueryArrayFormat.Repeat:
						foreach (var item in arr) {
							Append(sb, name, ToRawString(item));
						}

						continue;

					case QueryArrayFormat.Comma:
						Append(sb, name, String.Join(',', arr.Select(ToRawString)));
						continue;

					case QueryArrayFormat.Json:
					default:
						break;
				}
			}

			Append(sb, name, ToRawString(value));
		}

		if (IncludeQuestionMark && sb.Length > 0) {
			sb.Insert(0, '?');
		}

		return sb.ToString();
	}

	private void Append(StringBuilder sb, string name, string value)
	{
		if (sb.Length > 0) {
			sb.Append('&');
		}

		sb.Append(Url.Encode(name, EncodeSpaceAsPlus))
		  .Append('=')
		  .Append(Url.Encode(value ?? String.Empty, EncodeSpaceAsPlus));
	}

	/// <summary>
	/// Strings are written without quotes; everything else as compact JSON.
	/// </summary>
	private static string ToRawString(JsonNode node)
	{
		return node switch
		{
			null                                                      => String.Empty,
			JsonValue v when v.GetValueKind() == JsonValueKind.String => v.GetValue<string>(),
			_                                                         => node.ToJsonString(),
		};
	}

#endregion

#region Deserialize

	public T Deserialize<T>(string s)
	{
		var typeInfo = Options.GetTypeInfo(typeof(T));
		var obj      = new JsonObject();

		foreach (var (name, values) in Parse(s)) {
			var elemType = GetMemberType(typeInfo, name);

			if (values.Count > 1) {
				// Repeated key -> array
				var itemType = GetElementType(elemType);
				obj[name] = new JsonArray(values.Select(v => ToNode(v, itemType)).ToArray());
			}
			else {
				obj[name] = ToNode(values[0], elemType);
			}
		}

		return obj.Deserialize<T>(Options);
	}

	public T Deserialize<T>(Stream stream)
	{
		using var sr = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
		return Deserialize<T>(sr.ReadToEnd());
	}

	/// <summary>
	/// Parses a query string into decoded (name, values) pairs, preserving order.
	/// </summary>
	public IEnumerable<(string Name, List<string> Values)> Parse(string s)
	{
		var result = new List<(string Name, List<string> Values)>();

		if (String.IsNullOrEmpty(s)) {
			return result;
		}

		// Accept full URLs as well as bare query strings
		int q = s.IndexOf('?');

		if (q >= 0) {
			s = s[(q + 1)..];
		}

		int frag = s.IndexOf('#');

		if (frag >= 0) {
			s = s[..frag];
		}

		var index = new Dictionary<string, List<string>>(StringComparer.Ordinal);

		foreach (var pair in s.Split('&', StringSplitOptions.RemoveEmptyEntries)) {
			int    eq    = pair.IndexOf('=');
			string name  = Url.Decode(eq < 0 ? pair : pair[..eq], true);
			string value = eq < 0 ? String.Empty : Url.Decode(pair[(eq + 1)..], true);

			if (!index.TryGetValue(name, out var list)) {
				index[name] = list = [];
				result.Add((name, list));
			}

			list.Add(value);
		}

		return result;
	}

	/// <summary>
	/// Converts a raw query value to a <see cref="JsonNode"/>, using the target member type (if known)
	/// to decide whether to treat it as a JSON literal or a plain string.
	/// </summary>
	private JsonNode ToNode(string value, Type targetType)
	{
		var t = targetType == null ? null : Nullable.GetUnderlyingType(targetType) ?? targetType;

		if (t    == typeof(string)   || t == typeof(char)           || t == typeof(Guid) || t == typeof(Uri)
		    || t == typeof(DateTime) || t == typeof(DateTimeOffset) || t == typeof(TimeSpan)) {
			return JsonValue.Create(value);
		}

		if (t is { IsEnum: true }) {
			// Could be numeric or named depending on converters
			return Int64.TryParse(value, out var n) ? JsonValue.Create(n) : JsonValue.Create(value);
		}

		// Collection target with a non-JSON value: support comma-separated lists
		if (!value.StartsWith('[') && GetElementType(t) is { } itemType) {
			var parts = value.Length == 0 ? [] : value.Split(',');
			return new JsonArray(parts.Select(p => ToNode(p, itemType)).ToArray());
		}

		// Numbers, bools, arrays, objects, null
		try {
			return JsonNode.Parse(value);
		}
		catch (JsonException) {
			return JsonValue.Create(value);
		}
	}

	private Type GetMemberType(JsonTypeInfo typeInfo, string name)
	{
		switch (typeInfo.Kind) {
			case JsonTypeInfoKind.Object:
				var cmp = Options.PropertyNameCaseInsensitive
					          ? StringComparison.OrdinalIgnoreCase
					          : StringComparison.Ordinal;

				return typeInfo.Properties.FirstOrDefault(p => String.Equals(p.Name, name, cmp))?.PropertyType;

			case JsonTypeInfoKind.Dictionary: return typeInfo.ElementType;

			default: return null;
		}
	}

	private Type GetElementType(Type t)
	{
		if (t == null || t == typeof(string)) {
			return null;
		}

		var ti = Options.GetTypeInfo(t);
		return ti.Kind == JsonTypeInfoKind.Enumerable ? ti.ElementType : null;
	}

#endregion

}