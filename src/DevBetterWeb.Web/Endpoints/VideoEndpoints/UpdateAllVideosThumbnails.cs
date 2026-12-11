using System.Threading;
using System.Threading.Tasks;
using Ardalis.ApiEndpoints;
using DevBetterWeb.Core.Interfaces;
using DevBetterWeb.Web.CustomAttributes;
using Microsoft.AspNetCore.Mvc;

namespace DevBetterWeb.Web.Endpoints;

[UploaderApiAuthorization]
public class UpdateAllVideosThumbnails : EndpointBaseAsync
	.WithoutRequest
	.WithoutResult
{
	private readonly IVideosService _videosService;

	public UpdateAllVideosThumbnails(IVideosService videosService)
	{
		_videosService = videosService;
	}

	[HttpGet("videos/update-all-videos-thumbnails")]
	public override async Task<ActionResult> HandleAsync(CancellationToken cancellationToken = default)
	{
		await _videosService.UpdateVideosThumbnail(null);

		return Ok();
	}
}
