using System.ComponentModel.DataAnnotations;
using System.Diagnostics.Metrics;
using DevBetterWeb.Core.Entities;
using DevBetterWeb.Infrastructure.Data.Config;

namespace DevBetterWeb.Web.Pages.User;

public class UserPersonalUpdateModel
{
	/// <summary>The properties that make up the shipping address.</summary>
	public static readonly string[] ShippingAddressFields =
	[
		nameof(Address),
		nameof(City),
		nameof(State),
		nameof(Country),
		nameof(PostalCode),
	];

	[Required]
	public string? FirstName { get; set; }
	[Required]
	public string? LastName { get; set; }
	[Required]
	[StringLength(500)]
	public string? Address { get; set; }
	[Required]
	[StringLength(DataConfigConstants.NAME_COLUMN_WIDTH)]
	public string? City { get; set; }
	[StringLength(DataConfigConstants.NAME_COLUMN_WIDTH)]
	public string? State { get; set; }
	[Required]
	[StringLength(DataConfigConstants.NAME_COLUMN_WIDTH)]
	public string? Country { get; set; }
	[Required]
	[StringLength(12)]
	public string? PostalCode { get; set; }
	[Range(1, 31)]
	[BirthdayDay]
	public int? BirthdayDay { get; set; }
	[Range(1, 12)]
	public int? BirthdayMonth { get; set; }
	public string? UserId { get; set; }
	public string? Email { get; set; }
	public string? AboutInfo { get; set; }
	public string? PEFriendCode { get; set; }
	public string? PEUsername { get; set; }
	[ValidDiscordUsername]
	public string? DiscordUsername { get; set; }

	public UserPersonalUpdateModel()
	{

	}

	public UserPersonalUpdateModel(Member member)
	{
		UserId = member.UserId;
		AboutInfo = member.AboutInfo;
		FirstName = member.FirstName;
		LastName = member.LastName;
		Address = member.Address;
		if (member.ShippingAddress != null)
		{
			Address = member.ShippingAddress.Street;
			City = member.ShippingAddress.City;
			Country = member.ShippingAddress.Country;
			State = member.ShippingAddress.State;
			PostalCode = member.ShippingAddress.PostalCode;
		}
		BirthdayDay = member.Birthday?.Day;
		BirthdayMonth = member.Birthday?.Month;
		Email = member.Email;
		PEFriendCode = member.PEFriendCode;
		PEUsername = member.PEUsername;
		DiscordUsername = member.DiscordUsername;
	}
}
