using System;
using System.Collections.Generic;
using System.Linq;
using ISO3166;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DevBetterWeb.Web;

/// <summary>
/// The ISO 3166 countries a member can choose for their shipping address.
/// Countries are stored by their ISO 3166 short name, which the map geocoder reads.
/// </summary>
public static class CountryOptions
{
	private static readonly IReadOnlyList<string> _names = Country.List
		.Select(country => country.Name)
		.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
		.ToList();

	// Common spellings found in addresses entered before the country list existed.
	private static readonly Dictionary<string, string> _aliases = new(StringComparer.OrdinalIgnoreCase)
	{
		["United States"] = "US",
		["U.S."] = "US",
		["U.S.A."] = "US",
		["United Kingdom"] = "GB",
		["UK"] = "GB",
	};

	public static IReadOnlyList<string> Names => _names;

	public static bool IsValid(string? name) =>
		!string.IsNullOrWhiteSpace(name) && _names.Contains(name.Trim(), StringComparer.Ordinal);

	/// <summary>
	/// Maps a stored country (an ISO name, a two- or three-letter code, or a known alias)
	/// to its ISO 3166 name; returns null when it does not match a country.
	/// </summary>
	public static string? Normalize(string? value)
	{
		if (string.IsNullOrWhiteSpace(value)) return null;

		string trimmed = value.Trim();
		if (_aliases.TryGetValue(trimmed, out var aliasCode))
		{
			trimmed = aliasCode;
		}

		return Country.List.FirstOrDefault(country =>
				string.Equals(country.Name, trimmed, StringComparison.OrdinalIgnoreCase) ||
				string.Equals(country.TwoLetterCode, trimmed, StringComparison.OrdinalIgnoreCase) ||
				string.Equals(country.ThreeLetterCode, trimmed, StringComparison.OrdinalIgnoreCase))
			?.Name;
	}

	public static IEnumerable<SelectListItem> ToSelectList(string? selected) =>
		_names.Select(name => new SelectListItem(name, name, string.Equals(name, selected, StringComparison.Ordinal)));
}
