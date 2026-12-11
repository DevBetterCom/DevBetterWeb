using System.Collections.Generic;
using System.Security.Claims;
using DevBetterWeb.Core;
using DevBetterWeb.Web.CustomAttributes;
using DevBetterWeb.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Shouldly;
using Xunit;

namespace DevBetterWeb.UnitTests.Web.CustomAttributes;

public class UploaderApiAuthorizationFilterTests
{
	private const string ValidKey = "s3cr3t-Uploader-Key-0123456789abcdef";

	[Fact]
	public void Returns_Unauthorized_When_Config_Empty_And_Header_Missing()
	{
		var context = RunFilter(configuredKey: "", headerKey: null);

		context.Result.ShouldBeOfType<UnauthorizedResult>();
	}

	[Fact]
	public void Returns_Unauthorized_When_Config_Empty_And_Header_Empty()
	{
		var context = RunFilter(configuredKey: "", headerKey: "");

		context.Result.ShouldBeOfType<UnauthorizedResult>();
	}

	[Fact]
	public void Returns_Unauthorized_When_Config_Null_And_Header_Missing()
	{
		var context = RunFilter(configuredKey: null!, headerKey: null);

		context.Result.ShouldBeOfType<UnauthorizedResult>();
	}

	[Fact]
	public void Returns_Unauthorized_When_Config_Is_Placeholder_Even_If_Header_Matches()
	{
		var context = RunFilter(configuredKey: ApiSettings.PlaceholderApiKey, headerKey: ApiSettings.PlaceholderApiKey);

		context.Result.ShouldBeOfType<UnauthorizedResult>();
	}

	[Fact]
	public void Allows_Request_When_Header_Matches_Configured_Key()
	{
		var context = RunFilter(configuredKey: ValidKey, headerKey: ValidKey);

		context.Result.ShouldBeNull();
	}

	[Fact]
	public void Returns_Unauthorized_When_Header_Sent_Twice_With_Valid_Key()
	{
		var httpContext = new DefaultHttpContext();
		httpContext.Request.Headers[Constants.ConfigKeys.ApiKey] = new StringValues([ValidKey, ValidKey]);
		var context = RunFilter(ValidKey, httpContext);

		context.Result.ShouldBeOfType<UnauthorizedResult>();
	}

	[Fact]
	public void Returns_Unauthorized_When_Header_Differs_Only_By_Case()
	{
		var context = RunFilter(configuredKey: ValidKey, headerKey: ValidKey.ToUpperInvariant());

		context.Result.ShouldBeOfType<UnauthorizedResult>();
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("wrong-key")]
	[InlineData(ValidKey + "x")]
	public void Returns_Unauthorized_When_Header_Missing_Or_Wrong(string? headerKey)
	{
		var context = RunFilter(configuredKey: ValidKey, headerKey: headerKey);

		context.Result.ShouldBeOfType<UnauthorizedResult>();
	}

	[Theory]
	[InlineData("")]
	[InlineData(ApiSettings.PlaceholderApiKey)]
	[InlineData(ValidKey)]
	public void Allows_Request_When_User_Has_Allowed_Role_Without_Valid_Key(string configuredKey)
	{
		var context = RunFilter(configuredKey, headerKey: null, userRoles: [AuthConstants.Roles.ADMINISTRATORS],
			allowedRoles: [AuthConstants.Roles.ADMINISTRATORS]);

		context.Result.ShouldBeNull();
	}

	[Fact]
	public void Returns_Unauthorized_When_User_Role_Not_Allowed_And_Key_Missing()
	{
		var context = RunFilter(configuredKey: "", headerKey: null, userRoles: [AuthConstants.Roles.MEMBERS],
			allowedRoles: [AuthConstants.Roles.ADMINISTRATORS]);

		context.Result.ShouldBeOfType<UnauthorizedResult>();
	}

	[Theory]
	[InlineData(null, false)]
	[InlineData("", false)]
	[InlineData("   ", false)]
	[InlineData(ApiSettings.PlaceholderApiKey, false)]
	[InlineData(ValidKey, true)]
	public void ApiSettings_IsConfigured_Rejects_Missing_And_Placeholder_Keys(string? apiKey, bool expected)
	{
		ApiSettings.IsConfigured(apiKey).ShouldBe(expected);
	}

	private static AuthorizationFilterContext RunFilter(string configuredKey, HttpContext httpContext,
		string[]? allowedRoles = null)
	{
		var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
		var context = new AuthorizationFilterContext(actionContext, new List<IFilterMetadata>());

		var filter = new UploaderApiAuthorizationFilter(
			Options.Create(new ApiSettings { ApiKey = configuredKey }),
			allowedRoles ?? []);
		filter.OnAuthorization(context);

		return context;
	}

	private static AuthorizationFilterContext RunFilter(string configuredKey, string? headerKey,
		string[]? userRoles = null, string[]? allowedRoles = null)
	{
		var httpContext = new DefaultHttpContext();
		if (headerKey is not null)
		{
			httpContext.Request.Headers[Constants.ConfigKeys.ApiKey] = headerKey;
		}

		if (userRoles is not null)
		{
			var claims = new List<Claim>();
			foreach (var role in userRoles)
			{
				claims.Add(new Claim(ClaimTypes.Role, role));
			}
			httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
		}

		return RunFilter(configuredKey, httpContext, allowedRoles);
	}
}
