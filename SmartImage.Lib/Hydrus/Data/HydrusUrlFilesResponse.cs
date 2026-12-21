using System;
using System.Collections.Generic;
using System.Text;

namespace SmartImage.Lib.Hydrus.Data;

public class HydrusUrlFilesResponse
{

	public string NormalisedUrl { get; set; }

	public HydrusUrlFileStatus[] UrlFileStatuses { get; set; }

}

public class HydrusUrlFileStatus
{

	public HydrusFileStatus Status { get; set; }

	public string Hash { get; set; }

	public string Note { get; set; }

	public override string ToString()
	{
		return $"{nameof(Status)}: {Status}, {nameof(Hash)}: {Hash}, {nameof(Note)}: {Note}";
	}

}