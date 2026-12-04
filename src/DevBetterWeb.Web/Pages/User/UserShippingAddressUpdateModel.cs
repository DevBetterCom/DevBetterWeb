using System.ComponentModel.DataAnnotations;
using DevBetterWeb.Core.Entities;
using DevBetterWeb.Infrastructure.Data.Config;

namespace DevBetterWeb.Web.Pages.User;

public class UserShippingAddressUpdateModel
{
	[Display(Name = "Street Address")]
	[StringLength(500)]
	public string? Street { get; set; }

	[Required]
	[StringLength(DataConfigConstants.NAME_COLUMN_WIDTH)]
	public string? City { get; set; }

	[Display(Name = "State / Province / Region")]
	[StringLength(DataConfigConstants.NAME_COLUMN_WIDTH)]
	public string? State { get; set; }

	[Display(Name = "Postal Code")]
	[StringLength(12)]
	public string? PostalCode { get; set; }

	[Required(ErrorMessage = "Please choose a country from the list.")]
	[Iso3166Country]
	public string? Country { get; set; }

	public UserShippingAddressUpdateModel()
	{
	}

	public UserShippingAddressUpdateModel(Member member)
	{
		var address = member.ShippingAddress;
		if (address is null)
		{
			// Members who saved only the legacy free-text address keep it as their street.
			Street = member.Address;
			return;
		}

		Street = address.Street;
		City = address.City;
		State = address.State;
		PostalCode = address.PostalCode;
		// Legacy free-text countries that match no ISO 3166 country leave the list unselected.
		Country = CountryOptions.Normalize(address.Country);
	}
}
