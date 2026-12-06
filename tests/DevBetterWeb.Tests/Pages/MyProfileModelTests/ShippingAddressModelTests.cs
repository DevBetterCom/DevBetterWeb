using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using DevBetterWeb.Core.Entities;
using DevBetterWeb.Core.Events;
using DevBetterWeb.Core.Exceptions;
using DevBetterWeb.Core.Interfaces;
using DevBetterWeb.Core.Specs;
using DevBetterWeb.Infrastructure.Identity.Data;
using DevBetterWeb.Web.Pages.User;
using DevBetterWeb.Web.Pages.User.MyProfile;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NSubstitute;
using NSubstitute.ReturnsExtensions;
using Xunit;

namespace DevBetterWeb.Tests.Pages.MyProfileModelTests;

public class ShippingAddressModelTests
{
	private const string UserName = "member@example.com";
	private const string UserId = MemberHelpers.TEST_USER_ID;

	private readonly IRepository<Member> _memberRepository = Substitute.For<IRepository<Member>>();
	private readonly IMemberRegistrationService _registrationService = Substitute.For<IMemberRegistrationService>();
	private readonly UserManager<ApplicationUser> _userManager = UserManagerHelpers.CreateSubstitute();
	private readonly Member _member = MemberHelpers.CreateWithInternalConstructor();
	private readonly ShippingAddressModel _pageModel;

	public ShippingAddressModelTests()
	{
		_userManager.FindByNameAsync(UserName).Returns(new ApplicationUser { Id = UserId, UserName = UserName });
		_memberRepository.FirstOrDefaultAsync(Arg.Any<MemberByUserIdSpec>(), Arg.Any<CancellationToken>())
			.Returns(_member);

		_pageModel = new ShippingAddressModel(_userManager, _registrationService, _memberRepository);
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, UserName)], "Test"));
		_pageModel.PageContext = new PageContext { HttpContext = new DefaultHttpContext { User = user } };
	}

	[Fact]
	public async Task OnGetLoadsStoredShippingAddress()
	{
		_member.UpdateShippingAddress("1 Main St", "Kent", "OH", "44240", "United States of America", false);

		await _pageModel.OnGetAsync();

		Assert.Equal(UserId, _pageModel.UserId);
		Assert.Equal("Kent", _pageModel.ShippingAddress.City);
		Assert.Equal("United States of America", _pageModel.ShippingAddress.Country);
		Assert.Contains(_pageModel.Countries, item => item.Selected && item.Value == "United States of America");
	}

	[Fact]
	public async Task OnGetRegistersMemberGivenNoMemberRecord()
	{
		_memberRepository.FirstOrDefaultAsync(Arg.Any<MemberByUserIdSpec>(), Arg.Any<CancellationToken>())
			.ReturnsNull();
		_registrationService.RegisterMemberAsync(UserId).Returns(_member);

		await _pageModel.OnGetAsync();

		await _registrationService.Received(1).RegisterMemberAsync(UserId);
		Assert.Null(_pageModel.ShippingAddress.City);
	}

	[Fact]
	public async Task OnPostSavesShippingAddressWithBlankOptionalFieldsAsEmptyStrings()
	{
		_pageModel.ShippingAddress = new UserShippingAddressUpdateModel { City = " Kent ", Country = "United States of America" };

		var result = await _pageModel.OnPostAsync();

		var redirect = Assert.IsType<RedirectToPageResult>(result);
		Assert.Equal("./Index", redirect.PageName);
		Assert.NotNull(_member.ShippingAddress);
		Assert.Equal("", _member.ShippingAddress!.Street);
		Assert.Equal("Kent", _member.ShippingAddress.City);
		Assert.Equal("", _member.ShippingAddress.State);
		Assert.Equal("", _member.ShippingAddress.PostalCode);
		Assert.Equal("United States of America", _member.ShippingAddress.Country);
		Assert.Contains(_member.DomainEvents, e => e is MemberAddressUpdatedEvent);
		// A blank street leaves the legacy address empty, so no admin "home address" notice is raised.
		Assert.Null(_member.Address);
		Assert.DoesNotContain(_member.DomainEvents, e => e is MemberHomeAddressUpdatedEvent);
		await _memberRepository.Received(1).UpdateAsync(_member, Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task OnPostSavesFullShippingAddressAndLegacyAddress()
	{
		_pageModel.ShippingAddress = new UserShippingAddressUpdateModel
		{
			Street = "1 Main St",
			City = "Kent",
			State = "OH",
			PostalCode = "44240",
			Country = "United States of America"
		};

		await _pageModel.OnPostAsync();

		Assert.Equal("1 Main St", _member.ShippingAddress!.Street);
		Assert.Equal("OH", _member.ShippingAddress.State);
		Assert.Equal("44240", _member.ShippingAddress.PostalCode);
		Assert.Equal("1 Main St", _member.Address);
	}

	[Fact]
	public async Task OnPostRedisplaysFormWithoutSavingGivenInvalidModel()
	{
		_pageModel.ShippingAddress = new UserShippingAddressUpdateModel { City = "Kent" };
		_pageModel.ModelState.AddModelError("ShippingAddress.Country", "Please choose a country from the list.");

		var result = await _pageModel.OnPostAsync();

		Assert.IsType<PageResult>(result);
		Assert.Equal(UserId, _pageModel.UserId);
		Assert.Null(_member.ShippingAddress);
		await _memberRepository.DidNotReceive().UpdateAsync(Arg.Any<Member>(), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task OnPostThrowsGivenNoMemberRecord()
	{
		_memberRepository.FirstOrDefaultAsync(Arg.Any<MemberByUserIdSpec>(), Arg.Any<CancellationToken>())
			.ReturnsNull();
		_pageModel.ShippingAddress = new UserShippingAddressUpdateModel { City = "Kent", Country = "United States of America" };

		await Assert.ThrowsAsync<MemberNotFoundException>(() => _pageModel.OnPostAsync());
	}
}
