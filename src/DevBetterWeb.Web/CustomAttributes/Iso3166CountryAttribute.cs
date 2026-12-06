using System.ComponentModel.DataAnnotations;

namespace DevBetterWeb.Web;

/// <summary>
/// Accepts an empty value (use [Required] to demand one) or an ISO 3166 country name.
/// </summary>
public class Iso3166CountryAttribute : ValidationAttribute
{
	public Iso3166CountryAttribute() : base("Please choose a country from the list.")
	{
	}

	public override bool IsValid(object? value)
	{
		var country = value as string;
		return string.IsNullOrWhiteSpace(country) || CountryOptions.IsValid(country);
	}
}
