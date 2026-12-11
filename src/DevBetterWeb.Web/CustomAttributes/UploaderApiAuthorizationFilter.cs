using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DevBetterWeb.Core;
using DevBetterWeb.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace DevBetterWeb.Web.CustomAttributes;

public class UploaderApiAuthorizationFilter : IAuthorizationFilter
{
	private readonly string _expectedApiKey;
	private readonly string[] _allowedRoles;

	public UploaderApiAuthorizationFilter(IOptions<ApiSettings> apiSettings, params string[] roles)
	{
		_expectedApiKey = apiSettings.Value.ApiKey;
		_allowedRoles = roles;
	}

	public void OnAuthorization(AuthorizationFilterContext context)
	{
		var apiKey = context.HttpContext.Request.Headers[Constants.ConfigKeys.ApiKey].ToString();
		if (IsValidApiKey(_expectedApiKey, apiKey))
		{
			return;
		}

		var user = context.HttpContext.User;
		List<string> userRoles = user.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToList();

		var result = false;
		if (userRoles.Any())
		{
			foreach (var userRole in userRoles)
			{
				if (!string.IsNullOrEmpty(userRole))
				{
					foreach (var role in _allowedRoles)
					{
						result = result || IsValidRole(userRole, role);
					}
				}
			}
		}

		if (!result)
		{
			context.Result = new UnauthorizedResult();
		}
	}

	/// <summary>
	/// Fails closed: an unset or placeholder configured key never matches, and the provided key
	/// must be non-empty and match exactly (ordinal, case-sensitive, constant-time).
	/// </summary>
	public static bool IsValidApiKey(string? expectedApiKey, string? providedApiKey)
	{
		if (!ApiSettings.IsConfigured(expectedApiKey) || string.IsNullOrEmpty(providedApiKey))
		{
			return false;
		}

		// Hash both values so the comparison runs over equal-length buffers and doesn't leak key length.
		var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expectedApiKey!));
		var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedApiKey));
		return CryptographicOperations.FixedTimeEquals(expectedHash, providedHash);
	}

	private static bool IsValidRole(string tokenRole, string targetRole)
	{
		List<string> roles = tokenRole.Split(',').Where(r => string.Equals(r, targetRole, StringComparison.CurrentCultureIgnoreCase)).ToList();

		return roles.Count >= 1;
	}
}
