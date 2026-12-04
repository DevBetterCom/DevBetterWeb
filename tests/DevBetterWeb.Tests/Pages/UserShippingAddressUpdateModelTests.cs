using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using DevBetterWeb.Web.Pages.User;
using Xunit;

namespace DevBetterWeb.Tests.Pages;

public class UserShippingAddressUpdateModelTests
{
	private static List<ValidationResult> Validate(UserShippingAddressUpdateModel model)
	{
		var results = new List<ValidationResult>();
		Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
		return results;
	}

	[Fact]
	public void AcceptsCityAndCountryAlone()
	{
		var model = new UserShippingAddressUpdateModel { City = "Kent", Country = "United States of America" };

		Assert.Empty(Validate(model));
	}

	[Fact]
	public void AcceptsValuesAtTheColumnWidths()
	{
		var model = new UserShippingAddressUpdateModel
		{
			Street = new string('a', 500),
			City = new string('a', 100),
			State = new string('a', 100),
			PostalCode = new string('a', 12),
			Country = "Egypt"
		};

		Assert.Empty(Validate(model));
	}

	[Theory]
	[InlineData(nameof(UserShippingAddressUpdateModel.City))]
	[InlineData(nameof(UserShippingAddressUpdateModel.Country))]
	public void RequiresCityAndCountry(string field)
	{
		var model = new UserShippingAddressUpdateModel { City = "Kent", Country = "United States of America" };
		typeof(UserShippingAddressUpdateModel).GetProperty(field)!.SetValue(model, "");

		var error = Assert.Single(Validate(model));

		Assert.Contains(field, error.MemberNames);
	}

	[Theory]
	[InlineData("USA")]
	[InlineData("Atlantis")]
	public void RejectsACountryNotInTheIsoList(string country)
	{
		var model = new UserShippingAddressUpdateModel { City = "Kent", Country = country };

		var error = Assert.Single(Validate(model));

		Assert.Contains(nameof(UserShippingAddressUpdateModel.Country), error.MemberNames);
	}

	[Theory]
	[InlineData(nameof(UserShippingAddressUpdateModel.Street), 501)]
	[InlineData(nameof(UserShippingAddressUpdateModel.City), 101)]
	[InlineData(nameof(UserShippingAddressUpdateModel.State), 101)]
	[InlineData(nameof(UserShippingAddressUpdateModel.PostalCode), 13)]
	public void RejectsValuesOverTheColumnWidths(string field, int length)
	{
		var model = new UserShippingAddressUpdateModel { City = "Kent", Country = "United States of America" };
		typeof(UserShippingAddressUpdateModel).GetProperty(field)!.SetValue(model, new string('a', length));

		var error = Assert.Single(Validate(model));

		Assert.Contains(field, error.MemberNames);
	}

	[Fact]
	public void MapsStoredShippingAddressNormalizingCountry()
	{
		var member = MemberHelpers.CreateWithInternalConstructor();
		member.UpdateShippingAddress("1 Main St", "Kent", "OH", "44240", "USA", false);

		var model = new UserShippingAddressUpdateModel(member);

		Assert.Equal("1 Main St", model.Street);
		Assert.Equal("Kent", model.City);
		Assert.Equal("OH", model.State);
		Assert.Equal("44240", model.PostalCode);
		Assert.Equal("United States of America", model.Country);
	}

	[Fact]
	public void LeavesCountryEmptyGivenUnrecognizedStoredCountry()
	{
		var member = MemberHelpers.CreateWithInternalConstructor();
		member.UpdateShippingAddress("1 Main St", "Kent", "OH", "44240", "Ohio, USA", false);

		var model = new UserShippingAddressUpdateModel(member);

		Assert.Null(model.Country);
	}

	[Fact]
	public void UsesLegacyAddressAsStreetGivenNoShippingAddress()
	{
		var member = MemberHelpers.CreateWithInternalConstructor();
		member.UpdateAddress("1 Main St, Kent OH", false);

		var model = new UserShippingAddressUpdateModel(member);

		Assert.Equal("1 Main St, Kent OH", model.Street);
		Assert.Null(model.City);
		Assert.Null(model.Country);
	}
}
