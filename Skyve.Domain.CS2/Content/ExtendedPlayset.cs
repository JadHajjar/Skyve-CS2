using Newtonsoft.Json;

using Skyve.Domain.CS2.Game;
using Skyve.Domain.Enums;
using Skyve.Domain.Systems;

using System;
using System.Drawing;
using System.IO;

namespace Skyve.Domain.CS2.Content;
public class ExtendedPlayset : ICustomPlayset
{
	public ExtendedPlayset()
	{

	}

	public ExtendedPlayset(IPlayset playset)
	{
		Playset = playset;
		Id = playset.Id;
	}

	public string? Id { get; set; }
	public DateTime DateUsed { get; set; }
	public DateTime DateCreated { get; set; }
	public PackageUsage Usage { get; set; }
	public Color? Color { get; set; }
	public bool IsFavorite { get; set; }
	public bool NoBanner { get; set; }
    public GameLaunchOptions LaunchSettings { get; set; }

	/// <summary>
	/// Local copy of the cover last uploaded from Skyve. The backend takes a while before it returns a new cover,
	/// so this copy is shown as the playset's cover until the SDK reports a different cover than <see cref="ReplacedCover"/>.
	/// </summary>
	public string? UploadedCover { get; set; }

	/// <summary>
	/// The playset's online cover from before <see cref="UploadedCover"/> was uploaded.
	/// </summary>
	public string? ReplacedCover { get; set; }

	[JsonIgnore]
	public IPlayset? Playset { get; set; }
	[JsonIgnore]
	public IOnlinePlayset? OnlineInfo { get; set; }

	/// <summary>
	/// The thumbnail is the playset's cover, which is set through the SDK (see IPlaysetManager.SetPlaysetThumbnail).
	/// </summary>
	bool ICustomPlayset.IsCustomThumbnailSet => !string.IsNullOrWhiteSpace((Playset as Playset)?.ThumbnailUrl);

	/// <summary>
	/// Thumbnails are no longer stored locally, use IPlaysetManager.SetPlaysetThumbnail to set the playset's cover.
	/// </summary>
	void ICustomPlayset.SetThumbnail(Image? image) { }

	bool IThumbnailObject.GetThumbnail(IImageService imageService, out Bitmap? thumbnail, out string? thumbnailUrl)
	{
		thumbnail = null;
		thumbnailUrl = null;

		if (NoBanner || Playset is null)
		{
			return true;
		}

		return Playset.GetThumbnail(imageService, out thumbnail, out thumbnailUrl);
	}
}
