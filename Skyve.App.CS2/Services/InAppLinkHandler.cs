using Skyve.App.Interfaces;
using Skyve.App.UserInterface.Panels;
using Skyve.Domain.CS2.Paradox;

using System.Text.RegularExpressions;

namespace Skyve.App.CS2.Services;

/// <summary>
/// Opens PDX Mods links found in content, like mod descriptions or links, on their page inside Skyve.
/// </summary>
internal static class InAppLinkHandler
{
	// Mod links look like https://mods.paradoxplaza.com/mods/12345/Windows
	private static readonly Regex _modRegex = new(@"^(?:https?://)?(?:[\w-]+\.)*mods\.paradoxplaza\.com/mods/(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	// Creator links look like https://mods.paradoxplaza.com/authors/MayorCheeks/cities_skylines_2?...
	private static readonly Regex _authorRegex = new(@"^(?:https?://)?(?:[\w-]+\.)*mods\.paradoxplaza\.com/authors/([^/?#]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	public static bool TryOpen(string url)
	{
		var match = _modRegex.Match(url);

		if (match.Success)
		{
			App.Program.MainForm.TryInvoke(() => ServiceCenter.Get<IAppInterfaceService>().OpenPackagePage(new GenericPackageIdentity(Defaults.WORKSHOP_SOURCE, match.Groups[1].Value), false));

			return true;
		}

		match = _authorRegex.Match(url);

		if (match.Success)
		{
			var username = Uri.UnescapeDataString(match.Groups[1].Value);

			App.Program.MainForm.TryInvoke(() => App.Program.MainForm.PushPanel(new PC_UserPage(new PdxUser(username))));

			return true;
		}

		return false;
	}
}
