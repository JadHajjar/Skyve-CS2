using Extensions;

using PDX.SDK.Contracts.Service.Mods.Results;

using Skyve.Domain.CS2.Utilities;
using Skyve.Domain.Systems;

using System;
using System.Collections.Generic;
using System.Drawing;

namespace Skyve.Domain.CS2.Content;

public class Playset : IPlayset
{
	public Playset()
	{
	}

	public Playset(PDX.SDK.Contracts.Service.Mods.Models.Playset playset)
	{
		Id = playset.Id;
		Name = playset.Name;
		ModCount = playset.ModsCount;
		ModSize = playset.ModsSize;
		DateUpdated = playset.Updated ?? DateTime.MinValue;
		ThumbnailUrl = playset.DisplayImagePath;
		Ownership = (PlaysetOwnership)(int)playset.Ownership;
		KeepModsDownloaded = playset.KeepModsDownloaded;
		Version = playset.Version;
		PreferredVersion = playset.PreferredVersion;
		Description = playset.Description;
		DateCreated = playset.Created ?? DateTime.MinValue;
		State = playset.State;
		OnlineInfo =playset.State == PDX.SDK.Contracts.Service.Mods.Enums.PlaysetState.Public ? new SharedPlayset(playset) : null;
	}

	public Playset(ICreatePlaysetResult createdPlayset)
	{
		Id = createdPlayset.Id;
		Name = createdPlayset.Name;
	}

	public string? Id { get; }
	public string? Name { get; set; }
	public DateTime DateUpdated { get; }
	public int ModCount { get; set; }
	public ulong ModSize { get; set; }
	/// <summary>
	/// The playset's cover, set through the SDK. Usually a URL, a local file path while the cover is not synced
	/// (e.g. offline), or the uploaded file's name until the next sync after a new cover was uploaded.
	/// </summary>
	public string? ThumbnailUrl { get; set; }
	public PlaysetOwnership Ownership { get; }
	public IOnlinePlayset? OnlineInfo { get; }
	public bool KeepModsDownloaded { get; set; } = true;
	public string? Version { get; set; }
	public string? PreferredVersion { get; set; }
	public string? Description { get; set; }
	public DateTime DateCreated { get; }
	public PDX.SDK.Contracts.Service.Mods.Enums.PlaysetState State { get; }

	/// <summary>
	/// The playset was banned or removed by its creator, it no longer gets updates.
	/// </summary>
	public bool IsUnavailable => State is PDX.SDK.Contracts.Service.Mods.Enums.PlaysetState.DisabledByManager or PDX.SDK.Contracts.Service.Mods.Enums.PlaysetState.RemovedByUser;

	public override bool Equals(object? obj)
	{
		return obj is IPlayset playset &&
			   Id == playset.Id;
	}

	public override int GetHashCode()
	{
		return 2108858624 + EqualityComparer<string?>.Default.GetHashCode(Id);
	}

	public bool GetThumbnail(IImageService imageService, out Bitmap? thumbnail, out string? thumbnailUrl)
	{
		if (Id is null)
		{
			thumbnail = null;
			thumbnailUrl = null;
			return false;
		}

		thumbnail = null;
		thumbnailUrl = null;

		if (string.IsNullOrWhiteSpace(ThumbnailUrl))
		{
			return true;
		}

		// The cached image is named after the cover so that a new cover is downloaded again,
		// and it is prefixed so it never matches the cached thumbnails of a mod with the same id
		var cacheId = $"Playset_{Id}_{GetStableHash(ThumbnailUrl!)}";

		if (CrossIO.FileExists(ThumbnailUrl))
		{
			thumbnail = DomainUtils.GetThumbnail(imageService, ThumbnailUrl, null, cacheId);
		}
		else if (IsWebUrl(ThumbnailUrl))
		{
			thumbnailUrl = ThumbnailUrl;
			thumbnail = DomainUtils.GetThumbnail(imageService, null, thumbnailUrl, cacheId);
		}

		return true;
	}

	public static bool IsWebUrl(string? value)
	{
		return Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
	}

	private static string GetStableHash(string value)
	{
		// FNV-1a, stable across sessions unlike string.GetHashCode
		unchecked
		{
			var hash = 2166136261;

			foreach (var c in value)
			{
				hash = (hash ^ c) * 16777619;
			}

			return hash.ToString("x8");
		}
	}

	public static bool operator ==(Playset? left, Playset? right)
	{
		return left?.Id == right?.Id;
	}

	public static bool operator !=(Playset? left, Playset? right)
	{
		return !(left?.Id == right?.Id);
	}
}