// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileSortType.cs

namespace SmartImage.Lib.Hydrus.Data;

/// <summary>
/// <c>file_sort_type</c>; comments denote ascending/descending order.
/// <para><a href="https://hydrusnetwork.github.io/hydrus/developer_api.html#get_files_search_files">See</a></para>
/// </summary>
public enum HydrusFileSortType
{

	/// <summary>Smallest first/largest first</summary>
	FileSize = 0,

	/// <summary>Shortest first/longest first</summary>
	Duration = 1,

	/// <summary>Oldest first/newest first</summary>
	ImportTime = 2,

	/// <summary>N/A</summary>
	FileType = 3,

	/// <summary>N/A</summary>
	Random = 4,

	/// <summary>Slimmest first/widest first</summary>
	Width = 5,

	/// <summary>Shortest first/tallest first</summary>
	Height = 6,

	/// <summary>Tallest first/widest first</summary>
	Ratio = 7,

	/// <summary>Ascending/descending</summary>
	PixelCount = 8,

	/// <summary>Number of tags on the current tag domain; ascending/descending</summary>
	TagCount = 9,

	/// <summary>Ascending/descending</summary>
	MediaViews = 10,

	/// <summary>Ascending/descending</summary>
	MediaViewtime = 11,

	/// <summary>Smallest first/largest first</summary>
	ApproximateBitrate = 12,

	/// <summary>Audio first/silent first</summary>
	HasAudio = 13,

	/// <summary>Oldest first/newest first</summary>
	ModifiedTime = 14,

	/// <summary>Slowest first/fastest first</summary>
	Framerate = 15,

	/// <summary>Smallest first/largest first</summary>
	FrameCount = 16,

	// 17 is not documented

	/// <summary>Oldest first/newest first</summary>
	LastViewedTime = 18,

	/// <summary>Oldest first/newest first</summary>
	ArchiveTimestamp = 19,

	/// <summary>Lexicographic/reverse lexicographic</summary>
	Hash = 20,

	/// <summary>Lexicographic/reverse lexicographic</summary>
	PixelHash = 21,

	/// <summary>Lexicographic/reverse lexicographic</summary>
	Blurhash = 22,

	/// <summary>Average colour; darkest first/lightest first</summary>
	ColorLightness = 23,

	/// <summary>Average colour; greys first/colours first</summary>
	ColorChromaticMagnitude = 24,

	/// <summary>Average colour; greens first/reds first</summary>
	ColorGreenRed = 25,

	/// <summary>Average colour; blues first/yellows first</summary>
	ColorBlueYellow = 26,

	/// <summary>Average colour; red first/purple first</summary>
	ColorHue = 27

}
