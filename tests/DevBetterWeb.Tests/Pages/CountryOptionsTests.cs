using System;
using System.Linq;
using DevBetterWeb.Web;
using Xunit;

namespace DevBetterWeb.Tests.Pages;

public class CountryOptionsTests
{
	[Fact]
	public void ListsEveryIso3166CountrySortedByName()
	{
		Assert.Equal(ISO3166.Country.List.Length, CountryOptions.Names.Count);
		Assert.Equal(CountryOptions.Names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase), CountryOptions.Names);
	}

	[Theory]
	[InlineData("United States of America", true)]
	[InlineData("Sri Lanka", true)]
	[InlineData("USA", false)]
	[InlineData("Atlantis", false)]
	[InlineData("", false)]
	[InlineData(null, false)]
	public void IsValidAcceptsOnlyIsoCountryNames(string? value, bool expected)
	{
		Assert.Equal(expected, CountryOptions.IsValid(value));
	}

	[Theory]
	[InlineData("United States of America", "United States of America")]
	[InlineData("united states of america", "United States of America")]
	[InlineData("US", "United States of America")]
	[InlineData("usa", "United States of America")]
	[InlineData("United States", "United States of America")]
	[InlineData(" UK ", "United Kingdom of Great Britain and Northern Ireland")]
	[InlineData("EG", "Egypt")]
	[InlineData("LKA", "Sri Lanka")]
	public void NormalizeMapsStoredValuesToIsoNames(string stored, string expected)
	{
		Assert.Equal(expected, CountryOptions.Normalize(stored));
	}

	[Theory]
	[InlineData("Atlantis")]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData(null)]
	public void NormalizeReturnsNullForUnknownValues(string? stored)
	{
		Assert.Null(CountryOptions.Normalize(stored));
	}

	[Fact]
	public void ToSelectListSelectsOnlyTheGivenCountry()
	{
		var items = CountryOptions.ToSelectList("Egypt").ToList();

		var selected = Assert.Single(items, item => item.Selected);
		Assert.Equal("Egypt", selected.Value);
	}
}
