using System.Collections.Generic;
using System.Threading.Tasks;
using DevBetterWeb.Core;
using DevBetterWeb.Core.Entities;
using DevBetterWeb.Core.Exceptions;
using DevBetterWeb.Core.Interfaces;
using DevBetterWeb.Core.Specs;
using DevBetterWeb.Infrastructure.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DevBetterWeb.Web.Pages.User.MyProfile;

[Authorize(Roles = AuthConstants.Roles.ADMINISTRATORS_MEMBERS_ALUMNI)]
public class ShippingAddressModel : PageModel
{
	[BindProperty]
	public UserShippingAddressUpdateModel ShippingAddress { get; set; } = new();

	public string UserId { get; private set; } = string.Empty;

	public IEnumerable<SelectListItem> Countries => CountryOptions.ToSelectList(ShippingAddress.Country);

	private readonly UserManager<ApplicationUser> _userManager;
	private readonly IMemberRegistrationService _memberRegistrationService;
	private readonly IRepository<Member> _memberRepository;

	public ShippingAddressModel(UserManager<ApplicationUser> userManager,
			IMemberRegistrationService memberRegistrationService,
			IRepository<Member> memberRepository)
	{
		_userManager = userManager;
		_memberRegistrationService = memberRegistrationService;
		_memberRepository = memberRepository;
	}

	public async Task OnGetAsync()
	{
		var applicationUser = await GetCurrentUserAsync();
		UserId = applicationUser.Id;

		var member = await _memberRepository.FirstOrDefaultAsync(new MemberByUserIdSpec(applicationUser.Id))
			?? await _memberRegistrationService.RegisterMemberAsync(applicationUser.Id);

		ShippingAddress = new UserShippingAddressUpdateModel(member);
	}

	public async Task<IActionResult> OnPostAsync()
	{
		var applicationUser = await GetCurrentUserAsync();
		UserId = applicationUser.Id;

		if (!ModelState.IsValid) return Page();

		var member = await _memberRepository.FirstOrDefaultAsync(new MemberByUserIdSpec(applicationUser.Id));
		if (member is null) throw new MemberNotFoundException(applicationUser.Id);

		// Blank optional fields are stored as empty strings: EF reads an owned type with null columns back as null.
		string street = Clean(ShippingAddress.Street);
		member.UpdateShippingAddress(street,
			Clean(ShippingAddress.City),
			Clean(ShippingAddress.State),
			Clean(ShippingAddress.PostalCode),
			Clean(ShippingAddress.Country));
		// Keep the legacy free-text address in step; changing it notifies admins. A blank street is
		// stored as null so that saving only City and Country does not look like an address change.
		member.UpdateAddress(street.Length == 0 ? null : street);

		await _memberRepository.UpdateAsync(member);

		return RedirectToPage("./Index");
	}

	private async Task<ApplicationUser> GetCurrentUserAsync()
	{
		var userName = User.Identity?.Name ?? string.Empty;
		var applicationUser = await _userManager.FindByNameAsync(userName);
		return applicationUser ?? throw new UserNotFoundException(userName);
	}

	private static string Clean(string? value) => value?.Trim() ?? string.Empty;
}
