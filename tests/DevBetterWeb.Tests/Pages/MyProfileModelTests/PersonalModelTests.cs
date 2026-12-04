using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using DevBetterWeb.Core.Entities;
using DevBetterWeb.Core.Interfaces;
using DevBetterWeb.Core.Specs;
using DevBetterWeb.Infrastructure.Identity.Data;
using DevBetterWeb.Web.Pages.User;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NSubstitute;
using Xunit;

namespace DevBetterWeb.Tests.Pages.MyProfileModelTests;

public class PersonalModelTests
{
	private const string UserName = "member@example.com";

	private readonly IRepository<Member> _memberRepository = Substitute.For<IRepository<Member>>();
	private readonly UserManager<ApplicationUser> _userManager = UserManagerHelpers.CreateSubstitute();
	private readonly Member _member = MemberHelpers.CreateWithInternalConstructor();
	private readonly MyProfilePersonalModel _pageModel;

	public PersonalModelTests()
	{
		_userManager.FindByNameAsync(UserName)
			.Returns(new ApplicationUser { Id = MemberHelpers.TEST_USER_ID, UserName = UserName });
		_memberRepository.FirstOrDefaultAsync(Arg.Any<MemberByUserIdSpec>(), Arg.Any<CancellationToken>())
			.Returns(_member);

		// AppDbContext is unused by OnPost.
		_pageModel = new MyProfilePersonalModel(_userManager, Substitute.For<IMemberRegistrationService>(), _memberRepository, null!);
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, UserName)], "Test"));
		_pageModel.PageContext = new PageContext { HttpContext = new DefaultHttpContext { User = user } };
	}

	[Fact]
	public async Task OnPostSavesPersonalInfoWithoutTouchingShippingAddress()
	{
		_member.UpdateShippingAddress("1 Main St", "Kent", "OH", "44240", "United States of America", false);
		_member.UpdateAddress("1 Main St", false);
		_pageModel.UserPersonalUpdateModel = new UserPersonalUpdateModel { FirstName = "Kajan", LastName = "Smith" };
		// Mirrors what model binding reports for the shared model's [Required] address fields, which the form no longer posts.
		foreach (var field in new[] { "Address", "City", "Country", "PostalCode" })
		{
			_pageModel.ModelState.AddModelError($"UserPersonalUpdateModel.{field}", $"The {field} field is required.");
		}

		await _pageModel.OnPost();

		Assert.Equal("Kajan", _member.FirstName);
		Assert.Equal("1 Main St", _member.Address);
		Assert.Equal("Kent", _member.ShippingAddress!.City);
		Assert.Equal("United States of America", _member.ShippingAddress.Country);
		await _memberRepository.Received(1).UpdateAsync(_member, Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task OnPostDoesNotSaveGivenInvalidPersonalInfo()
	{
		_pageModel.UserPersonalUpdateModel = new UserPersonalUpdateModel { LastName = "Smith" };
		_pageModel.ModelState.AddModelError("UserPersonalUpdateModel.FirstName", "The FirstName field is required.");

		await _pageModel.OnPost();

		await _memberRepository.DidNotReceive().UpdateAsync(Arg.Any<Member>(), Arg.Any<CancellationToken>());
	}
}
